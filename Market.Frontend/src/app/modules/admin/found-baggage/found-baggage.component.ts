import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { HttpErrorResponse } from '@angular/common/http';
import { FormControl } from '@angular/forms';
import { MatDialog } from '@angular/material/dialog';
import { TranslateService } from '@ngx-translate/core';
import { debounceTime, distinctUntilChanged, filter, switchMap, tap } from 'rxjs';
import { FoundBaggageApiService } from '../../../api-services/found-baggage/found-baggage-api.service';
import {
  BAGGAGE_TYPE_OPTIONS,
  BaggageType,
  baggageTypeLabelKey,
  ListFoundBaggageQueryDto,
  ListFoundBaggageRequest
} from '../../../api-services/found-baggage/found-baggage-api.model';
import { AirportsApiService } from '../../../api-services/airports/airports-api.service';
import {
  ListAirportsQueryDto,
  ListAirportsRequest
} from '../../../api-services/airports/airports-api.model';
import { BaseListPagedComponent } from '../../../core/components/base-classes/base-list-paged-component';
import { localDayToUtcRange } from '../../../core/forms/date-time';
import { getErrorMessage } from '../../../core/interceptors/error-logging-interceptor.service';
import { allItemsPaging } from '../../../core/models/paging/paging-utils';
import { ToasterService } from '../../../core/services/toaster.service';
import { DialogHelperService } from '../../shared/services/dialog-helper.service';
import { DialogButton, DialogType } from '../../shared/models/dialog-config.model';
import {
  FoundBaggageUpsertComponent,
  FoundBaggageUpsertDialogData
} from './found-baggage-upsert/found-baggage-upsert.component';

/**
 * Pronađeni prtljag (/admin/found-baggage): lista sa paging-om i filterima koji se primjenjuju
 * NA BACKENDU (aerodrom, datum pronalaska, boja, vrsta + pretraga po oznaci/opisu),
 * evidentiranje i izmjena (dijalog) i brisanje uz modal za potvrdu.
 */
@Component({
  selector: 'app-found-baggage',
  standalone: false,
  templateUrl: './found-baggage.component.html',
  styleUrl: './found-baggage.component.scss'
})
export class FoundBaggageComponent
  extends BaseListPagedComponent<ListFoundBaggageQueryDto, ListFoundBaggageRequest>
  implements OnInit
{
  private api = inject(FoundBaggageApiService);
  private airportsApi = inject(AirportsApiService);
  private dialog = inject(MatDialog);
  private dialogHelper = inject(DialogHelperService);
  private toaster = inject(ToasterService);
  private translate = inject(TranslateService);
  private destroyRef = inject(DestroyRef);

  readonly displayedColumns = ['foundAt', 'airport', 'type', 'color', 'tag', 'description', 'actions'];
  readonly baggageTypes = BAGGAGE_TYPE_OPTIONS;
  readonly typeLabelKey = baggageTypeLabelKey;

  readonly searchControl = new FormControl('', { nonNullable: true });
  readonly airportFilter = new FormControl<number | null>(null);
  readonly typeFilter = new FormControl<BaggageType | null>(null);
  readonly colorFilter = new FormControl('', { nonNullable: true });
  /** kalendarski dan pronalaska (lokalno vrijeme korisnika) */
  readonly dateFilter = new FormControl<Date | null>(null);

  airports: ListAirportsQueryDto[] = [];

  constructor() {
    super();
    this.request = new ListFoundBaggageRequest();
  }

  ngOnInit(): void {
    this.initList();
    this.loadAirports();

    // tekstualni filteri čekaju 300 ms da korisnik završi kucanje
    this.searchControl.valueChanges
      .pipe(debounceTime(300), distinctUntilChanged(), takeUntilDestroyed(this.destroyRef))
      .subscribe((term) => {
        this.request.search = term;
        this.reloadFromFirstPage();
      });

    this.colorFilter.valueChanges
      .pipe(debounceTime(300), distinctUntilChanged(), takeUntilDestroyed(this.destroyRef))
      .subscribe((color) => {
        this.request.color = color;
        this.reloadFromFirstPage();
      });

    this.airportFilter.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((airportId) => {
        this.request.airportId = airportId;
        this.reloadFromFirstPage();
      });

    this.typeFilter.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((type) => {
        this.request.baggageType = type;
        this.reloadFromFirstPage();
      });

    this.dateFilter.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((date) => {
        // korisnikov dan → period u UTC-u (isto kao filter datuma kod letova)
        const range = date ? localDayToUtcRange(date) : null;
        this.request.foundFromUtc = range?.from ?? null;
        this.request.foundToUtc = range?.to ?? null;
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

  get hasFilters(): boolean {
    return (
      !!this.searchControl.value ||
      !!this.colorFilter.value ||
      this.airportFilter.value !== null ||
      this.typeFilter.value !== null ||
      this.dateFilter.value !== null
    );
  }

  /** briše sve filtere i učitava listu samo jednom (emitEvent: false) */
  clearFilters(): void {
    this.searchControl.setValue('', { emitEvent: false });
    this.colorFilter.setValue('', { emitEvent: false });
    this.airportFilter.setValue(null, { emitEvent: false });
    this.typeFilter.setValue(null, { emitEvent: false });
    this.dateFilter.setValue(null, { emitEvent: false });
    this.request = new ListFoundBaggageRequest();
    this.loadPagedData();
  }

  onCreate(): void {
    // novi unos kreće od aerodroma iz filtera (službenik obično radi na jednom aerodromu)
    this.openUpsert({ airportId: this.airportFilter.value ?? undefined });
  }

  onEdit(item: ListFoundBaggageQueryDto): void {
    this.openUpsert({ foundBaggageId: item.id });
  }

  private openUpsert(data: FoundBaggageUpsertDialogData): void {
    this.dialog
      .open<FoundBaggageUpsertComponent, FoundBaggageUpsertDialogData, boolean>(FoundBaggageUpsertComponent, {
        width: '680px',
        maxWidth: '95vw',
        autoFocus: true,
        data
      })
      .afterClosed()
      .pipe(filter((saved) => saved === true))
      .subscribe(() => {
        const key = data.foundBaggageId ? 'FOUND_BAGGAGE.UPDATED' : 'FOUND_BAGGAGE.CREATED';
        this.toaster.success(this.translate.instant(key));
        this.loadPagedData();
      });
  }

  onDelete(item: ListFoundBaggageQueryDto): void {
    const name = `${this.translate.instant(baggageTypeLabelKey(item.baggageType))}, ${item.color} (${item.airportIataCode})`;

    this.dialogHelper
      .confirmDelete(name)
      .pipe(
        filter((result) => result?.button === DialogButton.DELETE),
        tap(() => this.startLoading()),
        switchMap(() => this.api.delete(item.id))
      )
      .subscribe({
        next: () => {
          this.toaster.success(this.translate.instant('FOUND_BAGGAGE.DELETED'));
          this.loadPagedData();
        },
        error: (err: HttpErrorResponse) => {
          this.stopLoading();
          // 409 = potvrđeno poklapanje (kad dođu #9/#10) → upozorenje, ne greška
          this.dialogHelper
            .open({
              type: err.status === 409 ? DialogType.WARNING : DialogType.ERROR,
              titleKey: 'FOUND_BAGGAGE.DELETE_FAILED',
              message: getErrorMessage(err),
              buttons: [{ type: DialogButton.OK, color: 'primary' }]
            })
            .subscribe();
        }
      });
  }

  private loadAirports(): void {
    const request = new ListAirportsRequest();
    request.paging = allItemsPaging;

    this.airportsApi
      .list(request)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (response) => (this.airports = response.items),
        error: (err) => this.toaster.error(getErrorMessage(err))
      });
  }
}
