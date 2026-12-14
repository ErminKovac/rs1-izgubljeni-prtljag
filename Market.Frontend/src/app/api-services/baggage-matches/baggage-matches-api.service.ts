import { inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { buildHttpParams } from '../../core/models/build-http-params';
import {
  DecideMatchCommand,
  DecideMatchResult,
  ListMatchSuggestionsRequest,
  ListMatchSuggestionsResponse
} from './baggage-matches-api.model';

/**
 * Matching lost reports with found baggage (#9). Only airport staff (policy Staff).
 */
@Injectable({
  providedIn: 'root'
})
export class BaggageMatchesApiService {
  private readonly baseUrl = `${environment.apiUrl}/BaggageMatches`;
  private http = inject(HttpClient);

  /** GET /BaggageMatches/suggestions → pairs with a score, best first */
  suggestions(request?: ListMatchSuggestionsRequest): Observable<ListMatchSuggestionsResponse> {
    const params = request ? buildHttpParams(request) : undefined;
    return this.http.get<ListMatchSuggestionsResponse>(`${this.baseUrl}/suggestions`, { params });
  }

  /** POST /BaggageMatches → confirm (report becomes "Matched") or reject a pair (#10) */
  decide(command: DecideMatchCommand): Observable<DecideMatchResult> {
    return this.http.post<DecideMatchResult>(this.baseUrl, command);
  }
}
