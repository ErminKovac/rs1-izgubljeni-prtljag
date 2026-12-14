import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { BaggageMatchesApiService } from '../../../api-services/baggage-matches/baggage-matches-api.service';
import {
  DEFAULT_MIN_SCORE,
  ListMatchSuggestionsQueryDto,
  ListMatchSuggestionsRequest,
  matchReasonLabelKey
} from '../../../api-services/baggage-matches/baggage-matches-api.model';
import { AirportsApiService } from '../../../api-services/airports/airports-api.service';
import { ListAirportsQueryDto, ListAirportsRequest } from '../../../api-services/airports/airports-api.model';
import { BaseListPagedComponent } from '../../../core/components/base-classes/base-list-paged-component';
import { getErrorMessage } from '../../../core/interceptors/error-logging-interceptor.service';
import { allItemsPaging } from '../../../core/models/paging/paging-utils';
import { ToasterService } from '../../../core/services/toaster.service';

/**
 * Match suggestions (/admin/match-suggestions, #9): pairs "lost report ↔ found item" with a score 0-100,
 * best first. The score is computed on the server (BaggageMatchScorer); confirming or rejecting comes with #10.
 */
@Component({
  selector: 'app-match-suggestions',
  standalone: false,
  templateUrl: './match-suggestions.component.html',
  styleUrl: './match-suggestions.component.scss'
})
export class MatchSuggestionsComponent
  extends BaseListPagedComponent<ListMatchSuggestionsQueryDto, ListMatchSuggestionsRequest>
  implements OnInit
{
  private api = inject(BaggageMatchesApiService);
  private airportsApi = inject(AirportsApiService);
  private toaster = inject(ToasterService);
  private destroyRef = inject(DestroyRef);

  readonly reasonLabelKey = matchReasonLabelKey;
  readonly minScoreOptions = [30, 50, 70, 90];

  readonly airportFilter = new FormControl<number | null>(null);
  readonly minScoreFilter = new FormControl<number>(DEFAULT_MIN_SCORE, { nonNullable: true });

  airports: ListAirportsQueryDto[] = [];

  constructor() {
    super();
    this.request = new ListMatchSuggestionsRequest();
  }

  ngOnInit(): void {
    this.initList();
    this.loadAirports();

    this.airportFilter.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((airportId) => {
      this.request.airportId = airportId;
      this.reloadFromFirstPage();
    });

    this.minScoreFilter.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((minScore) => {
      this.request.minScore = minScore;
      this.reloadFromFirstPage();
    });
  }

  protected loadPagedData(): void {
    this.startLoading();

    this.api
      .suggestions(this.request)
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

  /** colour of the score: strong (≥ 70), medium (≥ 50) or weak */
  scoreLevel(score: number): 'high' | 'medium' | 'low' {
    if (score >= 70) return 'high';
    return score >= 50 ? 'medium' : 'low';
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
