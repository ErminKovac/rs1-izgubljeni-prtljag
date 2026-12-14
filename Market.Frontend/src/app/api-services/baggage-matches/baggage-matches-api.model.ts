import { BasePagedQuery } from '../../core/models/paging/base-paged-query';
import { PageResult } from '../../core/models/paging/page-result';
import { BaggageType } from '../found-baggage/found-baggage-api.model';
import { LostBaggageStatus } from '../lost-baggage/lost-baggage-api.model';

/** Why a pair is suggested – SAME numbers as MatchReason.cs */
export enum MatchReason {
  SameTag = 1,
  SameFlight = 2,
  SameAirport = 3,
  SameType = 4,
  SimilarColor = 5,
  SimilarDescription = 6
}

const REASON_KEYS: Record<MatchReason, string> = {
  [MatchReason.SameTag]: 'MATCHES.REASON.SAME_TAG',
  [MatchReason.SameFlight]: 'MATCHES.REASON.SAME_FLIGHT',
  [MatchReason.SameAirport]: 'MATCHES.REASON.SAME_AIRPORT',
  [MatchReason.SameType]: 'MATCHES.REASON.SAME_TYPE',
  [MatchReason.SimilarColor]: 'MATCHES.REASON.SIMILAR_COLOR',
  [MatchReason.SimilarDescription]: 'MATCHES.REASON.SIMILAR_DESCRIPTION'
};

export function matchReasonLabelKey(reason: MatchReason): string {
  return REASON_KEYS[reason] ?? '';
}

/** The employee's decision – SAME numbers as BaggageMatchStatus.cs (#10) */
export enum BaggageMatchStatus {
  Confirmed = 1,
  Rejected = 2
}

/** Body of POST /BaggageMatches – corresponds to: DecideMatchCommand.cs */
export interface DecideMatchCommand {
  reportId: number;
  foundBaggageId: number;
  decision: BaggageMatchStatus;
  note?: string | null;
}

/** Corresponds to: DecideMatchResult */
export interface DecideMatchResult {
  id: number;
  status: BaggageMatchStatus;
  score: number;
  reportStatus: LostBaggageStatus;
}

/** Default lowest score, same as BaggageMatchScorer.DefaultMinScore */
export const DEFAULT_MIN_SCORE = 30;

/**
 * Query parameters for GET /BaggageMatches/suggestions
 * Corresponds to: ListMatchSuggestionsQuery.cs
 */
export class ListMatchSuggestionsRequest extends BasePagedQuery {
  reportId?: number | null;
  foundBaggageId?: number | null;
  airportId?: number | null;
  minScore?: number | null = DEFAULT_MIN_SCORE;
}

/** Corresponds to: MatchSuggestionReportDto.cs */
export interface MatchSuggestionReportDto {
  id: number;
  referenceNumber: string;
  passengerName: string;
  flightNumber: string;
  arrivalAirportIataCode: string;
  flightDepartureTimeUtc: string;
  tagNumber: string | null;
  baggageType: BaggageType;
  color: string;
  description: string;
  status: LostBaggageStatus;
  reportedAtUtc: string;
}

/** Corresponds to: MatchSuggestionFoundDto.cs */
export interface MatchSuggestionFoundDto {
  id: number;
  airportIataCode: string;
  flightNumber: string | null;
  tagNumber: string | null;
  baggageType: BaggageType;
  color: string;
  description: string;
  foundAtUtc: string;
}

/** Corresponds to: ListMatchSuggestionsQueryDto.cs */
export interface ListMatchSuggestionsQueryDto {
  /** 0-100 */
  score: number;
  reasons: MatchReason[];
  report: MatchSuggestionReportDto;
  found: MatchSuggestionFoundDto;
}

export type ListMatchSuggestionsResponse = PageResult<ListMatchSuggestionsQueryDto>;
