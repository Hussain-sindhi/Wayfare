import { TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';

import { NotifyService } from '../../core/notify.service';
import { ApprovalService } from './approval.service';
import { ApprovalsInboxComponent } from './approvals-inbox.component';

describe('ApprovalsInboxComponent', () => {
  it('renders tab counts, flags overdue items, and removes decided trip after approval', async () => {
    const decideTripStep = vi.fn(() => of({ stepId: 11, decision: 'Approved', travelRequestId: 7, requestNumber: 'TR-2026-000007', requestStatus: 'Approved' }));

    await TestBed.configureTestingModule({
      imports: [ApprovalsInboxComponent],
      providers: [
        provideRouter([]),
        { provide: NotifyService, useValue: { success: () => undefined, info: () => undefined, error: () => undefined } },
        {
          provide: MatDialog,
          useValue: {
            open: () => ({ afterClosed: () => of({ decision: 'Approved', comments: 'Looks good' }) }),
          },
        },
        {
          provide: ApprovalService,
          useValue: {
            pendingTrips: () =>
              of([
                {
                  stepId: 11,
                  sequence: 1,
                  role: 'Manager',
                  dueAt: '2020-01-01T00:00:00Z',
                  actingAsDelegate: true,
                  employeeName: 'Alex Employee',
                  request: {
                    id: 7,
                    requestNumber: 'TR-2026-000007',
                    employeeId: 4,
                    employeeName: 'Alex Employee',
                    purpose: 'Conference',
                    fromCity: 'Mumbai',
                    toCity: 'Bengaluru',
                    startDate: '2026-12-20',
                    endDate: '2026-12-22',
                    estimatedCost: 14500,
                    currency: 'INR',
                    advanceRequested: 5000,
                    status: 'InApproval',
                    hasPolicyViolation: true,
                    violationNotes: 'Hotel cap exceeded',
                    rowVersion: 'v1',
                    createdAt: '2026-11-30T06:00:00Z',
                    segments: [],
                    approvals: [],
                  },
                },
              ]),
            pendingClaims: () => of([]),
            decideTripStep,
            decideClaimStep: vi.fn(),
          },
        },
      ],
    }).compileComponents();

    const fixture = TestBed.createComponent(ApprovalsInboxComponent);
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('TR-2026-000007');
    expect(text).toContain('Overdue');
    expect(text).toContain('Acting as delegate');

    const counts = Array.from(fixture.nativeElement.querySelectorAll('.tab-count') as NodeListOf<HTMLElement>).map(
      (el) => el.textContent?.trim(),
    );
    expect(counts).toEqual(['1', '0']);

    const approveBtn = fixture.nativeElement.querySelector('.quick-actions button[mat-flat-button]') as HTMLButtonElement;
    approveBtn.click();
    fixture.detectChanges();

    expect(decideTripStep).toHaveBeenCalledWith(11, { decision: 'Approved', comments: 'Looks good' });
    expect(fixture.nativeElement.textContent).toContain('No trips awaiting approval');
  });
});
