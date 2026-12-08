export interface CurrentUserDto {
  userId: number;
  email: string;
  isAdmin: boolean;
  isManager: boolean;
  isEmployee: boolean;
  /** kurir (issue #5) */
  isCourier: boolean;
  /** aerodrom službenika (claim "airport_id"); null za ostale */
  airportId: number | null;
  tokenVersion: number;
}
