import { BaggageType } from '../found-baggage/found-baggage-api.model';
import { BasePagedQuery } from '../../core/models/paging/base-paged-query';
import { PageResult } from '../../core/models/paging/page-result';

/**
 * Status of a lost baggage report – SAME numbers as LostBaggageStatus.cs on the backend (the API sends the number).
 * Normal path: Reported → Searching → Matched → OutForDelivery → Delivered;
 * when the search period runs out: Searching → DeclaredLost → Compensated.
 */
export enum LostBaggageStatus {
  Reported = 1,
  Searching = 2,
  Matched = 3,
  OutForDelivery = 4,
  Delivered = 5,
  DeclaredLost = 6,
  Compensated = 7
}

/** translation key of a status (LOST_BAGGAGE.STATUS.*) */
const STATUS_LABEL_KEYS: Record<LostBaggageStatus, string> = {
  [LostBaggageStatus.Reported]: 'LOST_BAGGAGE.STATUS.REPORTED',
  [LostBaggageStatus.Searching]: 'LOST_BAGGAGE.STATUS.SEARCHING',
  [LostBaggageStatus.Matched]: 'LOST_BAGGAGE.STATUS.MATCHED',
  [LostBaggageStatus.OutForDelivery]: 'LOST_BAGGAGE.STATUS.OUT_FOR_DELIVERY',
  [LostBaggageStatus.Delivered]: 'LOST_BAGGAGE.STATUS.DELIVERED',
  [LostBaggageStatus.DeclaredLost]: 'LOST_BAGGAGE.STATUS.DECLARED_LOST',
  [LostBaggageStatus.Compensated]: 'LOST_BAGGAGE.STATUS.COMPENSATED'
};

export function lostBaggageStatusLabelKey(status: LostBaggageStatus): string {
  return STATUS_LABEL_KEYS[status] ?? 'LOST_BAGGAGE.STATUS.REPORTED';
}

/** all statuses in order, for the status filter */
export const LOST_BAGGAGE_STATUS_OPTIONS = (Object.keys(STATUS_LABEL_KEYS).map(Number) as LostBaggageStatus[]).map(
  (value) => ({ value, labelKey: STATUS_LABEL_KEYS[value] })
);

/** colour group of the status chip: new → blue, in progress → amber, good end → green, lost → red */
export type LostBaggageStatusTone = 'new' | 'progress' | 'done' | 'lost';

export function lostBaggageStatusTone(status: LostBaggageStatus): LostBaggageStatusTone {
  switch (status) {
    case LostBaggageStatus.Reported:
      return 'new';
    case LostBaggageStatus.Delivered:
    case LostBaggageStatus.Compensated:
      return 'done';
    case LostBaggageStatus.DeclaredLost:
      return 'lost';
    default:
      return 'progress';
  }
}

/** the normal path of a report, shown as steps on the details page */
export const LOST_BAGGAGE_HAPPY_PATH: LostBaggageStatus[] = [
  LostBaggageStatus.Reported,
  LostBaggageStatus.Searching,
  LostBaggageStatus.Matched,
  LostBaggageStatus.OutForDelivery,
  LostBaggageStatus.Delivered
];

// === COMMANDS (WRITE) ===

/**
 * Command for POST /LostBaggageReports
 * Corresponds to: CreateLostBaggageReportCommand.cs
 * (the passenger and the status are set by the server – not sent)
 */
export interface CreateLostBaggageReportCommand {
  flightId: number;
  tagNumber: string | null;
  baggageType: BaggageType;
  color: string;
  description: string;
}

/**
 * Response "201 Created" of POST /LostBaggageReports
 * Corresponds to: CreateLostBaggageReportResult.cs
 */
export interface CreateLostBaggageReportResult {
  id: number;
  /** e.g. "LB000042" – the passenger quotes it when asking about the report */
  referenceNumber: string;
  status: LostBaggageStatus;
  /** ISO, UTC */
  reportedAtUtc: string;
}

// === QUERIES (READ) ===

/**
 * Query parameters for GET /LostBaggageReports/my
 * Corresponds to: ListMyLostBaggageReportsQuery.cs (the passenger comes from the token)
 */
export class ListMyLostBaggageReportsRequest extends BasePagedQuery {
  status?: LostBaggageStatus | null;
  /** reference number (LB000042), tag number or part of the description */
  search?: string | null;
}

/**
 * Item of GET /LostBaggageReports/my
 * Corresponds to: ListMyLostBaggageReportsQueryDto.cs
 */
export interface ListMyLostBaggageReportsQueryDto {
  id: number;
  referenceNumber: string;
  flightId: number;
  flightNumber: string;
  departureAirportIataCode: string;
  arrivalAirportIataCode: string;
  /** ISO, UTC */
  flightDepartureTimeUtc: string;
  tagNumber: string | null;
  baggageType: BaggageType;
  color: string;
  status: LostBaggageStatus;
  /** ISO, UTC */
  reportedAtUtc: string;
}

export type ListMyLostBaggageReportsResponse = PageResult<ListMyLostBaggageReportsQueryDto>;

/**
 * Response of GET /LostBaggageReports/my/{id}
 * Corresponds to: GetMyLostBaggageReportByIdQueryDto.cs
 */
export interface GetMyLostBaggageReportByIdQueryDto {
  id: number;
  referenceNumber: string;
  flightId: number;
  flightNumber: string;
  airlineName: string;
  departureAirportIataCode: string;
  departureAirportName: string;
  arrivalAirportIataCode: string;
  arrivalAirportName: string;
  /** ISO, UTC */
  flightDepartureTimeUtc: string;
  /** ISO, UTC */
  flightArrivalTimeUtc: string;
  tagNumber: string | null;
  baggageType: BaggageType;
  color: string;
  description: string;
  status: LostBaggageStatus;
  /** ISO, UTC */
  reportedAtUtc: string;
  /** all status changes, oldest first (#11) */
  statusHistory: LostBaggageStatusHistoryItemDto[];
}

/** Who changed the status, as the passenger sees it – SAME numbers as StatusChangedBy.cs */
export enum StatusChangedBy {
  Passenger = 1,
  Staff = 2,
  System = 3
}

/** Corresponds to: LostBaggageStatusHistoryItemDto.cs */
export interface LostBaggageStatusHistoryItemDto {
  /** null for the first row (report created) */
  oldStatus: LostBaggageStatus | null;
  newStatus: LostBaggageStatus;
  /** ISO, UTC */
  changedAtUtc: string;
  changedBy: StatusChangedBy;
  note: string | null;
}
