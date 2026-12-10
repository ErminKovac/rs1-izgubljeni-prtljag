import { inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { CreateLostBaggageReportCommand, CreateLostBaggageReportResult } from './lost-baggage-api.model';

/**
 * Lost baggage reports (#6). Any logged-in user reports their own baggage
 * (the passenger is taken from the token). List and details come with #7.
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
}
