import { inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { buildHttpParams } from '../../core/models/build-http-params';
import { ListAirlinesRequest, ListAirlinesResponse } from './airlines-api.model';

/**
 * Aviokompanije. Za sada samo lista (dropdown i filter na stranici letova, issue #4);
 * dodavanje, izmjena i brisanje dolaze sa issue #3.
 */
@Injectable({
  providedIn: 'root'
})
export class AirlinesApiService {
  private readonly baseUrl = `${environment.apiUrl}/Airlines`;
  private http = inject(HttpClient);

  /** GET /Airlines?search=&paging... */
  list(request?: ListAirlinesRequest): Observable<ListAirlinesResponse> {
    const params = request ? buildHttpParams(request) : undefined;
    return this.http.get<ListAirlinesResponse>(this.baseUrl, { params });
  }
}
