import { inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { buildHttpParams } from '../../core/models/build-http-params';
import {
  ListUsersRequest,
  ListUsersResponse,
  UpdateUserRolesCommand,
  UserRolesDto
} from './users-api.model';

/**
 * Korisnici i njihove uloge (issue #5). Samo Admin.
 */
@Injectable({
  providedIn: 'root'
})
export class UsersApiService {
  private readonly baseUrl = `${environment.apiUrl}/Users`;
  private http = inject(HttpClient);

  /** GET /Users?search=&role=&airportId=&paging... */
  list(request?: ListUsersRequest): Observable<ListUsersResponse> {
    const params = request ? buildHttpParams(request) : undefined;
    return this.http.get<ListUsersResponse>(this.baseUrl, { params });
  }

  /** GET /Users/{id} */
  getById(id: number): Observable<UserRolesDto> {
    return this.http.get<UserRolesDto>(`${this.baseUrl}/${id}`);
  }

  /** PUT /Users/{id}/roles → 204; korisnik se mora ponovo prijaviti da dobije nove uloge */
  updateRoles(id: number, payload: UpdateUserRolesCommand): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/${id}/roles`, payload);
  }
}
