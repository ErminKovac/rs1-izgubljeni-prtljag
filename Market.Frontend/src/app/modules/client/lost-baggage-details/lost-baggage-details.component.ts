import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { HttpErrorResponse } from '@angular/common/http';
import { ActivatedRoute } from '@angular/router';
import { map, switchMap, tap } from 'rxjs';
import { LostBaggageApiService } from '../../../api-services/lost-baggage/lost-baggage-api.service';
import {
  GetMyLostBaggageReportByIdQueryDto,
  LOST_BAGGAGE_HAPPY_PATH,
  LostBaggageStatus,
  lostBaggageStatusLabelKey,
  lostBaggageStatusTone,
  StatusChangedBy
} from '../../../api-services/lost-baggage/lost-baggage-api.model';
import { baggageTypeLabelKey } from '../../../api-services/found-baggage/found-baggage-api.model';
import { getErrorMessage } from '../../../core/interceptors/error-logging-interceptor.service';

/**
 * Details of one of my reports (/client/lost-baggage/:id, #7): current status, flight and baggage,
 * and the status history (#11).
 */
@Component({
  selector: 'app-lost-baggage-details',
  standalone: false,
  templateUrl: './lost-baggage-details.component.html',
  styleUrl: './lost-baggage-details.component.scss'
})
export class LostBaggageDetailsComponent implements OnInit {
  private api = inject(LostBaggageApiService);
  private route = inject(ActivatedRoute);
  private destroyRef = inject(DestroyRef);

  readonly steps = LOST_BAGGAGE_HAPPY_PATH;
  readonly statusLabelKey = lostBaggageStatusLabelKey;
  readonly statusTone = lostBaggageStatusTone;
  readonly typeLabelKey = baggageTypeLabelKey;

  report: GetMyLostBaggageReportByIdQueryDto | null = null;
  isLoading = true;
  /** 404: the report does not exist or belongs to someone else (the server does not say which) */
  notFound = false;
  errorMessage: string | null = null;

  ngOnInit(): void {
    // switchMap: going from one report to another cancels the old request
    this.route.paramMap
      .pipe(
        map((params) => Number(params.get('id'))),
        tap(() => {
          this.isLoading = true;
          this.notFound = false;
          this.errorMessage = null;
        }),
        switchMap((id) => this.api.getMineById(id)),
        takeUntilDestroyed(this.destroyRef)
      )
      .subscribe({
        next: (report) => {
          this.report = report;
          this.isLoading = false;
        },
        error: (err: HttpErrorResponse) => {
          this.isLoading = false;
          if (err.status === 404 || err.status === 400) {
            this.notFound = true;
          } else {
            this.errorMessage = getErrorMessage(err);
          }
        }
      });
  }

  /** translation key of "who changed it" in the history */
  changedByLabelKey(changedBy: StatusChangedBy): string {
    switch (changedBy) {
      case StatusChangedBy.Passenger:
        return 'LOST_BAGGAGE.HISTORY.BY_YOU';
      case StatusChangedBy.Staff:
        return 'LOST_BAGGAGE.HISTORY.BY_STAFF';
      default:
        return 'LOST_BAGGAGE.HISTORY.BY_SYSTEM';
    }
  }

  /** newest change on top, as in a timeline */
  get historyNewestFirst() {
    return [...(this.report?.statusHistory ?? [])].reverse();
  }

  /** the search ended without the bag (declared lost / compensated) → no "normal path" steps */
  get isLostPath(): boolean {
    return (
      this.report?.status === LostBaggageStatus.DeclaredLost || this.report?.status === LostBaggageStatus.Compensated
    );
  }

  /** done = before the current status, current = the current status */
  stepState(step: LostBaggageStatus): 'done' | 'current' | 'todo' {
    const current = this.steps.indexOf(this.report!.status);
    const index = this.steps.indexOf(step);
    if (index < current) return 'done';
    return index === current ? 'current' : 'todo';
  }
}
