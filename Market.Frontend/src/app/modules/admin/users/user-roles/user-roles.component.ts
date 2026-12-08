import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { UsersApiService } from '../../../../api-services/users/users-api.service';
import { UpdateUserRolesCommand, UserRolesDto } from '../../../../api-services/users/users-api.model';
import { ListAirportsQueryDto } from '../../../../api-services/airports/airports-api.model';
import { applyServerErrors } from '../../../../core/forms/server-errors';

export interface UserRolesDialogData {
  user: UserRolesDto;
  airports: ListAirportsQueryDto[];
}

/** posao na aerodromu: nijedan (putnik), službenik ili kurir – samo jedan, zato radio dugmad */
export type UserJob = 'none' | 'employee' | 'courier';

interface UserRolesForm {
  isAdmin: FormControl<boolean>;
  job: FormControl<UserJob>;
  airportId: FormControl<number | null>;
}

/**
 * Dijalog: administrator dodjeljuje uloge korisniku (issue #5).
 *
 * Ista pravila kao UpdateUserRolesCommandValidator (FE odmah, BE ponovo):
 *  - službenik i kurir se isključuju (radio dugmad to i ne dozvoljavaju)
 *  - službenik mora imati aerodrom; za ostale se aerodrom ne šalje
 * Administrator se može kombinovati s poslom (npr. admin koji radi na aerodromu).
 * Nove uloge važe tek kad se korisnik ponovo prijavi (backend poništi njegove stare tokene).
 */
@Component({
  selector: 'app-user-roles',
  standalone: false,
  templateUrl: './user-roles.component.html',
  styleUrl: './user-roles.component.scss'
})
export class UserRolesComponent implements OnInit {
  private dialogRef = inject<MatDialogRef<UserRolesComponent, boolean>>(MatDialogRef);
  readonly data = inject<UserRolesDialogData>(MAT_DIALOG_DATA);
  private api = inject(UsersApiService);
  private destroyRef = inject(DestroyRef);

  readonly form = new FormGroup<UserRolesForm>({
    isAdmin: new FormControl(this.data.user.isAdmin, { nonNullable: true }),
    job: new FormControl<UserJob>(
      this.data.user.isEmployee ? 'employee' : this.data.user.isCourier ? 'courier' : 'none',
      { nonNullable: true }
    ),
    airportId: new FormControl<number | null>(this.data.user.airportId)
  });

  isSaving = false;
  errorMessage: string | null = null;

  get isEmployee(): boolean {
    return this.form.controls.job.value === 'employee';
  }

  ngOnInit(): void {
    this.syncAirportRequired(this.form.controls.job.value);
    this.form.controls.job.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((job) => this.syncAirportRequired(job));
  }

  /** aerodrom je obavezan samo za službenika; za ostale se briše */
  private syncAirportRequired(job: UserJob): void {
    const airport = this.form.controls.airportId;
    if (job === 'employee') {
      airport.setValidators(Validators.required);
    } else {
      airport.clearValidators();
      airport.setValue(null, { emitEvent: false });
    }
    airport.updateValueAndValidity({ emitEvent: false });
  }

  onSubmit(): void {
    if (this.form.invalid || this.isSaving) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    const command: UpdateUserRolesCommand = {
      isAdmin: value.isAdmin,
      isEmployee: value.job === 'employee',
      isCourier: value.job === 'courier',
      airportId: value.job === 'employee' ? value.airportId : null
    };

    this.isSaving = true;
    this.errorMessage = null;

    this.api.updateRoles(this.data.user.id, command).subscribe({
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
