import { CurrentUserDto } from './current-user.dto';

/**
 * Roles of the lost-baggage app (issue #5).
 * A passenger is a user with no other role: not an admin, an employee or a courier
 * (same rule as the backend's "Passenger" filter in ListUsersQuery).
 */
export type AppRole = 'admin' | 'employee' | 'courier' | 'passenger';

/** One role or a list of roles; a list means "any of them". */
export type AppRoles = AppRole | readonly AppRole[];

/** True if the user has the given role. A missing user (not logged in) has no role. */
export function userHasRole(user: CurrentUserDto | null | undefined, role: AppRole): boolean {
  if (!user) return false;

  switch (role) {
    case 'admin':
      return user.isAdmin;
    case 'employee':
      return user.isEmployee;
    case 'courier':
      return user.isCourier;
    case 'passenger':
      return !user.isAdmin && !user.isEmployee && !user.isCourier;
  }
}

/** True if the user has at least one of the roles. An empty list allows nobody. */
export function userHasAnyRole(user: CurrentUserDto | null | undefined, roles: AppRoles): boolean {
  const list: readonly AppRole[] = typeof roles === 'string' ? [roles] : roles;
  return list.some(role => userHasRole(user, role));
}
