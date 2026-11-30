import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../environments/environment';
import { PagedResult } from '../../core/models';
import {
  DeskTicketQuery,
  TicketAssignee,
  TicketCreate,
  TicketDto,
  TicketQuery,
  TicketStatus,
  TicketSummary,
} from './support.models';

@Injectable({ providedIn: 'root' })
export class SupportService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiUrl}/tickets`;

  create(body: TicketCreate): Observable<TicketDto> {
    return this.http.post<TicketDto>(this.base, {
      subject: body.subject,
      description: body.description,
      ...(body.travelRequestId != null ? { travelRequestId: body.travelRequestId } : {}),
    });
  }

  mine(query: TicketQuery): Observable<PagedResult<TicketSummary>> {
    let params = new HttpParams().set('page', query.page).set('pageSize', query.pageSize);
    if (query.status) params = params.set('status', query.status);
    return this.http.get<PagedResult<TicketSummary>>(`${this.base}/mine`, { params });
  }

  queue(query: DeskTicketQuery): Observable<PagedResult<TicketSummary>> {
    let params = new HttpParams().set('page', query.page).set('pageSize', query.pageSize);
    if (query.status) params = params.set('status', query.status);
    if (query.unassignedOnly) params = params.set('unassignedOnly', 'true');
    if (query.assignedToMe) params = params.set('assignedToMe', 'true');
    return this.http.get<PagedResult<TicketSummary>>(this.base, { params });
  }

  assignees(): Observable<TicketAssignee[]> {
    return this.http.get<TicketAssignee[]>(`${this.base}/assignees`);
  }

  get(id: number): Observable<TicketDto> {
    return this.http.get<TicketDto>(`${this.base}/${id}`);
  }

  addComment(id: number, body: string): Observable<TicketDto> {
    return this.http.post<TicketDto>(`${this.base}/${id}/comments`, { body });
  }

  assign(id: number, assigneeId: number): Observable<TicketDto> {
    return this.http.patch<TicketDto>(`${this.base}/${id}/assign`, { assigneeId });
  }

  setStatus(id: number, status: TicketStatus): Observable<TicketDto> {
    return this.http.patch<TicketDto>(`${this.base}/${id}/status`, { status });
  }
}
