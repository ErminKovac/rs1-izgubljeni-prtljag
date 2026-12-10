import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import { LostBaggageApiService } from '../../../api-services/lost-baggage/lost-baggage-api.service';
import {
  LOST_BAGGAGE_STATUS_OPTIONS,
  LostBaggageStatus,
  lostBaggageStatusLabelKey,
  lostBaggageStatusTone,
  ListMyLostBaggageReportsQueryDto,
  ListMyLostBaggageReportsRequest
} from '../../../api-services/lost-baggage/lost-baggage-api.model';
import { baggageTypeLabelKey } from '../../../api-services/found-baggage/found-baggage-api.model';
import { BaseListPagedComponent } from '../../../core/components/base-classes/base-list-paged-component';
import { getErrorMessage } from '../../../core/interceptors/error-logging-interceptor.service';

/**
 * My reports (/client/lost-baggage, #7): the logged-in passenger's own lost baggage reports.
 * Paging and filters run on the backend; the server itself limits the list to this passenger.
 */
@Component({
  selector: 'app-my-lost-baggage',
  standalone: false,
  templateUrl: './my-lost-baggage.component.html',
  styleUrl: './my-lost-baggage.component.scss'
})
export class MyLostBaggageComponent
  extends BaseListPagedComponent<ListMyLostBaggageReportsQueryDto, ListMyLostBaggageReportsRequest>
  implements OnInit
{
  private api = inject(LostBaggageApiService);
  private destroyRef = inject(DestroyRef);

  readonly statuses = LOST_BAGGAGE_STATUS_OPTIONS;
  readonly statusLabelKey = lostBaggageStatusLabelKey;
  readonly statusTone = lostBaggageStatusTone;
  readonly typeLabelKey = baggageTypeLabelKey;

  readonly searchControl = new FormControl('', { nonNullable: true });
  readonly statusFilter = new FormControl<LostBaggageStatus | null>(null);

  constructor() {
    super();
    this.request = new ListMyLostBaggageReportsRequest();
  }

  ngOnInit(): void {
    this.initList();

    // wait 300 ms until the passenger stops typing
    this.searchControl.valueChanges
      .pipe(debounceTime(300), distinctUntilChanged(), takeUntilDestroyed(this.destroyRef))
      .subscribe((term) => {
        this.request.search = term;
        this.reloadFromFirstPage();
      });

    this.statusFilter.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((status) => {
      this.request.status = status;
      this.reloadFromFirstPage();
    });
  }

  protected loadPagedData(): void {
    this.startLoading();

    this.api
      .listMine(this.request)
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
    return !!this.searchControl.value || this.statusFilter.value !== null;
  }

  /** clears both filters and loads the list once (emitEvent: false) */
  clearFilters(): void {
    this.searchControl.setValue('', { emitEvent: false });
    this.statusFilter.setValue(null, { emitEvent: false });
    this.request = new ListMyLostBaggageReportsRequest();
    this.loadPagedData();
  }
}
