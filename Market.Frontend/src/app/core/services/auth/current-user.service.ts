// src/app/core/services/auth/current-user.service.ts
import { Injectable, inject, computed } from '@angular/core';
import { AuthFacadeService } from './auth-facade.service';
import { AppRole, AppRoles, userHasAnyRole } from './app-role';

@Injectable({ providedIn: 'root' })
export class CurrentUserService {
  private auth = inject(AuthFacadeService);

  /** Signal koji UI može čitati (readonly) */
  currentUser = computed(() => this.auth.currentUser());

  isAuthenticated = computed(() => this.auth.isAuthenticated());
  isAdmin = computed(() => this.auth.isAdmin());
  isManager = computed(() => this.auth.isManager());
  isEmployee = computed(() => this.auth.isEmployee());
  isCourier = computed(() => this.auth.isCourier());

  get snapshot() {
    return this.auth.currentUser();
  }

  /**
   * True if the current user has one of the roles (issue #26).
   * Reads the currentUser signal, so it is reactive inside computed()/effect() (see HasRoleDirective).
   */
  hasAnyRole(roles: AppRoles): boolean {
    return userHasAnyRole(this.auth.currentUser(), roles);
  }

  hasRole(role: AppRole): boolean {
    return this.hasAnyRole(role);
  }

  /**
   * Rule: admin and employee → work panel (/admin), everyone else → /client.
   * A courier goes to /client for now; courier screens come with delivery (#13).
   */
  getDefaultRoute(): string {
    const user = this.snapshot;
    if (!user) return '/auth/login';

    if (userHasAnyRole(user, STAFF_PANEL_ROLES)) return '/admin';
    return '/client';
  }

  /** First page inside /admin: admin → settings, employee → found baggage. */
  getPanelHomeRoute(): string {
    return this.hasRole('admin') ? '/admin/settings' : '/admin/found-baggage';
  }
}

/** Roles allowed into the work panel (/admin). */
export const STAFF_PANEL_ROLES: readonly AppRole[] = ['admin', 'employee'];
