import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { environment } from '../../../environments/environment';
import { TravelRequest } from '../travel-requests/travel-request.models';
import { TravelDeskComponent } from './travel-desk.component';

function makeTrip(overrides: Partial<TravelRequest> = {}): TravelRequest {
  return {
    id: 1,
    requestNumber: 'TR-001',
    employeeId: 2,
    employeeName: 'Rohan Mehta',
    purpose: 'Client workshop',
    fromCity: 'Bengaluru',
    toCity: 'Mumbai',
    startDate: '2026-12-02',
    endDate: '2026-12-05',
    estimatedCost: 15000,
    currency: 'INR',
    advanceRequested: 0,
    status: 'Approved',
    hasPolicyViolation: false,
    violationNotes: null,
    rowVersion: 'v1',
    createdAt: '2026-11-29T10:00:00',
    segments: [
      {
        id: 11,
        mode: 'Flight',
        origin: 'BLR',
        destination: 'BOM',
        departureAt: '2026-12-02T09:00:00',
        arrivalAt: '2026-12-02T11:00:00',
        travelClass: 'Economy',
        estimatedCost: 8000,
        bookingReference: null,
      },
    ],
    approvals: [],
    ...overrides,
  };
}

describe('TravelDeskComponent', () => {
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TravelDeskComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    }).compileComponents();

    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('disables "Mark itinerary recorded" until every segment has a booking reference', () => {
    const fixture = TestBed.createComponent(TravelDeskComponent);
    fixture.detectChanges();

    const approvedReq = httpMock.expectOne(
      (r) => r.url === `${environment.apiUrl}/travel-desk/queue` && r.params.get('status') === 'Approved',
    );
    approvedReq.flush({ items: [makeTrip()], totalCount: 1, page: 1, pageSize: 10 });

    httpMock
      .expectOne(
        (r) => r.url === `${environment.apiUrl}/travel-desk/queue` && r.params.get('status') === 'ItineraryRecorded',
      )
      .flush({ items: [], totalCount: 0, page: 1, pageSize: 10 });

    httpMock
      .expectOne((r) => r.url === `${environment.apiUrl}/travel-desk/queue` && r.params.get('status') === 'Completed')
      .flush({ items: [], totalCount: 0, page: 1, pageSize: 10 });

    fixture.detectChanges();

    const markButtons = Array.from(fixture.nativeElement.querySelectorAll('button') as NodeListOf<HTMLButtonElement>)
      .filter((b) => b.textContent?.includes('Mark itinerary recorded'));
    expect(markButtons.length).toBeGreaterThan(0);
    for (const btn of markButtons) {
      expect(btn.disabled).toBe(true);
    }
  });
});
