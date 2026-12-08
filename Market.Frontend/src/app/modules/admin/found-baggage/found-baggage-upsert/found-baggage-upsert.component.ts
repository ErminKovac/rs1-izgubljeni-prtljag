import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ValidationErrors, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { forkJoin, map, merge, Observable, of, startWith, switchMap } from 'rxjs';
import { FoundBaggageApiService } from '../../../../api-services/found-baggage/found-baggage-api.service';
import {
  BAGGAGE_TYPE_OPTIONS,
  BaggageType,
  UpsertFoundBaggageCommand
} from '../../../../api-services/found-baggage/found-baggage-api.model';
import { AirportsApiService } from '../../../../api-services/airports/airports-api.service';
import {
  ListAirportsQueryDto,
  ListAirportsRequest
} from '../../../../api-services/airports/airports-api.model';
import { FlightsApiService } from '../../../../api-services/flights/flights-api.service';
import {
  ListFlightsQueryDto,
  ListFlightsRequest
} from '../../../../api-services/flights/flights-api.model';
import { combineDateAndTime, toDateOnly, toTimeString } from '../../../../core/forms/date-time';
import { applyServerErrors } from '../../../../core/forms/server-errors';
import { CrossFieldErrorStateMatcher } from '../../../../core/forms/validators';
import { getErrorMessage } from '../../../../core/interceptors/error-logging-interceptor.service';
import { allItemsPaging, createPaging } from '../../../../core/models/paging/paging-utils';

/** foundBaggageId postoji → uređivanje; airportId = unaprijed odabrani aerodrom kod dodavanja */
export interface FoundBaggageUpsertDialogData {
  foundBaggageId?: number;
  airportId?: number;
}

interface FoundBaggageForm {
  airportId: FormControl<number | null>;
  foundDate: FormControl<Date | null>;
  foundTime: FormControl<string>;
  /** opciono: let s kojim je prtljag stigao (ako se zna) */
  flightId: FormControl<number | null>;
  tagNumber: FormControl<string>;
  baggageType: FormControl<BaggageType | null>;
  color: FormControl<string>;
  description: FormControl<string>;
}

/** isto kao FoundBaggageEntity.Constraints na backendu */
const TAG_NUMBER_PATTERN = /^[A-Z0-9]{6,10}$/;
const COLOR_MAX_LENGTH = 30;
const DESCRIPTION_MAX_LENGTH = 1000;

/** koliko dana prije pronalaska se nude letovi (prtljag često stoji dan-dva dok ga neko ne prijavi) */
const FLIGHT_LOOKBACK_DAYS = 3;

/** "tk 123 456" → "TK123456" (isto kao FoundBaggageEntity.NormalizeTagNumber) */
function normalizeTagNumber(value: string | null | undefined): string {
  return (value ?? '').replace(/\s+/g, '').toUpperCase();
}

/**
 * Dijalog za evidentiranje i izmjenu pronađenog prtljaga.
 *
 * Let je opcion i bira se iz letova koji su POLETJELI SA ili SLETJELI NA odabrani aerodrom u
 * nekoliko dana prije pronalaska – lista se ponovo učita kad se promijeni aerodrom ili datum.
 * Ista pravila provjerava i backend (validator + FoundBaggageRules).
 */
@Component({
  selector: 'app-found-baggage-upsert',
  standalone: false,
  templateUrl: './found-baggage-upsert.component.html',
  styleUrl: './found-baggage-upsert.component.scss'
})
export class FoundBaggageUpsertComponent implements OnInit {
  private dialogRef = inject<MatDialogRef<FoundBaggageUpsertComponent, boolean>>(MatDialogRef);
  private data = inject<FoundBaggageUpsertDialogData>(MAT_DIALOG_DATA);
  private api = inject(FoundBaggageApiService);
  private airportsApi = inject(AirportsApiService);
  private flightsApi = inject(FlightsApiService);
  private destroyRef = inject(DestroyRef);

  readonly colorMaxLength = COLOR_MAX_LENGTH;
  readonly descriptionMaxLength = DESCRIPTION_MAX_LENGTH;
  readonly baggageTypes = BAGGAGE_TYPE_OPTIONS;
  /** datepicker ne nudi dane poslije danas */
  readonly today = new Date();

  readonly form = new FormGroup<FoundBaggageForm>(
    {
      airportId: new FormControl<number | null>(null, [Validators.required]),
      foundDate: new FormControl<Date | null>(null, [Validators.required]),
      foundTime: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
      flightId: new FormControl<number | null>(null),
      tagNumber: new FormControl('', { nonNullable: true, validators: [tagNumberFormat] }),
      baggageType: new FormControl<BaggageType | null>(null, [Validators.required]),
      color: new FormControl('', {
        nonNullable: true,
        validators: [Validators.required, Validators.maxLength(COLOR_MAX_LENGTH)]
      }),
      description: new FormControl('', {
        nonNullable: true,
        validators: [Validators.required, Validators.maxLength(DESCRIPTION_MAX_LENGTH)]
      })
    },
    // poredi datum + vrijeme sa sadašnjim trenutkom → validator grupe
    { validators: notInFuture }
  );

  readonly futureMatcher = new CrossFieldErrorStateMatcher('inFuture');

  readonly isEditMode = !!this.data.foundBaggageId;
  airports: ListAirportsQueryDto[] = [];
  flights: ListFlightsQueryDto[] = [];
  isLoading = true;
  isLoadingFlights = false;
  isSaving = false;
  errorMessage: string | null = null;

  ngOnInit(): void {
    const airportsRequest = new ListAirportsRequest();
    airportsRequest.paging = allItemsPaging;

    forkJoin({
      airports: this.airportsApi.list(airportsRequest),
      item: this.isEditMode ? this.api.getById(this.data.foundBaggageId!) : of(null)
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ airports, item }) => {
          this.airports = airports.items;

          if (item) {
            const foundAt = new Date(item.foundAtUtc); // UTC → lokalno vrijeme
            this.form.setValue({
              airportId: item.airportId,
              foundDate: toDateOnly(foundAt),
              foundTime: toTimeString(foundAt),
              flightId: item.flightId,
              tagNumber: item.tagNumber ?? '',
              baggageType: item.baggageType,
              color: item.color,
              description: item.description
            });
          } else {
            // novi unos: aerodrom iz filtera liste, vrijeme = sada
            const now = new Date();
            this.form.patchValue({
              airportId: this.data.airportId ?? null,
              foundDate: toDateOnly(now),
              foundTime: toTimeString(now)
            });
          }

          this.isLoading = false;
          this.watchFlightOptions();
        },
        error: (err) => {
          this.isLoading = false;
          this.errorMessage = getErrorMessage(err);
        }
      });
  }

  /**
   * Letovi za dropdown zavise od aerodroma i datuma: kad se jedno promijeni, učita se nova lista
   * (switchMap otkaže prethodni zahtjev ako još nije stigao). Odabrani let koji više nije
   * u listi se poništi, da se ne pošalje let s drugog aerodroma.
   */
  private watchFlightOptions(): void {
    const { airportId, foundDate } = this.form.controls;

    merge(airportId.valueChanges, foundDate.valueChanges)
      .pipe(
        startWith(null),
        map(() => ({ airport: airportId.value, date: foundDate.value })),
        switchMap(({ airport, date }) => {
          if (!airport || !date) {
            return of<ListFlightsQueryDto[]>([]);
          }
          const request = new ListFlightsRequest();
          request.airportId = airport;
          request.departureFromUtc = new Date(
            date.getFullYear(), date.getMonth(), date.getDate() - FLIGHT_LOOKBACK_DAYS
          ).toISOString();
          request.departureToUtc = new Date(date.getFullYear(), date.getMonth(), date.getDate() + 1).toISOString();
          request.paging = createPaging(1, 200);
          this.isLoadingFlights = true;
          return this.flightsApi.list(request).pipe(map((r) => r.items));
        }),
        takeUntilDestroyed(this.destroyRef)
      )
      .subscribe({
        next: (flights) => {
          // najnoviji letovi prvi: prtljag je najčešće s jednog od zadnjih letova
          this.flights = [...flights].reverse();
          this.isLoadingFlights = false;
          const selected = this.form.controls.flightId.value;
          if (selected && !flights.some((f) => f.id === selected)) {
            this.form.controls.flightId.setValue(null);
          }
        },
        error: () => (this.isLoadingFlights = false)
      });
  }

  onSubmit(): void {
    if (this.form.invalid || this.isSaving) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    const tag = normalizeTagNumber(value.tagNumber);
    const command: UpsertFoundBaggageCommand = {
      airportId: value.airportId!,
      flightId: value.flightId,
      tagNumber: tag || null,
      baggageType: value.baggageType!,
      color: value.color.trim(),
      description: value.description.trim(),
      // lokalni datum + vrijeme → UTC ISO string
      foundAtUtc: combineDateAndTime(value.foundDate, value.foundTime)!.toISOString()
    };

    this.isSaving = true;
    this.errorMessage = null;

    const request$: Observable<unknown> = this.isEditMode
      ? this.api.update(this.data.foundBaggageId!, command)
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

/** Validator polja: oznaka je opciona, ali ako je upisana mora imati 6-10 slova/cifara (razmaci se ignorišu). */
function tagNumberFormat(control: AbstractControl): ValidationErrors | null {
  const value = normalizeTagNumber(control.value);
  if (!value) {
    return null;
  }
  return TAG_NUMBER_PATTERN.test(value) ? null : { tagNumberFormat: true };
}

/** Validator grupe: datum + vrijeme pronalaska nisu u budućnosti. Greška: { inFuture: true } */
function notInFuture(group: AbstractControl): ValidationErrors | null {
  const foundAt = combineDateAndTime(group.get('foundDate')?.value, group.get('foundTime')?.value);
  if (!foundAt) {
    return null; // prazno → to prijavljuje Validators.required
  }
  return foundAt.getTime() > Date.now() ? { inFuture: true } : null;
}
