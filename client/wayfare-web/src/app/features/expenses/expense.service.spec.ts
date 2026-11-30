import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { environment } from '../../../environments/environment';
import { ExpenseService } from './expense.service';

describe('ExpenseService', () => {
  let service: ExpenseService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(ExpenseService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('builds FormData with item fields and receipt file on addItem', () => {
    const receipt = new File([new Uint8Array([1, 2, 3])], 'dinner.png', { type: 'image/png' });

    service
      .addItem(
        12,
        {
          category: 'Meals',
          expenseDate: '2026-11-30',
          amount: 800,
          currency: 'INR',
          vendor: 'Cafe',
          description: 'Team dinner',
        },
        receipt,
      )
      .subscribe();

    const req = httpMock.expectOne(`${environment.apiUrl}/claims/12/items`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body instanceof FormData).toBe(true);

    const form = req.request.body as FormData;
    expect(form.get('category')).toBe('Meals');
    expect(form.get('expenseDate')).toBe('2026-11-30');
    expect(form.get('amount')).toBe('800');
    expect(form.get('currency')).toBe('INR');
    expect(form.get('vendor')).toBe('Cafe');
    expect(form.get('description')).toBe('Team dinner');
    const uploaded = form.get('receipt') as File;
    expect(uploaded).toBeTruthy();
    expect(uploaded.name).toBe('dinner.png');

    req.flush({});
  });

  it('fetches receipt as Blob and opens an object URL in a new tab', () => {
    const createSpy = vi.spyOn(URL, 'createObjectURL').mockReturnValue('blob:mock-receipt');
    const openSpy = vi.spyOn(window, 'open').mockReturnValue({} as Window);

    let openedResult: boolean | undefined;
    service.openReceipt(12, 5).subscribe((opened) => (openedResult = opened));

    const req = httpMock.expectOne(`${environment.apiUrl}/claims/12/items/5/receipt`);
    expect(req.request.method).toBe('GET');
    expect(req.request.responseType).toBe('blob');
    req.flush(new Blob(['pdf'], { type: 'application/pdf' }));

    expect(createSpy).toHaveBeenCalledTimes(1);
    expect(openSpy).toHaveBeenCalledWith('blob:mock-receipt', '_blank', 'noopener');
    expect(openedResult).toBe(true);

    createSpy.mockRestore();
    openSpy.mockRestore();
  });

  it('requests finance queue with status, page, and pageSize params', () => {
    service.financeQueue({ status: 'FinanceReview', page: 2, pageSize: 10 }).subscribe();

    const req = httpMock.expectOne(
      (r) =>
        r.url === `${environment.apiUrl}/claims/finance-queue` &&
        r.params.get('status') === 'FinanceReview' &&
        r.params.get('page') === '2' &&
        r.params.get('pageSize') === '10',
    );
    expect(req.request.method).toBe('GET');
    req.flush({ items: [], totalCount: 0, page: 2, pageSize: 10 });
  });

  it('posts financeDecision, pay, and puts updateExchangeRate', () => {
    service.financeDecision(5, { decision: 'Rejected', comments: 'Missing bill' }).subscribe();
    const decReq = httpMock.expectOne(`${environment.apiUrl}/claims/5/finance-decision`);
    expect(decReq.request.method).toBe('POST');
    expect(decReq.request.body).toEqual({ decision: 'Rejected', comments: 'Missing bill' });
    decReq.flush({});

    service.pay(5, 'NEFT-12345').subscribe();
    const payReq = httpMock.expectOne(`${environment.apiUrl}/claims/5/pay`);
    expect(payReq.request.method).toBe('POST');
    expect(payReq.request.body).toEqual({ paymentReference: 'NEFT-12345' });
    payReq.flush({});

    service.updateExchangeRate('USD', 84.5).subscribe();
    const rateReq = httpMock.expectOne(`${environment.apiUrl}/exchange-rates/USD`);
    expect(rateReq.request.method).toBe('PUT');
    expect(rateReq.request.body).toEqual({ rateToBase: 84.5 });
    rateReq.flush({ currency: 'USD', rateToBase: 84.5, updatedAt: '2026-11-30T10:00:00' });
  });
});
