import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../environments/environment';
import { PagedResult } from '../../core/models';
import { SegmentSave, TravelRequest, TravelRequestSave, TravelRequestUpdate, TripQuery } from './travel-request.models';

@Injectable({ providedIn: 'root' })
export class TravelRequestService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiUrl}/travel-requests`;

  mine(query: TripQuery): Observable<PagedResult<TravelRequest>> {
    return this.http.get<PagedResult<TravelRequest>>(`${this.base}/mine`, { params: this.params(query) });
  }

  team(query: TripQuery): Observable<PagedResult<TravelRequest>> {
    return this.http.get<PagedResult<TravelRequest>>(`${this.base}/team`, { params: this.params(query) });
  }

  get(id: number): Observable<TravelRequest> {
    return this.http.get<TravelRequest>(`${this.base}/${id}`);
  }

  create(dto: TravelRequestSave): Observable<TravelRequest> {
    return this.http.post<TravelRequest>(this.base, dto);
  }

  update(id: number, dto: TravelRequestUpdate): Observable<TravelRequest> {
    return this.http.put<TravelRequest>(`${this.base}/${id}`, dto);
  }

  addSegment(id: number, dto: SegmentSave): Observable<TravelRequest> {
    return this.http.post<TravelRequest>(`${this.base}/${id}/segments`, dto);
  }

  removeSegment(id: number, segmentId: number): Observable<TravelRequest> {
    return this.http.delete<TravelRequest>(`${this.base}/${id}/segments/${segmentId}`);
  }

  submit(id: number): Observable<TravelRequest> {
    return this.http.post<TravelRequest>(`${this.base}/${id}/submit`, {});
  }

  cancel(id: number): Observable<TravelRequest> {
    return this.http.post<TravelRequest>(`${this.base}/${id}/cancel`, {});
  }

  private params(query: TripQuery): HttpParams {
    let params = new HttpParams().set('page', query.page).set('pageSize', query.pageSize);
    if (query.status) params = params.set('status', query.status);
    return params;
  }
}