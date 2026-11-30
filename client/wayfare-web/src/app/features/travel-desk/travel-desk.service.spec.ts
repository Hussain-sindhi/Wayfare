import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { environment } from '../../../environments/environment';
import { TravelRequest } from '../travel-requests/travel-request.models';
import { allSegmentsBooked, daysUntilStart, isTripEnded } from './travel-desk.models';
import { TravelDeskService } from './travel-desk.service';

describe('TravelDeskService & helpers', () => {
  let service: TravelDeskService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(TravelDeskService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('fetches queue with status, page, and pageSize params', () => {
    service.queue({ status: 'Approved', page: 1, pageSize: 10 }).subscribe();
    const req = httpMock.expectOne(
      (r) =>
        r.url === `${environment.apiUrl}/travel-desk/queue` &&
        r.params.get('status') === 'Approved' &&
        r.params.get('page') === '1' &&
        r.params.get('pageSize') === '10',
    );
    expect(req.request.method).toBe('GET');
    req.flush({ items: [], totalCount: 0, page: 1, pageSize: 10 });
  });

  it('calls saveBooking, markRecorded, and complete endpoints', () => {
    service.saveBooking(4, 9, 'PNR-999').subscribe();
    const putReq = httpMock.expectOne(`${environment.apiUrl}/travel-desk/requests/4/segments/9/booking`);
    expect(putReq.request.method).toBe('PUT');
    expect(putReq.request.body).toEqual({ bookingReference: 'PNR-999' });
    putReq.flush({});

    service.markRecorded(4).subscribe();
    const recReq = httpMock.expectOne(`${environment.apiUrl}/travel-desk/requests/4/mark-recorded`);
    expect(recReq.request.method).toBe('POST');
    recReq.flush({});

    service.complete(4).subscribe();
    const compReq = httpMock.expectOne(`${environment.apiUrl}/travel-desk/requests/4/complete`);
    expect(compReq.request.method).toBe('POST');
    compReq.flush({});
  });

  it('computes daysUntilStart, isTripEnded, and allSegmentsBooked accurately', () => {
    const today = new Date(2026, 10, 30); // 2026-11-30
    expect(daysUntilStart('2026-11-30', today)).toBe(0);
    expect(daysUntilStart('2026-12-03', today)).toBe(3);
    expect(daysUntilStart('2026-11-28', today)).toBe(-2);

    expect(isTripEnded('2026-11-30', today)).toBe(true);
    expect(isTripEnded('2026-11-29', today)).toBe(true);
    expect(isTripEnded('2026-12-01', today)).toBe(false);

    const partial = {
      segments: [
        { id: 1, bookingReference: 'PNR1' },
        { id: 2, bookingReference: null },
      ],
    } as TravelRequest;
    expect(allSegmentsBooked(partial)).toBe(false);

    const full = {
      segments: [
        { id: 1, bookingReference: 'PNR1' },
        { id: 2, bookingReference: 'N/A' },
      ],
    } as TravelRequest;
    expect(allSegmentsBooked(full)).toBe(true);
    expect(allSegmentsBooked({ segments: [] } as unknown as TravelRequest)).toBe(false);
  });
});
