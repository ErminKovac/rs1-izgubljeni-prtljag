import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ValidationErrors, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { forkJoin, merge, Observable, of } from 'rxjs';
import { FlightsApiService } from '../../../../api-services/flights/flights-api.service';
import { UpsertFlightCommand } from '../../../../api-services/flights/flights-api.model';
import { AirlinesApiService } from '../../../../api-services/airlines/airlines-api.service';
import {
  ListAirlinesQueryDto,
  ListAirlinesRequest
} from '../../../../api-services/airlines/airlines-api.model';
import { AirportsApiService } from '../../../../api-services/airports/airports-api.service';
import {
  ListAirportsQueryDto,
  ListAirportsRequest
} from '../../../../api-services/airports/airports-api.model';
import { combineDateAndTime, toDateOnly, toTimeString } from '../../../../core/forms/date-time';
import { flightNumberAvailableValidator } from './flight-number-available.validator';
import { applyServerErrors } from '../../../../core/forms/server-errors';
import { CrossFieldErrorStateMatcher } from '../../../../core/forms/validators';
import { getErrorMessage } from '../../../../core/interceptors/error-logging-interceptor.service';
import { allItemsPaging } from '../../../../core/models/paging/paging-utils';

/** flightId postoji → uređivanje, inače dodavanje */
export interface FlightUpsertDialogData {
  flightId?: number;
}

interface FlightForm {
  airlineId: FormControl<number | null>;
  flightNumber: FormControl<string>;
  departureAirportId: FormControl<number | null>;
  arrivalAirportId: FormControl<number | null>;
  /** datum iz mat-datepickera (lokalna ponoć) + vrijeme "HH:mm" iz <input type="time"> */
  departureDate: FormControl<Date | null>;
  departureTime: FormControl<string>;
  arrivalDate: FormControl<Date | null>;
  arrivalTime: FormControl<string>;
}

/** isto kao FlightEntity.Constraints na backendu */
const FLIGHT_NUMBER_PATTERN = /^[A-Z0-9]{2}[0-9]{1,4}[A-Z]?$/;
const MAX_DURATION_HOURS = 24;

/** "tk 1022" → "TK1022" (isto kao FlightEntity.NormalizeFlightNumber) */
export function normalizeFlightNumber(value: string | null | undefined): string {
  return (value ?? '').replace(/\s+/g, '').toUpperCase();
}

/**
 * Dijalog za dodavanje i uređivanje leta.
 *
 * Pravila iz issue #4 se provjeravaju ODMAH u formi (FE) i ponovo na serveru (BE):
 *  - format broja leta (polje)                         → CreateFlightCommandValidator
 *  - polazni ≠ dolazni aerodrom (cross-field, grupa)   → CreateFlightCommandValidator
 *  - dolazak nakon polaska, najviše 24 h (grupa)       → CreateFlightCommandValidator
 *  - broj leta počinje oznakom aviokompanije (grupa)   → FlightRules (handler, 409)
 *  - isti broj leta isti dan (ASYNC validator, #27)    → CreateFlightCommandValidator (MustAsync)
 */
@Component({
  selector: 'app-flight-upsert',
  standalone: false,
  templateUrl: './flight-upsert.component.html',
  styleUrl: './flight-upsert.component.scss'
})
export class FlightUpsertComponent implements OnInit {
  private dialogRef = inject<MatDialogRef<FlightUpsertComponent, boolean>>(MatDialogRef);
  private data = inject<FlightUpsertDialogData>(MAT_DIALOG_DATA);
  private api = inject(FlightsApiService);
  private airlinesApi = inject(AirlinesApiService);
  private airportsApi = inject(AirportsApiService);
  private destroyRef = inject(DestroyRef);

  readonly maxDurationHours = MAX_DURATION_HOURS;

  readonly form = new FormGroup<FlightForm>(
    {
      airlineId: new FormControl<number | null>(null, [Validators.required]),
      flightNumber: new FormControl('', {
        nonNullable: true,
        validators: [Validators.required, flightNumberFormat],
        // issue #27: pita server da li isti broj leta tog dana već postoji
        asyncValidators: [
          flightNumberAvailableValidator(
            this.api,
            normalizeFlightNumber,
            () => this.departureUtc(),
            this.data.flightId
          )
        ]
      }),
      departureAirportId: new FormControl<number | null>(null, [Validators.required]),
      arrivalAirportId: new FormControl<number | null>(null, [Validators.required]),
      departureDate: new FormControl<Date | null>(null, [Validators.required]),
      departureTime: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
      arrivalDate: new FormControl<Date | null>(null, [Validators.required]),
      arrivalTime: new FormControl('', { nonNullable: true, validators: [Validators.required] })
    },
    // cross-field pravila: porede više polja, pa idu na grupu (ne na jedno polje)
    { validators: [(group) => this.flightRules(group)] }
  );

  // greška grupe se prikazuje ispod polja na koje se odnosi (vidi CrossFieldErrorStateMatcher)
  readonly sameAirportsMatcher = new CrossFieldErrorStateMatcher('sameAirports');
  readonly airlinePrefixMatcher = new CrossFieldErrorStateMatcher('airlinePrefix');
  readonly arrivalTimeMatcher = new ArrivalTimeErrorStateMatcher();

  readonly isEditMode = !!this.data.flightId;
  airlines: ListAirlinesQueryDto[] = [];
  airports: ListAirportsQueryDto[] = [];
  isLoading = true;
  isSaving = false;
  errorMessage: string | null = null;

  /** Lokalni datum + vrijeme polaska iz forme (Date je trenutak, toISOString() ga daje u UTC). */
  private departureUtc(): Date | null {
    // forma još ne postoji dok se kontrole kreiraju → nema datuma
    const controls = this.form?.controls;
    return controls ? combineDateAndTime(controls.departureDate.value, controls.departureTime.value) : null;
  }

  get selectedAirline(): ListAirlinesQueryDto | undefined {
    return this.airlines.find((a) => a.id === this.form.controls.airlineId.value);
  }

  ngOnInit(): void {
    const airlinesRequest = new ListAirlinesRequest();
    airlinesRequest.paging = allItemsPaging;
    const airportsRequest = new ListAirportsRequest();
    airportsRequest.paging = allItemsPaging;

    forkJoin({
      airlines: this.airlinesApi.list(airlinesRequest),
      airports: this.airportsApi.list(airportsRequest),
      flight: this.isEditMode ? this.api.getById(this.data.flightId!) : of(null)
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ airlines, airports, flight }) => {
          this.airlines = airlines.items;
          this.airports = airports.items;

          if (flight) {
            // server šalje UTC ("...Z"); new Date() ga pretvori u lokalno vrijeme za formu
            const departure = new Date(flight.departureTimeUtc);
            const arrival = new Date(flight.arrivalTimeUtc);
            this.form.setValue({
              airlineId: flight.airlineId,
              flightNumber: flight.flightNumber,
              departureAirportId: flight.departureAirportId,
              arrivalAirportId: flight.arrivalAirportId,
              departureDate: toDateOnly(departure),
              departureTime: toTimeString(departure),
              arrivalDate: toDateOnly(arrival),
              arrivalTime: toTimeString(arrival)
            });
          }

          this.isLoading = false;
          this.watchConvenienceDefaults();
        },
        error: (err) => {
          this.isLoading = false;
          this.errorMessage = getErrorMessage(err);
        }
      });
  }

  /**
   * Pomoć pri unosu (ne mijenja ono što je korisnik već upisao):
   *  - odabrana aviokompanija, a broj leta prazan → upiše se njena oznaka (npr. "TK")
   *  - odabran datum polaska, a datum dolaska prazan → isti dan
   */
  private watchConvenienceDefaults(): void {
    this.form.controls.airlineId.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        const code = this.selectedAirline?.iataCode;
        if (code && !this.form.controls.flightNumber.value) {
          this.form.controls.flightNumber.setValue(code);
        }
      });

    this.form.controls.departureDate.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((date) => {
        if (date && !this.form.controls.arrivalDate.value) {
          this.form.controls.arrivalDate.setValue(date);
        }
      });

    // #27: provjera broja leta zavisi i od DANA polaska → kad se datum/vrijeme promijeni, provjeri ponovo
    merge(this.form.controls.departureDate.valueChanges, this.form.controls.departureTime.valueChanges)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.form.controls.flightNumber.updateValueAndValidity());
  }

  /**
   * Validator grupe (cross-field). Vraća SVE prekršene pravila odjednom, npr.
   * { sameAirports: true, arrivalBeforeDeparture: true }. Polje koje fali → to pravilo se preskače
   * (to već prijavljuje Validators.required na samom polju).
   */
  private flightRules(group: AbstractControl): ValidationErrors | null {
    const v = (group as FormGroup<FlightForm>).getRawValue();
    const errors: ValidationErrors = {};

    if (v.departureAirportId && v.arrivalAirportId && v.departureAirportId === v.arrivalAirportId) {
      errors['sameAirports'] = true;
    }

    const departure = combineDateAndTime(v.departureDate, v.departureTime);
    const arrival = combineDateAndTime(v.arrivalDate, v.arrivalTime);
    if (departure && arrival) {
      const hours = (arrival.getTime() - departure.getTime()) / 3_600_000;
      if (hours <= 0) {
        errors['arrivalBeforeDeparture'] = true;
      } else if (hours > MAX_DURATION_HOURS) {
        errors['tooLong'] = true;
      }
    }

    // this.airlines je prazan dok se ne učita → pravilo se tada preskače
    const code = this.airlines?.find((a) => a.id === v.airlineId)?.iataCode;
    const number = normalizeFlightNumber(v.flightNumber);
    if (code && FLIGHT_NUMBER_PATTERN.test(number) && !number.startsWith(code)) {
      errors['airlinePrefix'] = { code };
    }

    return Object.keys(errors).length ? errors : null;
  }

  onSubmit(): void {
    // pending = async validator još čeka odgovor servera (dugme je tada ionako onemogućeno)
    if (this.form.invalid || this.form.pending || this.isSaving) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    const command: UpsertFlightCommand = {
      flightNumber: normalizeFlightNumber(value.flightNumber),
      airlineId: value.airlineId!,
      departureAirportId: value.departureAirportId!,
      arrivalAirportId: value.arrivalAirportId!,
      // lokalno vrijeme iz forme → UTC ISO string ("...Z") koji backend očekuje
      departureTimeUtc: combineDateAndTime(value.departureDate, value.departureTime)!.toISOString(),
      arrivalTimeUtc: combineDateAndTime(value.arrivalDate, value.arrivalTime)!.toISOString()
    };

    this.isSaving = true;
    this.errorMessage = null;

    const request$: Observable<unknown> = this.isEditMode
      ? this.api.update(this.data.flightId!, command)
      : this.api.create(command);

    request$.subscribe({
      next: () => this.dialogRef.close(true),
      error: (err) => {
        this.isSaving = false;
        this.errorMessage = applyServerErrors(this.form, err);
      }
    });
  }

  onCancel(): void {
    this.dialogRef.close(false);
  }
}

/** Validator polja: format broja leta (provjerava se normalizovana vrijednost, "tk 1022" je ispravno). */
function flightNumberFormat(control: AbstractControl): ValidationErrors | null {
  const value = normalizeFlightNumber(control.value);
  if (!value) {
    return null; // prazno → Validators.required
  }
  return FLIGHT_NUMBER_PATTERN.test(value) ? null : { flightNumberFormat: true };
}

/** Polja dolaska su u grešci i kad grupa ima grešku vremena (dolazak prije polaska / predug let). */
class ArrivalTimeErrorStateMatcher extends CrossFieldErrorStateMatcher {
  private readonly tooLong = new CrossFieldErrorStateMatcher('tooLong');

  constructor() {
    super('arrivalBeforeDeparture');
  }

  override isErrorState(...args: Parameters<CrossFieldErrorStateMatcher['isErrorState']>): boolean {
    return super.isErrorState(...args) || this.tooLong.isErrorState(...args);
  }
}
