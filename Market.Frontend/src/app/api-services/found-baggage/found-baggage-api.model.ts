import { BasePagedQuery } from '../../core/models/paging/base-paged-query';
import { PageResult } from '../../core/models/paging/page-result';

/**
 * Vrsta prtljaga – ISTI brojevi kao enum BaggageType.cs na backendu (API šalje broj).
 */
export enum BaggageType {
  Suitcase = 1,
  Backpack = 2,
  Bag = 3,
  SportsEquipment = 4,
  Stroller = 5,
  Other = 99
}

/** vrste za dropdown, sa ključem prevoda (BAGGAGE_TYPES.*) */
export const BAGGAGE_TYPE_OPTIONS: { value: BaggageType; labelKey: string }[] = [
  { value: BaggageType.Suitcase, labelKey: 'BAGGAGE_TYPES.SUITCASE' },
  { value: BaggageType.Backpack, labelKey: 'BAGGAGE_TYPES.BACKPACK' },
  { value: BaggageType.Bag, labelKey: 'BAGGAGE_TYPES.BAG' },
  { value: BaggageType.SportsEquipment, labelKey: 'BAGGAGE_TYPES.SPORTS_EQUIPMENT' },
  { value: BaggageType.Stroller, labelKey: 'BAGGAGE_TYPES.STROLLER' },
  { value: BaggageType.Other, labelKey: 'BAGGAGE_TYPES.OTHER' }
];

/** ključ prevoda za vrstu (za prikaz u tabeli) */
export function baggageTypeLabelKey(type: BaggageType): string {
  return BAGGAGE_TYPE_OPTIONS.find((o) => o.value === type)?.labelKey ?? 'BAGGAGE_TYPES.OTHER';
}

// === QUERIES (READ) ===

/**
 * Query parameters for GET /FoundBaggage (svi filteri opcioni, kombinuju se sa "i")
 * Corresponds to: ListFoundBaggageQuery.cs
 */
export class ListFoundBaggageRequest extends BasePagedQuery {
  /** oznaka prtljaga ili dio opisa */
  search?: string | null;
  airportId?: number | null;
  baggageType?: BaggageType | null;
  /** dio naziva boje, npr. "plav" */
  color?: string | null;
  /** pronađen >= ovog trenutka (ISO, UTC) */
  foundFromUtc?: string | null;
  /** pronađen < ovog trenutka (ISO, UTC) */
  foundToUtc?: string | null;
}

/**
 * Response item for GET /FoundBaggage
 * Corresponds to: ListFoundBaggageQueryDto.cs (isti oblik kao GetFoundBaggageByIdQueryDto.cs)
 */
export interface ListFoundBaggageQueryDto {
  id: number;
  airportId: number;
  airportIataCode: string;
  airportName: string;
  flightId: number | null;
  flightNumber: string | null;
  tagNumber: string | null;
  baggageType: BaggageType;
  color: string;
  description: string;
  /** ISO, UTC */
  foundAtUtc: string;
  recordedById: number;
  recordedByName: string;
}

/**
 * Response for GET /FoundBaggage/{id}
 * Corresponds to: GetFoundBaggageByIdQueryDto.cs
 */
export type GetFoundBaggageByIdQueryDto = ListFoundBaggageQueryDto;

export type ListFoundBaggageResponse = PageResult<ListFoundBaggageQueryDto>;

// === COMMANDS (WRITE) ===

/**
 * Command for POST /FoundBaggage and PUT /FoundBaggage/{id}
 * Corresponds to: CreateFoundBaggageCommand.cs / UpdateFoundBaggageCommand.cs
 * (ko je evidentirao, server uzima iz tokena – ne šalje se)
 */
export interface UpsertFoundBaggageCommand {
  airportId: number;
  flightId: number | null;
  tagNumber: string | null;
  baggageType: BaggageType;
  color: string;
  description: string;
  /** ISO, UTC – ne smije biti u budućnosti */
  foundAtUtc: string;
}
