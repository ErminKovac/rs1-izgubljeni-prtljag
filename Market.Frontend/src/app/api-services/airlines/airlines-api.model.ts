import { BasePagedQuery } from '../../core/models/paging/base-paged-query';
import { PageResult } from '../../core/models/paging/page-result';

// === QUERIES (READ) ===

/**
 * Query parameters for GET /Airlines
 * Corresponds to: ListAirlinesQuery.cs
 */
export class ListAirlinesRequest extends BasePagedQuery {
  /** naziv ili IATA oznaka aviokompanije */
  search?: string | null;
  /** true = samo one koje imaju letove, false = samo one bez letova, null = sve */
  hasFlights?: boolean | null;
}

/**
 * Response item for GET /Airlines
 * Corresponds to: ListAirlinesQueryDto.cs
 */
export interface ListAirlinesQueryDto {
  id: number;
  /** IATA, npr. "TK" – ujedno i početak broja leta (TK1022) */
  iataCode: string;
  name: string;
  /** u KM */
  maxCompensationAmount: number;
  /** dana potrage prije nego što se prtljag proglasi izgubljenim */
  searchPeriodDays: number;
  /** aviokompanija s letovima se ne može obrisati niti joj se može promijeniti IATA oznaka */
  flightsCount: number;
}

export type ListAirlinesResponse = PageResult<ListAirlinesQueryDto>;

/**
 * Response for GET /Airlines/{id}
 * Corresponds to: GetAirlineByIdQueryDto.cs
 */
export type GetAirlineByIdQueryDto = ListAirlinesQueryDto;

// === COMMANDS (WRITE) ===

/**
 * Command for POST /Airlines and PUT /Airlines/{id}
 * Corresponds to: CreateAirlineCommand.cs / UpdateAirlineCommand.cs
 */
export interface UpsertAirlineCommand {
  iataCode: string;
  name: string;
  maxCompensationAmount: number;
  searchPeriodDays: number;
}
