import { BaggageType } from '../found-baggage/found-baggage-api.model';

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
