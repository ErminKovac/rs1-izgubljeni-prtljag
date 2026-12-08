import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { MatDialog } from '@angular/material/dialog';
import { TranslateService } from '@ngx-translate/core';
import { debounceTime, distinctUntilChanged, filter } from 'rxjs';
import { UsersApiService } from '../../../api-services/users/users-api.service';
import {
  ListUsersRequest,
  USER_ROLE_OPTIONS,
  UserRole,
  UserRolesDto
} from '../../../api-services/users/users-api.model';
import { AirportsApiService } from '../../../api-services/airports/airports-api.service';
import {
  ListAirportsQueryDto,
  ListAirportsRequest
} from '../../../api-services/airports/airports-api.model';
import { BaseListPagedComponent } from '../../../core/components/base-classes/base-list-paged-component';
import { getErrorMessage } from '../../../core/interceptors/error-logging-interceptor.service';
import { allItemsPaging } from '../../../core/models/paging/paging-utils';
import { CurrentUserService } from '../../../core/services/auth/current-user.service';
import { ToasterService } from '../../../core/services/toaster.service';
import { UserRolesComponent, UserRolesDialogData } from './user-roles/user-roles.component';

/**
 * Korisnici i uloge (/admin/users, issue #5): lista s pretragom, filterom uloge i aerodroma i paging-om;
 * administrator dodjeljuje uloge u dijalogu UserRolesComponent. Vlastite uloge se ne mogu mijenjati.
 */
@Component({
  selector: 'app-users',
  standalone: false,
  templateUrl: './users.component.html',
  styleUrl: './users.component.scss'
})
export class UsersComponent extends BaseListPagedComponent<UserRolesDto, ListUsersRequest> implements OnInit {
  private api = inject(UsersApiService);
  private airportsApi = inject(AirportsApiService);
  private currentUser = inject(CurrentUserService);
  private dialog = inject(MatDialog);
  private toaster = inject(ToasterService);
  private translate = inject(TranslateService);
  private destroyRef = inject(DestroyRef);

  readonly displayedColumns = ['name', 'email', 'roles', 'airport', 'actions'];
  readonly roleOptions = USER_ROLE_OPTIONS;

  readonly searchControl = new FormControl('', { nonNullable: true });
  readonly roleFilter = new FormControl<UserRole | null>(null);
  readonly airportFilter = new FormControl<number | null>(null);

  airports: ListAirportsQueryDto[] = [];

  get myUserId(): number | undefined {
    return this.currentUser.snapshot?.userId;
  }

  constructor() {
    super();
    this.request = new ListUsersRequest();
  }

  ngOnInit(): void {
    this.initList();
    this.loadAirports();

    this.searchControl.valueChanges
      .pipe(debounceTime(300), distinctUntilChanged(), takeUntilDestroyed(this.destroyRef))
      .subscribe((term) => {
        this.request.search = term;
        this.reloadFromFirstPage();
      });

    this.roleFilter.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((role) => {
      this.request.role = role;
      this.reloadFromFirstPage();
    });

    this.airportFilter.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((airportId) => {
      this.request.airportId = airportId;
      this.reloadFromFirstPage();
    });
  }

  protected loadPagedData(): void {
    this.startLoading();

    this.api
      .list(this.request)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (response) => {
          this.handlePageResult(response);
          this.stopLoading();
        },
        error: (err) => this.stopLoading(getErrorMessage(err))
      });
  }

  private reloadFromFirstPage(): void {
    this.request.paging.page = 1;
    this.loadPagedData();
  }

  /** korisnik bez uloge je putnik */
  isPassenger(user: UserRolesDto): boolean {
    return !user.isAdmin && !user.isEmployee && !user.isCourier;
  }

  onEditRoles(user: UserRolesDto): void {
    this.dialog
      .open<UserRolesComponent, UserRolesDialogData, boolean>(UserRolesComponent, {
        width: '520px',
        maxWidth: '90vw',
        autoFocus: false,
        data: { user, airports: this.airports }
      })
      .afterClosed()
      .pipe(filter((saved) => saved === true))
      .subscribe(() => {
        this.toaster.success(this.translate.instant('USERS.ROLES_SAVED'));
        this.loadPagedData();
      });
  }

  private loadAirports(): void {
    const request = new ListAirportsRequest();
    request.paging = allItemsPaging;
    this.airportsApi
      .list(request)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (page) => (this.airports = page.items),
        error: (err) => this.toaster.error(getErrorMessage(err))
      });
  }
}
