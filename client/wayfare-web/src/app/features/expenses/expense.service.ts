import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';

import { environment } from '../../../environments/environment';
import { PagedResult } from '../../core/models';
import { ApprovalDecide, ClaimQuery, ExchangeRate, ExpenseClaim, ExpenseItemCreate, FinanceQueueQuery } from './expense.models';

@Injectable({ providedIn: 'root' })
export class ExpenseService {
  private readonly http = inject(HttpClient);
  private readonly api = environment.apiUrl;
  private readonly base = `${this.api}/claims`;

  mine(query: ClaimQuery): Observable<PagedResult<ExpenseClaim>> {
    let params = new HttpParams().set('page', query.page).set('pageSize', query.pageSize);
    if (query.status) params = params.set('status', query.status);
    return this.http.get<PagedResult<ExpenseClaim>>(`${this.base}/mine`, { params });
  }

  get(id: number): Observable<ExpenseClaim> {
    return this.http.get<ExpenseClaim>(`${this.base}/${id}`);
  }

  create(travelRequestId: number): Observable<ExpenseClaim> {
    return this.http.post<ExpenseClaim>(this.base, { travelRequestId });
  }

  addItem(claimId: number, item: ExpenseItemCreate, receipt: File | null): Observable<ExpenseClaim> {
    const form = new FormData();
    form.append('category', item.category);
    form.append('expenseDate', item.expenseDate);
    form.append('amount', String(item.amount));
    form.append('currency', item.currency);
    if (item.vendor?.trim()) form.append('vendor', item.vendor.trim());
    if (item.description?.trim()) form.append('description', item.description.trim());
    if (receipt) form.append('receipt', receipt, receipt.name);

    return this.http.post<ExpenseClaim>(`${this.base}/${claimId}/items`, form);
  }

  removeItem(claimId: number, itemId: number): Observable<ExpenseClaim> {
    return this.http.delete<ExpenseClaim>(`${this.base}/${claimId}/items/${itemId}`);
  }

  submit(claimId: number): Observable<ExpenseClaim> {
    return this.http.post<ExpenseClaim>(`${this.base}/${claimId}/submit`, {});
  }

  getReceipt(claimId: number, itemId: number): Observable<Blob> {
    return this.http.get(`${this.base}/${claimId}/items/${itemId}/receipt`, { responseType: 'blob' });
  }

  /**
   * Fetches the receipt with the Bearer token attached and opens it from memory.
   * Returns true if opened in a new tab, or false if the popup was blocked and downloaded instead.
   */
  openReceipt(claimId: number, itemId: number): Observable<boolean> {
    return this.getReceipt(claimId, itemId).pipe(
      map((blob) => {
        const objectUrl = URL.createObjectURL(blob);
        const win = window.open(objectUrl, '_blank', 'noopener');
        if (win) {
          setTimeout(() => URL.revokeObjectURL(objectUrl), 60_000);
          return true;
        }

        const link = document.createElement('a');
        link.href = objectUrl;
        link.download = `claim-${claimId}-item-${itemId}`;
        link.click();
        setTimeout(() => URL.revokeObjectURL(objectUrl), 10_000);
        return false;
      }),
    );
  }

  exchangeRates(): Observable<ExchangeRate[]> {
    return this.http.get<ExchangeRate[]>(`${this.api}/exchange-rates`);
  }

  updateExchangeRate(currency: string, rateToBase: number): Observable<ExchangeRate> {
    return this.http.put<ExchangeRate>(`${this.api}/exchange-rates/${currency}`, { rateToBase });
  }

  financeQueue(query: FinanceQueueQuery): Observable<PagedResult<ExpenseClaim>> {
    const params = new HttpParams()
      .set('status', query.status)
      .set('page', query.page)
      .set('pageSize', query.pageSize);
    return this.http.get<PagedResult<ExpenseClaim>>(`${this.base}/finance-queue`, { params });
  }

  financeDecision(id: number, body: ApprovalDecide): Observable<ExpenseClaim> {
    return this.http.post<ExpenseClaim>(`${this.base}/${id}/finance-decision`, body);
  }

  pay(id: number, paymentReference: string): Observable<ExpenseClaim> {
    return this.http.post<ExpenseClaim>(`${this.base}/${id}/pay`, { paymentReference });
  }
}
