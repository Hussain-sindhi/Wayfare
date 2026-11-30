import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../environments/environment';
import {
  ApprovalDecide,
  ApprovalDecisionResult,
  ClaimDecisionResult,
  PendingClaimApproval,
  PendingTripApproval,
} from '../expenses/expense.models';

@Injectable({ providedIn: 'root' })
export class ApprovalService {
  private readonly http = inject(HttpClient);
  private readonly api = environment.apiUrl;

  pendingTrips(): Observable<PendingTripApproval[]> {
    return this.http.get<PendingTripApproval[]>(`${this.api}/pending-approvals`);
  }

  decideTripStep(stepId: number, dto: ApprovalDecide): Observable<ApprovalDecisionResult> {
    return this.http.post<ApprovalDecisionResult>(`${this.api}/approvals/${stepId}/decide`, dto);
  }

  pendingClaims(): Observable<PendingClaimApproval[]> {
    return this.http.get<PendingClaimApproval[]>(`${this.api}/claims/pending-approvals`);
  }

  decideClaimStep(stepId: number, dto: ApprovalDecide): Observable<ClaimDecisionResult> {
    return this.http.post<ClaimDecisionResult>(`${this.api}/claims/approvals/${stepId}/decide`, dto);
  }
}
