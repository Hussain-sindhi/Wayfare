import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { of } from 'rxjs';

import { AuthService } from '../../core/auth.service';
import { NotifyService } from '../../core/notify.service';
import { ConfirmService } from '../../shared/confirm.service';
import { TravelRequestService } from '../travel-requests/travel-request.service';
import { ExpenseDetailComponent } from './expense-detail.component';
import { ExpenseClaim } from './expense.models';
import { ExpenseService } from './expense.service';

function makeClaim(overrides: Partial<ExpenseClaim> = {}): ExpenseClaim {
  return {
    id: 10,
    claimNumber: 'EC-2026-000001',
    travelRequestId: 5,
    travelRequestNumber: 'TR-2026-000005',
    employeeId: 4,
    employeeName: 'Alex Employee',
    status: 'Draft',
    totalAmount: 1670,
    advanceAdjusted: 5000,
    netPayable: -3330,
    paymentReference: null,
    paidAt: null,
    hasPolicyViolation: false,
    rowVersion: 'v1',
    createdAt: '2026-11-30T08:00:00Z',
    items: [],
    approvals: [],
    ...overrides,
  };
}

describe('ExpenseDetailComponent', () => {
  function setup(claim: ExpenseClaim) {
    const addItemSpy = vi.fn(() => of(claim));
    TestBed.configureTestingModule({
      imports: [ExpenseDetailComponent],
      providers: [
        provideRouter([]),
        { provide: ActivatedRoute, useValue: { paramMap: of(convertToParamMap({ id: String(claim.id) })) } },
        {
          provide: ExpenseService,
          useValue: {
            get: () => of(claim),
            exchangeRates: () => of([{ currency: 'USD', rateToBase: 83.5, updatedAt: '2026-11-28T00:00:00Z' }]),
            addItem: addItemSpy,
            removeItem: () => of(claim),
            submit: () => of({ ...claim, status: 'InApproval' as const }),
          },
        },
        {
          provide: TravelRequestService,
          useValue: {
            get: () =>
              of({
                id: 5,
                fromCity: 'Mumbai',
                toCity: 'Bengaluru',
                startDate: '2026-12-20',
                endDate: '2026-12-22',
              }),
          },
        },
        { provide: AuthService, useValue: { user: signal({ id: 4, name: 'Alex', email: 'e@w.local', roles: ['Employee'] }) } },
        { provide: NotifyService, useValue: { success: () => undefined, info: () => undefined, error: () => undefined } },
        { provide: ConfirmService, useValue: { confirm: () => of(true) } },
      ],
    });

    const fixture = TestBed.createComponent(ExpenseDetailComponent);
    fixture.detectChanges();
    return { fixture, addItemSpy };
  }

  it('shows live INR conversion preview and enforces receipt requirement above ₹500', () => {
    const { fixture, addItemSpy } = setup(makeClaim());
    const comp = fixture.componentInstance as unknown as {
      itemForm: { patchValue: (v: Record<string, unknown>) => void };
      addItem: () => void;
    };

    comp.itemForm.patchValue({ currency: 'USD', amount: 20 });
    fixture.detectChanges();

    const preview = fixture.nativeElement.querySelector('.conversion')?.textContent ?? '';
    expect(preview).toContain('1,670');
    expect(preview).toContain('83.5');

    // Above ₹500 without receipt is blocked on client
    comp.addItem();
    fixture.detectChanges();
    expect(addItemSpy).not.toHaveBeenCalled();
    expect(fixture.nativeElement.textContent).toContain('Expenses above ₹500 require a PDF, JPG, or PNG receipt.');

    // At or below ₹500 requires no receipt
    comp.itemForm.patchValue({ currency: 'INR', amount: 400 });
    fixture.detectChanges();
    comp.addItem();
    expect(addItemSpy).toHaveBeenCalledTimes(1);
  });

  it('warns and disables Submit when an item above ₹500 has no receipt', () => {
    const claim = makeClaim({
      items: [
        {
          id: 99,
          category: 'Meals',
          expenseDate: '2026-11-29',
          amount: 800,
          currency: 'INR',
          exchangeRate: 1,
          amountInBase: 800,
          vendor: null,
          description: null,
          isPolicyViolation: false,
          hasReceipt: false,
        },
      ],
    });
    const { fixture } = setup(claim);

    expect(fixture.nativeElement.textContent).toContain('Receipt missing for 1 item(s) above ₹500');
    const submitBtn = fixture.nativeElement.querySelector('.head__actions button') as HTMLButtonElement;
    expect(submitBtn.disabled).toBe(true);
  });
});
