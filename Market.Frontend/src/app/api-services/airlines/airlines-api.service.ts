import { inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { buildHttpParams } from '../../core/models/build-http-params';
import { CreatedResponse } from '../../core/models/created-response';
import {
  GetAirlineByIdQueryDto,
  ListAirlinesRequest,
  ListAirlinesResponse,
  UpsertAirlineCommand
} from './airlines-api.model';

/**
 * Aviokompanije (issue #3). Čitanje: svaki prijavljeni korisnik; izmjene: samo Admin.
 */
@Injectable({
  providedIn: 'root'
})
export class AirlinesApiService {
  private readonly baseUrl = `${environment.apiUrl}/Airlines`;
  private http = inject(HttpClient);

  /** GET /Airlines?search=&hasFlights=&paging... */
  list(request?: ListAirlinesRequest): Observable<ListAirlinesResponse> {
    const params = request ? buildHttpParams(request) : undefined;
    return this.http.get<ListAirlinesResponse>(this.baseUrl, { params });
  }

  /** GET /Airlines/{id} */
  getById(id: number): Observable<GetAirlineByIdQueryDto> {
    return this.http.get<GetAirlineByIdQueryDto>(`${this.baseUrl}/${id}`);
  }

  /** POST /Airlines (Admin) → 201 { id } */
  create(payload: UpsertAirlineCommand): Observable<CreatedResponse> {
    return this.http.post<CreatedResponse>(this.baseUrl, payload);
  }

  /** PUT /Airlines/{id} (Admin) → 204 */
  update(id: number, payload: UpsertAirlineCommand): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/${id}`, payload);
  }

  /** DELETE /Airlines/{id} (Admin) → 204; 409 ako aviokompanija ima letove */
  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }
}
