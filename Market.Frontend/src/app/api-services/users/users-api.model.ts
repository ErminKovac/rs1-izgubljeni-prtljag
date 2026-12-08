import { BasePagedQuery } from '../../core/models/paging/base-paged-query';
import { PageResult } from '../../core/models/paging/page-result';

/**
 * Filter uloge na listi korisnika (iste vrijednosti kao UserRole.cs na backendu; enum ide kao broj).
 * Putnik = korisnik bez ijedne uloge.
 */
export enum UserRole {
  Passenger = 1,
  Employee = 2,
  Courier = 3,
  Admin = 4
}

export const USER_ROLE_OPTIONS: { value: UserRole; labelKey: string }[] = [
  { value: UserRole.Passenger, labelKey: 'USERS.ROLES.PASSENGER' },
  { value: UserRole.Employee, labelKey: 'USERS.ROLES.EMPLOYEE' },
  { value: UserRole.Courier, labelKey: 'USERS.ROLES.COURIER' },
  { value: UserRole.Admin, labelKey: 'USERS.ROLES.ADMIN' }
];

/**
 * Query parameters for GET /Users (Admin)
 * Corresponds to: ListUsersQuery.cs
 */
export class ListUsersRequest extends BasePagedQuery {
  /** ime, prezime ili email */
  search?: string | null;
  role?: UserRole | null;
  /** samo službenici ovog aerodroma */
  airportId?: number | null;
}

/**
 * Response item for GET /Users and GET /Users/{id}
 * Corresponds to: UserRolesDto.cs
 */
export interface UserRolesDto {
  id: number;
  firstname: string;
  lastname: string;
  email: string;
  isAdmin: boolean;
  isEmployee: boolean;
  isCourier: boolean;
  airportId: number | null;
  airportIataCode: string | null;
  airportName: string | null;
  isEnabled: boolean;
}

export type ListUsersResponse = PageResult<UserRolesDto>;

/**
 * Command for PUT /Users/{id}/roles (Admin) → 204
 * Corresponds to: UpdateUserRolesCommand.cs
 */
export interface UpdateUserRolesCommand {
  isAdmin: boolean;
  isEmployee: boolean;
  isCourier: boolean;
  /** obavezno za službenika, null za ostale */
  airportId: number | null;
}
