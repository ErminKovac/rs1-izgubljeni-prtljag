import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { HttpErrorResponse } from '@angular/common/http';
import { FormControl } from '@angular/forms';
import { MatDialog } from '@angular/material/dialog';
import { TranslateService } from '@ngx-translate/core';
import { debounceTime, distinctUntilChanged, filter, forkJoin, switchMap, tap } from 'rxjs';
import { FlightsApiService } from '../../../api-services/flights/flights-api.service';
import { ListFlightsQueryDto, ListFlightsRequest } from '../../../api-services/flights/flights-api.model';
import { AirlinesApiService } from '../../../api-services/airlines/airlines-api.service';
import {
  ListAirlinesQueryDto,
  ListAirlinesRequest
} from '../../../api-services/airlines/airlines-api.model';
import { AirportsApiService } from '../../../api-services/airports/airports-api.service';
import {
  ListAirportsQueryDto,
  ListAirportsRequest
} from '../../../api-services/airports/airports-api.model';
import { BaseListPagedComponent } from '../../../core/components/base-classes/base-list-paged-component';
import { getErrorMessage } from '../../../core/interceptors/error-logging-interceptor.service';
import { allItemsPaging } from '../../../core/models/paging/paging-utils';
import { ToasterService } from '../../../core/services/toaster.service';
import { DialogHelperService } from '../../shared/services/dialog-helper.service';
import { DialogButton, DialogType } from '../../shared/models/dialog-config.model';
import { FlightUpsertComponent, FlightUpsertDialogData } from './flight-upsert/flight-upsert.component';

/**
 * Letovi (/admin/flights): lista sa paging-om i filterima koji se primjenjuju NA BACKENDU
 * (broj leta, aviokompanija, aerodrom, datum polaska), dodavanje i uređivanje (dijalog
 * FlightUpsertComponent) i brisanje uz modal za potvrdu.
 */
@Component({
  selector: 'app-flights',
  standalone: false,
  templateUrl: './flights.component.html',
  styleUrl: './flights.component.scss'
})
export class FlightsComponent
  extends BaseListPagedComponent<ListFlightsQueryDto, ListFlightsRequest>
  implements OnInit
{
  private api = inject(FlightsApiService);
  private airlinesApi = inject(AirlinesApiService);
  private airportsApi = inject(AirportsApiService);
  private dialog = inject(MatDialog);
  private dialogHelper = inject(DialogHelperService);
  private toaster = inject(ToasterService);
  private translate = inject(TranslateService);
  private destroyRef = inject(DestroyRef);

  readonly displayedColumns = ['flightNumber', 'airline', 'route', 'departure', 'arrival', 'actions'];

  readonly searchControl = new FormControl('', { nonNullable: true });
  readonly airlineFilter = new FormControl<number | null>(null);
  readonly airportFilter = new FormControl<number | null>(null);
  /** kalendarski dan polaska (lokalno vrijeme korisnika) */
  readonly dateFilter = new FormControl<Date | null>(null);

  airlines: ListAirlinesQueryDto[] = [];
  airports: ListAirportsQueryDto[] = [];

  constructor() {
    super();
    this.request = new ListFlightsRequest();
  }

  ngOnInit(): void {
    this.initList();
    this.loadFilterOptions();

    this.searchControl.valueChanges
      .pipe(debounceTime(300), distinctUntilChanged(), takeUntilDestroyed(this.destroyRef))
      .subscribe((term) => {
        this.request.search = term;
        this.reloadFromFirstPage();
      });

    this.airlineFilter.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((airlineId) => {
        this.request.airlineId = airlineId;
        this.reloadFromFirstPage();
      });

    this.airportFilter.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((airportId) => {
        this.request.airportId = airportId;
        this.reloadFromFirstPage();
      });

    this.dateFilter.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((date) => {
        // "letovi na dan X" = polazak od lokalne ponoći tog dana do lokalne ponoći sljedećeg dana.
        // toISOString() pretvara lokalno vrijeme u UTC, pa server filtrira tačno korisnikov dan
        // (npr. 15.12. u Sarajevu = od 14.12. 23:00 UTC do 15.12. 23:00 UTC).
        if (date) {
          const start = new Date(date.getFullYear(), date.getMonth(), date.getDate());
          const end = new Date(date.getFullYear(), date.getMonth(), date.getDate() + 1);
          this.request.departureFromUtc = start.toISOString();
          this.request.departureToUtc = end.toISOString();
        } else {
          this.request.departureFromUtc = null;
          this.request.departureToUtc = null;
        }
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
      this.airlineFilter.value !== null ||
      this.airportFilter.value !== null ||
      this.dateFilter.value !== null
    );
  }

  /** briše sve filtere i učitava listu samo jednom (emitEvent: false) */
  clearFilters(): void {
    this.searchControl.setValue('', { emitEvent: false });
    this.airlineFilter.setValue(null, { emitEvent: false });
    this.airportFilter.setValue(null, { emitEvent: false });
    this.dateFilter.setValue(null, { emitEvent: false });
    this.request = new ListFlightsRequest();
    this.loadPagedData();
  }

  onCreate(): void {
    this.openUpsert({});
  }

  onEdit(flight: ListFlightsQueryDto): void {
    this.openUpsert({ flightId: flight.id });
  }

  private openUpsert(data: FlightUpsertDialogData): void {
    this.dialog
      .open<FlightUpsertComponent, FlightUpsertDialogData, boolean>(FlightUpsertComponent, {
        width: '640px',
        maxWidth: '95vw',
        autoFocus: true,
        data
      })
      .afterClosed()
      .pipe(filter((saved) => saved === true))
      .subscribe(() => {
        const key = data.flightId ? 'FLIGHTS.UPDATED' : 'FLIGHTS.CREATED';
        this.toaster.success(this.translate.instant(key));
        this.loadPagedData();
      });
  }

  onDelete(flight: ListFlightsQueryDto): void {
    this.dialogHelper
      .confirmDelete(
        `${flight.flightNumber} (${flight.departureAirportIataCode} → ${flight.arrivalAirportIataCode})`
      )
      .pipe(
        filter((result) => result?.button === DialogButton.DELETE),
        tap(() => this.startLoading()),
        switchMap(() => this.api.delete(flight.id))
      )
      .subscribe({
        next: () => {
          this.toaster.success(this.translate.instant('FLIGHTS.DELETED'));
          this.loadPagedData();
        },
        error: (err: HttpErrorResponse) => {
          this.stopLoading();
          this.dialogHelper
            .open({
              type: err.status === 409 ? DialogType.WARNING : DialogType.ERROR,
              titleKey: 'FLIGHTS.DELETE_FAILED',
              message: getErrorMessage(err),
              buttons: [{ type: DialogButton.OK, color: 'primary' }]
            })
            .subscribe();
        }
      });
  }

  private loadFilterOptions(): void {
    const airlinesRequest = new ListAirlinesRequest();
    airlinesRequest.paging = allItemsPaging;
    const airportsRequest = new ListAirportsRequest();
    airportsRequest.paging = allItemsPaging;

    forkJoin({
      airlines: this.airlinesApi.list(airlinesRequest),
      airports: this.airportsApi.list(airportsRequest)
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ airlines, airports }) => {
          this.airlines = airlines.items;
          this.airports = airports.items;
        },
        error: (err) => this.toaster.error(getErrorMessage(err))
      });
  }
}
