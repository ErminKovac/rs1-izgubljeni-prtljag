import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Observable } from 'rxjs';
import { AirlinesApiService } from '../../../../api-services/airlines/airlines-api.service';
import { UpsertAirlineCommand } from '../../../../api-services/airlines/airlines-api.model';
import { applyServerErrors } from '../../../../core/forms/server-errors';
import { AppValidators } from '../../../../core/forms/validators';
import { getErrorMessage } from '../../../../core/interceptors/error-logging-interceptor.service';

/** airlineId postoji → uređivanje, inače dodavanje */
export interface AirlineUpsertDialogData {
  airlineId?: number;
}

interface AirlineForm {
  iataCode: FormControl<string>;
  name: FormControl<string>;
  maxCompensationAmount: FormControl<number | null>;
  searchPeriodDays: FormControl<number | null>;
}

/** isto kao AirlineEntity.Constraints na backendu */
export const AIRLINE_LIMITS = {
  nameMaxLength: 100,
  maxCompensationAmount: 100_000,
  searchPeriodDaysMin: 1,
  searchPeriodDaysMax: 90
} as const;

/**
 * Dijalog za dodavanje i uređivanje aviokompanije.
 *
 * Ista pravila kao CreateAirlineCommandValidator (FE odmah, BE ponovo):
 *  - IATA oznaka: tačno 2 slova ili cifre ("tk" se pretvori u "TK")
 *  - maksimalni iznos odštete: > 0, najviše 100.000 KM, najviše 2 decimale
 *  - rok potrage: cijeli broj od 1 do 90 dana
 * Pravila koja traže bazu (oznaka već postoji, oznaka aviokompanije s letovima) javlja server (409).
 * Ako aviokompanija već ima letove, polje IATA oznake je zaključano: svi njeni brojevi letova počinju tom oznakom.
 */
@Component({
  selector: 'app-airline-upsert',
  standalone: false,
  templateUrl: './airline-upsert.component.html',
  styleUrl: './airline-upsert.component.scss'
})
export class AirlineUpsertComponent implements OnInit {
  private dialogRef = inject<MatDialogRef<AirlineUpsertComponent, boolean>>(MatDialogRef);
  private data = inject<AirlineUpsertDialogData>(MAT_DIALOG_DATA);
  private api = inject(AirlinesApiService);
  private destroyRef = inject(DestroyRef);

  readonly limits = AIRLINE_LIMITS;

  readonly form = new FormGroup<AirlineForm>({
    iataCode: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.pattern(/^\s*[A-Za-z0-9]{2}\s*$/)]
    }),
    name: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(AIRLINE_LIMITS.nameMaxLength)]
    }),
    maxCompensationAmount: new FormControl<number | null>(null, [
      Validators.required,
      Validators.min(0.01),
      Validators.max(AIRLINE_LIMITS.maxCompensationAmount),
      AppValidators.maxDecimals(2)
    ]),
    // većina aviokompanija traži prtljag 21 dan, pa je to početna vrijednost
    searchPeriodDays: new FormControl<number | null>(21, [
      Validators.required,
      Validators.min(AIRLINE_LIMITS.searchPeriodDaysMin),
      Validators.max(AIRLINE_LIMITS.searchPeriodDaysMax),
      AppValidators.integer
    ])
  });

  readonly isEditMode = !!this.data.airlineId;
  /** broj letova aviokompanije (pri uređivanju); > 0 → IATA oznaka se ne može mijenjati */
  flightsCount = 0;
  isLoading = this.isEditMode;
  isSaving = false;
  errorMessage: string | null = null;

  ngOnInit(): void {
    if (!this.isEditMode) {
      return;
    }

    this.api
      .getById(this.data.airlineId!)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (airline) => {
          this.form.setValue({
            iataCode: airline.iataCode,
            name: airline.name,
            maxCompensationAmount: airline.maxCompensationAmount,
            searchPeriodDays: airline.searchPeriodDays
          });
          this.flightsCount = airline.flightsCount;
          if (this.flightsCount > 0) {
            this.form.controls.iataCode.disable(); // getRawValue() ga i dalje vraća
          }
          this.isLoading = false;
        },
        error: (err) => {
          this.isLoading = false;
          this.errorMessage = getErrorMessage(err);
        }
      });
  }

  onSubmit(): void {
    if (this.form.invalid || this.isSaving) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    const command: UpsertAirlineCommand = {
      iataCode: value.iataCode.trim().toUpperCase(),
      name: value.name.trim(),
      maxCompensationAmount: value.maxCompensationAmount!,
      searchPeriodDays: value.searchPeriodDays!
    };

    this.isSaving = true;
    this.errorMessage = null;

    const request$: Observable<unknown> = this.isEditMode
      ? this.api.update(this.data.airlineId!, command)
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
