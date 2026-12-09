import { Directive, effect, inject, input, TemplateRef, ViewContainerRef } from '@angular/core';
import { CurrentUserService } from '../../../core/services/auth/current-user.service';
import { AppRoles } from '../../../core/services/auth/app-role';

/**
 * Structural directive (issue #26): shows its element only to a user with the given role.
 *
 * Usage:
 *   <a *appHasRole="'admin'">...</a>                       only admin
 *   <a *appHasRole="['admin', 'employee']">...</a>         admin OR employee
 *   <button *appHasRole="'admin'; else readOnly">...</button>
 *   <ng-template #readOnly>...</ng-template>               shown to everyone else
 *
 * Roles: 'admin' | 'employee' | 'courier' | 'passenger' (see core/services/auth/app-role.ts).
 *
 * It reacts to login/logout: the current user is a signal, so the effect runs again
 * when the user changes and the element appears or disappears without reloading the page.
 *
 * Note: this only hides UI. The real protection is the backend policy (403).
 */
@Directive({
  selector: '[appHasRole]',
  standalone: false,
})
export class HasRoleDirective {
  private templateRef = inject(TemplateRef<unknown>);
  private viewContainer = inject(ViewContainerRef);
  private currentUser = inject(CurrentUserService);

  /** The role(s) allowed to see the element: *appHasRole="'admin'" */
  readonly appHasRole = input.required<AppRoles>();

  /** Optional template for everyone else: *appHasRole="'admin'; else other" */
  readonly appHasRoleElse = input<TemplateRef<unknown> | null>(null);

  /** The template that is rendered now, so it is not destroyed and created again for nothing. */
  private shown: TemplateRef<unknown> | null = null;

  constructor() {
    effect(() => {
      const allowed = this.currentUser.hasAnyRole(this.appHasRole());
      this.render(allowed ? this.templateRef : this.appHasRoleElse());
    });
  }

  private render(template: TemplateRef<unknown> | null): void {
    if (template === this.shown) return;

    this.viewContainer.clear();
    if (template) {
      this.viewContainer.createEmbeddedView(template);
    }
    this.shown = template;
  }
}
