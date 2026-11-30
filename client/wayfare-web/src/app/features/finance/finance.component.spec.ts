import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { environment } from '../../../environments/environment';
import { ExpenseClaim } from '../expenses/expense.models';
import { FinanceComponent } from './finance.component';

function makeClaim(overrides: Partial<ExpenseClaim> = {}): ExpenseClaim {
  return {
    id: 1,
    claimNumber: 'EXP-001',
    travelRequestId: 10,
    travelRequestNumber: 'TR-010',
    employeeId: 2,
    employeeName: 'Asha Rao',
    status: 'FinanceReview',
    totalAmount: 5000,
    advanceAdjusted: 2000,
    netPayable: 3000,
    paymentReference: null,
    paidAt: null,
    hasPolicyViolation: false,
    rowVersion: 'v1',
    createdAt: '2026-11-29T10:00:00',
    items: [],
    approvals: [],
    ...overrides,
  };
}

describe('FinanceComponent', () => {
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [FinanceComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    }).compileComponents();

    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('loads both queues and shows "Employee owes" when netPayable is negative', () => {
    const fixture = TestBed.createComponent(FinanceComponent);
    fixture.detectChanges();

    const revReq = httpMock.expectOne(
      (r) => r.url === `${environment.apiUrl}/claims/finance-queue` && r.params.get('status') === 'FinanceReview',
    );
    revReq.flush({
      items: [makeClaim({ id: 1, netPayable: -1500, hasPolicyViolation: true })],
      totalCount: 1,
      page: 1,
      pageSize: 10,
    });

    const payReq = httpMock.expectOne(
      (r) => r.url === `${environment.apiUrl}/claims/finance-queue` && r.params.get('status') === 'Approved',
    );
    payReq.flush({ items: [], totalCount: 0, page: 1, pageSize: 10 });

    const erReq = httpMock.expectOne(`${environment.apiUrl}/exchange-rates`);
    erReq.flush([]);

    fixture.detectChanges();
    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('EXP-001');
    expect(text).toContain('Items over policy');
    expect(text).toContain('Employee owes');
  });
});
