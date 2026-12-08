import { inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { buildHttpParams } from '../../core/models/build-http-params';
import { CreatedResponse } from '../../core/models/created-response';
import {
  GetFoundBaggageByIdQueryDto,
  ListFoundBaggageRequest,
  ListFoundBaggageResponse,
  UpsertFoundBaggageCommand
} from './found-baggage-api.model';

/**
 * Pronađeni prtljag (#8). Sve akcije: samo osoblje aerodroma (službenik ili admin, policy Staff).
 */
@Injectable({
  providedIn: 'root'
})
export class FoundBaggageApiService {
  private readonly baseUrl = `${environment.apiUrl}/FoundBaggage`;
  private http = inject(HttpClient);

  /** GET /FoundBaggage?search=&airportId=&baggageType=&color=&foundFromUtc=&foundToUtc=&paging... */
  list(request?: ListFoundBaggageRequest): Observable<ListFoundBaggageResponse> {
    const params = request ? buildHttpParams(request) : undefined;
    return this.http.get<ListFoundBaggageResponse>(this.baseUrl, { params });
  }

  /** GET /FoundBaggage/{id} */
  getById(id: number): Observable<GetFoundBaggageByIdQueryDto> {
    return this.http.get<GetFoundBaggageByIdQueryDto>(`${this.baseUrl}/${id}`);
  }

  /** POST /FoundBaggage → 201 { id } */
  create(payload: UpsertFoundBaggageCommand): Observable<CreatedResponse> {
    return this.http.post<CreatedResponse>(this.baseUrl, payload);
  }

  /** PUT /FoundBaggage/{id} → 204 */
  update(id: number, payload: UpsertFoundBaggageCommand): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/${id}`, payload);
  }

  /** DELETE /FoundBaggage/{id} → 204 */
  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }
}
