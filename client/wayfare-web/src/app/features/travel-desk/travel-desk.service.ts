import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../environments/environment';
import { PagedResult } from '../../core/models';
import { TravelRequest } from '../travel-requests/travel-request.models';
import { TravelDeskQuery } from './travel-desk.models';

@Injectable({ providedIn: 'root' })
export class TravelDeskService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiUrl}/travel-desk`;

  queue(query: TravelDeskQuery): Observable<PagedResult<TravelRequest>> {
    const params = new HttpParams()
      .set('status', query.status)
      .set('page', query.page)
      .set('pageSize', query.pageSize);
    return this.http.get<PagedResult<TravelRequest>>(`${this.base}/queue`, { params });
  }

  saveBooking(requestId: number, segmentId: number, bookingReference: string): Observable<TravelRequest> {
    return this.http.put<TravelRequest>(`${this.base}/requests/${requestId}/segments/${segmentId}/booking`, {
      bookingReference,
    });
  }

  markRecorded(requestId: number): Observable<TravelRequest> {
    return this.http.post<TravelRequest>(`${this.base}/requests/${requestId}/mark-recorded`, {});
  }

  complete(requestId: number): Observable<TravelRequest> {
    return this.http.post<TravelRequest>(`${this.base}/requests/${requestId}/complete`, {});
  }
}
