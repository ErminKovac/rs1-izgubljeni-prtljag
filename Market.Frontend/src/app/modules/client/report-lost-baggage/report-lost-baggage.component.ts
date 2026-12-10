import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { map, of, startWith, switchMap } from 'rxjs';
import { LostBaggageApiService } from '../../../api-services/lost-baggage/lost-baggage-api.service';
import {
  CreateLostBaggageReportCommand,
  CreateLostBaggageReportResult,
  lostBaggageStatusLabelKey
} from '../../../api-services/lost-baggage/lost-baggage-api.model';
import { BAGGAGE_TYPE_OPTIONS, BaggageType } from '../../../api-services/found-baggage/found-baggage-api.model';
import { FlightsApiService } from '../../../api-services/flights/flights-api.service';
import { ListFlightsQueryDto, ListFlightsRequest } from '../../../api-services/flights/flights-api.model';
import { localDayToUtcRange, toDateOnly } from '../../../core/forms/date-time';
import { normalizeTagNumber, tagNumberFormat } from '../../../core/forms/baggage-tag';
import { applyServerErrors } from '../../../core/forms/server-errors';
import { createPaging } from '../../../core/models/paging/paging-utils';

/** same as LostBaggageReportEntity.Constraints on the backend */
const COLOR_MAX_LENGTH = 30;
const DESCRIPTION_MAX_LENGTH = 1000;

interface ReportForm {
  /** day of the flight; only used to load the flights of that day */
  flightDate: FormControl<Date | null>;
  flightId: FormControl<number | null>;
  tagNumber: FormControl<string>;
  baggageType: FormControl<BaggageType | null>;
  color: FormControl<string>;
  description: FormControl<string>;
}

/**
 * Passenger reports lost baggage (issue #6), route /client/lost-baggage/new.
 *
 * The passenger first picks the day of the flight, then the flight from that day's flights
 * that have ALREADY DEPARTED (a bag cannot get lost on a flight that has not taken off – the backend
 * checks the same rule). Who reports is not part of the form: the server takes it from the token.
 * After saving, the form is replaced by a confirmation with the reference number and the status.
 */
@Component({
  selector: 'app-report-lost-baggage',
  standalone: false,
  templateUrl: './report-lost-baggage.component.html',
  styleUrl: './report-lost-baggage.component.scss'
})
export class ReportLostBaggageComponent implements OnInit {
  private api = inject(LostBaggageApiService);
  private flightsApi = inject(FlightsApiService);
  private destroyRef = inject(DestroyRef);

  readonly colorMaxLength = COLOR_MAX_LENGTH;
  readonly descriptionMaxLength = DESCRIPTION_MAX_LENGTH;
  readonly baggageTypes = BAGGAGE_TYPE_OPTIONS;
  readonly statusLabelKey = lostBaggageStatusLabelKey;
  /** the datepicker does not offer days after today */
  readonly today = new Date();

  readonly form = new FormGroup<ReportForm>({
    flightDate: new FormControl<Date | null>(toDateOnly(new Date()), [Validators.required]),
    flightId: new FormControl<number | null>(null, [Validators.required]),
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
  });

  flights: ListFlightsQueryDto[] = [];
  isLoadingFlights = false;
  isSaving = false;
  errorMessage: string | null = null;
  /** set after a successful save → the confirmation is shown instead of the form */
  created: CreateLostBaggageReportResult | null = null;
  /** the flight of the saved report, for the confirmation */
  createdFlight: ListFlightsQueryDto | null = null;

  ngOnInit(): void {
    this.watchFlightOptions();
  }

  /**
   * When the day changes, load that day's flights (switchMap cancels the previous request).
   * Only flights that have already departed are offered.
   */
  private watchFlightOptions(): void {
    const { flightDate, flightId } = this.form.controls;

    flightDate.valueChanges
      .pipe(
        startWith(flightDate.value),
        switchMap((date) => {
          flightId.setValue(null);
          if (!date) {
            return of<ListFlightsQueryDto[]>([]);
          }
          const range = localDayToUtcRange(date);
          const request = new ListFlightsRequest();
          request.departureFromUtc = range.from;
          request.departureToUtc = range.to;
          request.paging = createPaging(1, 200);
          this.isLoadingFlights = true;
          return this.flightsApi.list(request).pipe(
            map((r) => r.items.filter((f) => new Date(f.departureTimeUtc).getTime() <= Date.now()))
          );
        }),
        takeUntilDestroyed(this.destroyRef)
      )
      .subscribe({
        next: (flights) => {
          this.flights = flights;
          this.isLoadingFlights = false;
        },
        error: () => {
          this.flights = [];
          this.isLoadingFlights = false;
        }
      });
  }

  onSubmit(): void {
    if (this.form.invalid || this.isSaving) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    const command: CreateLostBaggageReportCommand = {
      flightId: value.flightId!,
      tagNumber: normalizeTagNumber(value.tagNumber) || null,
      baggageType: value.baggageType!,
      color: value.color.trim(),
      description: value.description.trim()
    };

    this.isSaving = true;
    this.errorMessage = null;

    this.api.create(command).subscribe({
      next: (result) => {
        this.isSaving = false;
        this.createdFlight = this.flights.find((f) => f.id === command.flightId) ?? null;
        this.created = result;
      },
      error: (err) => {
        this.isSaving = false;
        // 400 → errors under the fields; 404/409 (flight not found, not departed, duplicate) → banner
        this.errorMessage = applyServerErrors(this.form, err);
      }
    });
  }

  /** "Report another bag": same day and flight, the rest is cleared */
  onReportAnother(): void {
    const { flightDate, flightId } = this.form.getRawValue();
    this.created = null;
    this.createdFlight = null;
    this.form.reset({ flightDate, flightId, tagNumber: '', baggageType: null, color: '', description: '' }, { emitEvent: false });
  }
}
