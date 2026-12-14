import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { HttpErrorResponse } from '@angular/common/http';
import { FormControl } from '@angular/forms';
import { TranslateService } from '@ngx-translate/core';
import { filter, switchMap, tap } from 'rxjs';
import { BaggageMatchesApiService } from '../../../api-services/baggage-matches/baggage-matches-api.service';
import {
  BaggageMatchStatus,
  DEFAULT_MIN_SCORE,
  ListMatchSuggestionsQueryDto,
  ListMatchSuggestionsRequest,
  matchReasonLabelKey
} from '../../../api-services/baggage-matches/baggage-matches-api.model';
import { baggageTypeLabelKey } from '../../../api-services/found-baggage/found-baggage-api.model';
import { AirportsApiService } from '../../../api-services/airports/airports-api.service';
import { ListAirportsQueryDto, ListAirportsRequest } from '../../../api-services/airports/airports-api.model';
import { BaseListPagedComponent } from '../../../core/components/base-classes/base-list-paged-component';
import { getErrorMessage } from '../../../core/interceptors/error-logging-interceptor.service';
import { allItemsPaging } from '../../../core/models/paging/paging-utils';
import { ToasterService } from '../../../core/services/toaster.service';
import { DialogHelperService } from '../../shared/services/dialog-helper.service';
import { DialogButton, DialogType } from '../../shared/models/dialog-config.model';

/**
 * Match suggestions (/admin/match-suggestions, #9): pairs "lost report ↔ found item" with a score 0-100,
 * best first. The score is computed on the server (BaggageMatchScorer).
 * The employee confirms or rejects a pair after a confirmation dialog (#10); the pair then leaves the list.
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
  private translate = inject(TranslateService);
  private dialogHelper = inject(DialogHelperService);
  private destroyRef = inject(DestroyRef);

  readonly reasonLabelKey = matchReasonLabelKey;
  readonly Decision = BaggageMatchStatus;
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

  /**
   * Confirm or reject a pair. A dialog asks first, because a confirmation changes the passenger's report
   * ("Matched") and takes the found item off the list for all other reports.
   */
  onDecide(s: ListMatchSuggestionsQueryDto, decision: BaggageMatchStatus): void {
    const confirm = decision === BaggageMatchStatus.Confirmed;
    const params = {
      reference: s.report.referenceNumber,
      passenger: s.report.passengerName,
      found: `${this.translate.instant(baggageTypeLabelKey(s.found.baggageType))}, ${s.found.color} (${s.found.airportIataCode})`
    };

    this.dialogHelper
      .open({
        type: confirm ? DialogType.QUESTION : DialogType.WARNING,
        titleKey: confirm ? 'MATCHES.CONFIRM_TITLE' : 'MATCHES.REJECT_TITLE',
        messageKey: confirm ? 'MATCHES.CONFIRM_MESSAGE' : 'MATCHES.REJECT_MESSAGE',
        messageParams: params,
        icon: confirm ? 'task_alt' : 'block',
        buttons: [
          { type: DialogButton.CANCEL },
          {
            type: DialogButton.YES,
            translationKey: confirm ? 'MATCHES.CONFIRM' : 'MATCHES.REJECT',
            color: confirm ? 'primary' : 'warn'
          }
        ]
      })
      .pipe(
        filter((result) => result?.button === DialogButton.YES),
        tap(() => this.startLoading()),
        switchMap(() => this.api.decide({ reportId: s.report.id, foundBaggageId: s.found.id, decision }))
      )
      .subscribe({
        next: () => {
          this.toaster.success(this.translate.instant(confirm ? 'MATCHES.CONFIRMED' : 'MATCHES.REJECTED', params));
          this.loadPagedData();
        },
        error: (err: HttpErrorResponse) => {
          this.stopLoading();
          // 409 = someone else already decided (or confirmed the found item) → warning, then refresh the list
          this.dialogHelper
            .open({
              type: err.status === 409 ? DialogType.WARNING : DialogType.ERROR,
              titleKey: 'MATCHES.DECIDE_FAILED',
              message: getErrorMessage(err),
              buttons: [{ type: DialogButton.OK, color: 'primary' }]
            })
            .subscribe(() => this.loadPagedData());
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
