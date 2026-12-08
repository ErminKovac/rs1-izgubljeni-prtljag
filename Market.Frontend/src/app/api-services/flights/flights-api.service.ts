import { inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { buildHttpParams } from '../../core/models/build-http-params';
import { CreatedResponse } from '../../core/models/created-response';
import {
  CheckFlightNumberQueryDto,
  CheckFlightNumberRequest,
  GetFlightByIdQueryDto,
  ListFlightsRequest,
  ListFlightsResponse,
  UpsertFlightCommand
} from './flights-api.model';

/**
 * Letovi. Čitanje: svaki prijavljeni korisnik; izmjene: samo Admin.
 */
@Injectable({
  providedIn: 'root'
})
export class FlightsApiService {
  private readonly baseUrl = `${environment.apiUrl}/Flights`;
  private http = inject(HttpClient);

  /** GET /Flights?search=&airlineId=&airportId=&departureFromUtc=&departureToUtc=&paging... */
  list(request?: ListFlightsRequest): Observable<ListFlightsResponse> {
    const params = request ? buildHttpParams(request) : undefined;
    return this.http.get<ListFlightsResponse>(this.baseUrl, { params });
  }

  /** GET /Flights/{id} */
  getById(id: number): Observable<GetFlightByIdQueryDto> {
    return this.http.get<GetFlightByIdQueryDto>(`${this.baseUrl}/${id}`);
  }

  /** GET /Flights/check-number (Admin) – da li broj leta tog dana već postoji (async validator, issue #27) */
  checkNumber(request: CheckFlightNumberRequest): Observable<CheckFlightNumberQueryDto> {
    return this.http.get<CheckFlightNumberQueryDto>(`${this.baseUrl}/check-number`, {
      params: buildHttpParams(request)
    });
  }

  /** POST /Flights (Admin) → 201 { id } */
  create(payload: UpsertFlightCommand): Observable<CreatedResponse> {
    return this.http.post<CreatedResponse>(this.baseUrl, payload);
  }

  /** PUT /Flights/{id} (Admin) → 204 */
  update(id: number, payload: UpsertFlightCommand): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/${id}`, payload);
  }

  /** DELETE /Flights/{id} (Admin) → 204 */
  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }
}
