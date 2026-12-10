import { inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { buildHttpParams } from '../../core/models/build-http-params';
import {
  CreateLostBaggageReportCommand,
  CreateLostBaggageReportResult,
  GetMyLostBaggageReportByIdQueryDto,
  ListMyLostBaggageReportsRequest,
  ListMyLostBaggageReportsResponse
} from './lost-baggage-api.model';

/**
 * Lost baggage reports (#6). Any logged-in user reports their own baggage
 * (the passenger is taken from the token) and sees only their own reports (#7).
 */
@Injectable({
  providedIn: 'root'
})
export class LostBaggageApiService {
  private readonly baseUrl = `${environment.apiUrl}/LostBaggageReports`;
  private http = inject(HttpClient);

  /** POST /LostBaggageReports → 201 { id, referenceNumber, status, reportedAtUtc } */
  create(payload: CreateLostBaggageReportCommand): Observable<CreateLostBaggageReportResult> {
    return this.http.post<CreateLostBaggageReportResult>(this.baseUrl, payload);
  }

  /** GET /LostBaggageReports/my → the logged-in passenger's reports (paged, filter by status) */
  listMine(request?: ListMyLostBaggageReportsRequest): Observable<ListMyLostBaggageReportsResponse> {
    const params = request ? buildHttpParams(request) : undefined;
    return this.http.get<ListMyLostBaggageReportsResponse>(`${this.baseUrl}/my`, { params });
  }

  /** GET /LostBaggageReports/my/{id} → details; someone else's report is 404 */
  getMineById(id: number): Observable<GetMyLostBaggageReportByIdQueryDto> {
    return this.http.get<GetMyLostBaggageReportByIdQueryDto>(`${this.baseUrl}/my/${id}`);
  }
}
