// payload kako dolazi iz JWT-a
export interface JwtPayloadDto {
  sub: string;
  email: string;
  is_admin: string;
  is_manager: string;
  is_employee: string;
  is_courier?: string;
  /** samo službenik ima ovaj claim */
  airport_id?: string;
  ver: string;
  iat: number;
  exp: number;
  aud: string;
  iss: string;
}
