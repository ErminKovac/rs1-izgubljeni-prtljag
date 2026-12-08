import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { HttpErrorResponse } from '@angular/common/http';
import { FormControl } from '@angular/forms';
import { MatDialog } from '@angular/material/dialog';
import { TranslateService } from '@ngx-translate/core';
import { debounceTime, distinctUntilChanged, filter, switchMap, tap } from 'rxjs';
import { AirlinesApiService } from '../../../api-services/airlines/airlines-api.service';
import {
  ListAirlinesQueryDto,
  ListAirlinesRequest
} from '../../../api-services/airlines/airlines-api.model';
import { BaseListPagedComponent } from '../../../core/components/base-classes/base-list-paged-component';
import { getErrorMessage } from '../../../core/interceptors/error-logging-interceptor.service';
import { ToasterService } from '../../../core/services/toaster.service';
import { DialogHelperService } from '../../shared/services/dialog-helper.service';
import { DialogButton, DialogType } from '../../shared/models/dialog-config.model';
import { AirlineUpsertComponent, AirlineUpsertDialogData } from './airline-upsert/airline-upsert.component';

/**
 * Šifarnik aviokompanija (/admin/airlines, issue #3): lista sa pretragom, filterom "ima letove" i paging-om,
 * dodavanje, uređivanje (dijalog AirlineUpsertComponent) i brisanje uz potvrdu.
 */
@Component({
  selector: 'app-airlines',
  standalone: false,
  templateUrl: './airlines.component.html',
  styleUrl: '../locations/location-list.scss'
})
export class AirlinesComponent
  extends BaseListPagedComponent<ListAirlinesQueryDto, ListAirlinesRequest>
  implements OnInit
{
  private api = inject(AirlinesApiService);
  private dialog = inject(MatDialog);
  private dialogHelper = inject(DialogHelperService);
  private toaster = inject(ToasterService);
  private translate = inject(TranslateService);
  private destroyRef = inject(DestroyRef);

  readonly displayedColumns = ['iataCode', 'name', 'maxCompensation', 'searchPeriod', 'flights', 'actions'];

  readonly searchControl = new FormControl('', { nonNullable: true });
  /** null = sve, true = s letovima, false = bez letova */
  readonly hasFlightsFilter = new FormControl<boolean | null>(null);

  constructor() {
    super();
    this.request = new ListAirlinesRequest();
  }

  ngOnInit(): void {
    this.initList();

    this.searchControl.valueChanges
      .pipe(debounceTime(300), distinctUntilChanged(), takeUntilDestroyed(this.destroyRef))
      .subscribe((term) => {
        this.request.search = term;
        this.reloadFromFirstPage();
      });

    this.hasFlightsFilter.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((value) => {
        this.request.hasFlights = value;
        this.reloadFromFirstPage();
      });
  }

  protected loadPagedData(): void {
    this.startLoading();

    this.api
      .list(this.request)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (response) => {
          this.handlePageResult(response);
          this.stopLoading();
        },
        error: (err) => this.stopLoading(getErrorMessage(err))
      });
  }

  private reloadFromFirstPage(): void {
    this.request.paging.page = 1;
    this.loadPagedData();
  }

  onCreate(): void {
    this.openUpsert({});
  }

  onEdit(airline: ListAirlinesQueryDto): void {
    this.openUpsert({ airlineId: airline.id });
  }

  private openUpsert(data: AirlineUpsertDialogData): void {
    this.dialog
      .open<AirlineUpsertComponent, AirlineUpsertDialogData, boolean>(AirlineUpsertComponent, {
        width: '540px',
        maxWidth: '90vw',
        autoFocus: true,
        data
      })
      .afterClosed()
      .pipe(filter((saved) => saved === true))
      .subscribe(() => {
        const key = data.airlineId ? 'AIRLINES.UPDATED' : 'AIRLINES.CREATED';
        this.toaster.success(this.translate.instant(key));
        this.loadPagedData();
      });
  }

  onDelete(airline: ListAirlinesQueryDto): void {
    this.dialogHelper
      .confirmDelete(`${airline.iataCode} – ${airline.name}`)
      .pipe(
        filter((result) => result?.button === DialogButton.DELETE),
        tap(() => this.startLoading()),
        switchMap(() => this.api.delete(airline.id))
      )
      .subscribe({
        next: () => {
          this.toaster.success(this.translate.instant('AIRLINES.DELETED'));
          this.loadPagedData();
        },
        error: (err: HttpErrorResponse) => {
          this.stopLoading();
          // 409 = aviokompanija ima letove (poslovno pravilo) → upozorenje, ne greška sistema
          this.dialogHelper
            .open({
              type: err.status === 409 ? DialogType.WARNING : DialogType.ERROR,
              titleKey: 'LOCATIONS.DELETE_FAILED',
              message: getErrorMessage(err),
              buttons: [{ type: DialogButton.OK, color: 'primary' }]
            })
            .subscribe();
        }
      });
  }
}
