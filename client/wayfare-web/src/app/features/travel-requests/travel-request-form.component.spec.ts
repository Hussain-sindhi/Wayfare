import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { of } from 'rxjs';

import { AuthService } from '../../core/auth.service';
import { NotifyService } from '../../core/notify.service';
import { ConfirmService } from '../../shared/confirm.service';
import { TravelRequest, TravelMode } from './travel-request.models';
import { TravelRequestFormComponent } from './travel-request-form.component';
import { TravelRequestService } from './travel-request.service';

function makeDraft(segments: TravelRequest['segments'] = []): TravelRequest {
  return {
    id: 3,
    requestNumber: 'TR-2026-000003',
    employeeId: 4,
    employeeName: 'Alex Employee',
    purpose: 'Client visit',
    fromCity: 'Vadodara',
    toCity: 'Bangalore',
    startDate: '2026-11-30',
    endDate: '2026-12-03',
    estimatedCost: 7000,
    currency: 'INR',
    advanceRequested: 0,
    status: 'Draft',
    hasPolicyViolation: false,
    violationNotes: null,
    rowVersion: 'v1',
    createdAt: '2026-11-30T06:00:00Z',
    segments,
    approvals: [],
  };
}

describe('TravelRequestFormComponent segment behavior', () => {
  function createComponent(initialDraft: TravelRequest) {
    let current = initialDraft;
    const travelServiceMock = {
      get: () => of(current),
      addSegment: (_id: number, dto: Omit<TravelRequest['segments'][number], 'id' | 'bookingReference'>) => {
        current = {
          ...current,
          segments: [
            ...current.segments,
            {
              id: current.segments.length + 1,
              ...dto,
              bookingReference: null,
            },
          ],
        };
        return of(current);
      },
      removeSegment: (_id: number, segmentId: number) => {
        current = { ...current, segments: current.segments.filter((s) => s.id !== segmentId) };
        return of(current);
      },
    };

    TestBed.configureTestingModule({
      imports: [TravelRequestFormComponent],
      providers: [
        provideRouter([]),
        { provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap({ id: '3' }) } } },
        { provide: TravelRequestService, useValue: travelServiceMock },
        { provide: AuthService, useValue: { user: signal({ id: 4, name: 'Alex', email: 'e@w.local', roles: ['Employee'] }) } },
        { provide: NotifyService, useValue: { success: () => undefined, info: () => undefined, error: () => undefined } },
        { provide: ConfirmService, useValue: { confirm: () => of(true) } },
      ],
    });

    const fixture = TestBed.createComponent(TravelRequestFormComponent);
    fixture.detectChanges();
    const comp = fixture.componentInstance as unknown as {
      step: { set: (n: number) => void };
      segmentForm: {
        controls: {
          mode: { setValue: (v: TravelMode) => void };
          origin: { value: string };
          departureAt: { value: string; setValue: (v: string) => void; errors: Record<string, unknown> | null };
          arrivalAt: { value: string; setValue: (v: string) => void; errors: Record<string, unknown> | null };
          estimatedCost: { setValue: (v: number) => void };
        };
      };
      addSegment: () => void;
    };
    comp.step.set(1);
    fixture.detectChanges();
    return { fixture, comp };
  }

  it('rejects 6-digit years in departure and arrival fields and sets 4-digit max attribute', () => {
    const { fixture, comp } = createComponent(makeDraft());

    const inputs = fixture.nativeElement.querySelectorAll('input[type="datetime-local"]') as NodeListOf<HTMLInputElement>;
    expect(inputs.length).toBe(2);
    expect(inputs[0].getAttribute('max')).toBe('2026-12-03T23:59');
    expect(inputs[1].getAttribute('max')).toBe('2099-12-31T23:59');

    comp.segmentForm.controls.arrivalAt.setValue('202022-11-30T10:00');
    expect(comp.segmentForm.controls.arrivalAt.errors).toEqual({ invalidDate: true });

    comp.segmentForm.controls.arrivalAt.setValue('2026-11-30T10:00');
    expect(comp.segmentForm.controls.arrivalAt.errors).toBeNull();
  });

  it('defaults Hotel check-in to trip start date and destination city even after adding Flight, Cab, Hotel, Bus, and Other', () => {
    const existingModes: TravelMode[] = ['Flight', 'Cab', 'Hotel', 'Bus', 'Other'];
    const draft = makeDraft(
      existingModes.map((mode, i) => ({
        id: i + 1,
        mode,
        origin: 'Vadodara',
        destination: 'Bangalore',
        departureAt: '2026-11-30T08:00:00',
        arrivalAt: mode === 'Hotel' ? '2026-12-01T11:00:00' : '2026-11-30T10:00:00',
        travelClass: mode === 'Flight' ? 'Economy' : null,
        estimatedCost: 1500,
        bookingReference: null,
      })),
    );

    const { comp } = createComponent(draft);

    comp.segmentForm.controls.mode.setValue('Hotel');
    expect(comp.segmentForm.controls.origin.value).toBe('Bangalore');
    expect(comp.segmentForm.controls.departureAt.value).toBe('2026-11-30T14:00');
  });
});
