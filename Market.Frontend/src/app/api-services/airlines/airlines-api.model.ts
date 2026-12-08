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
}

export type ListAirlinesResponse = PageResult<ListAirlinesQueryDto>;
