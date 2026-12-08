import { BasePagedQuery } from '../../core/models/paging/base-paged-query';
import { PageResult } from '../../core/models/paging/page-result';

// === QUERIES (READ) ===

/**
 * Query parameters for GET /Flights (svi filteri su opcioni i kombinuju se sa "i")
 * Corresponds to: ListFlightsQuery.cs
 */
export class ListFlightsRequest extends BasePagedQuery {
  /** dio broja leta, npr. "TK10" */
  search?: string | null;
  airlineId?: number | null;
  /** let koji polijeće SA ili slijeće NA ovaj aerodrom */
  airportId?: number | null;
  /** polazak >= ovog trenutka (ISO, UTC) */
  departureFromUtc?: string | null;
  /** polazak < ovog trenutka (ISO, UTC) */
  departureToUtc?: string | null;
}

/**
 * Response item for GET /Flights
 * Corresponds to: ListFlightsQueryDto.cs (isti oblik kao GetFlightByIdQueryDto.cs)
 */
export interface ListFlightsQueryDto {
  id: number;
  /** npr. "TK1022" */
  flightNumber: string;
  airlineId: number;
  airlineIataCode: string;
  airlineName: string;
  departureAirportId: number;
  departureAirportIataCode: string;
  departureAirportName: string;
  departureCityName: string;
  arrivalAirportId: number;
  arrivalAirportIataCode: string;
  arrivalAirportName: string;
  arrivalCityName: string;
  /** ISO, UTC ("...Z") – DatePipe ga prikaže u lokalnom vremenu */
  departureTimeUtc: string;
  arrivalTimeUtc: string;
}

/**
 * Response for GET /Flights/{id}
 * Corresponds to: GetFlightByIdQueryDto.cs
 */
export type GetFlightByIdQueryDto = ListFlightsQueryDto;

export type ListFlightsResponse = PageResult<ListFlightsQueryDto>;

// === COMMANDS (WRITE) ===

/**
 * Command for POST /Flights and PUT /Flights/{id}
 * Corresponds to: CreateFlightCommand.cs / UpdateFlightCommand.cs
 */
export interface UpsertFlightCommand {
  flightNumber: string;
  airlineId: number;
  departureAirportId: number;
  arrivalAirportId: number;
  /** ISO, UTC */
  departureTimeUtc: string;
  /** ISO, UTC – mora biti nakon polaska */
  arrivalTimeUtc: string;
}

// === ASYNC VALIDATOR (issue #27) ===

/**
 * Query parameters for GET /Flights/check-number (Admin)
 * Corresponds to: CheckFlightNumberQuery.cs
 */
export interface CheckFlightNumberRequest {
  /** kako je korisnik upisao; server ga normalizuje ("tk 1022" → "TK1022") */
  flightNumber: string;
  /** ISO, UTC – bitan je samo dan (UTC) */
  departureTimeUtc: string;
  /** let koji se uređuje, da ne bude "duplikat samog sebe" */
  excludeFlightId?: number | null;
}

/**
 * Response for GET /Flights/check-number
 * Corresponds to: CheckFlightNumberQueryDto.cs
 */
export interface CheckFlightNumberQueryDto {
  flightNumber: string;
  isTaken: boolean;
}
