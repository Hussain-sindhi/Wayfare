import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { environment } from '../../../environments/environment';
import { allowedAdminTransitions } from './support.models';
import { SupportService } from './support.service';

describe('SupportService', () => {
  let service: SupportService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(SupportService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('creates a ticket with the correct body', () => {
    service.create({ subject: 'Help', description: 'Need help', travelRequestId: 5 }).subscribe();
    const req = httpMock.expectOne(`${environment.apiUrl}/tickets`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ subject: 'Help', description: 'Need help', travelRequestId: 5 });
    req.flush({ id: 1, ticketNumber: 'TKT-001' });
  });

  it('fetches mine with status and pagination params', () => {
    service.mine({ status: 'Open', page: 2, pageSize: 10 }).subscribe();
    const req = httpMock.expectOne(
      (r) =>
        r.url === `${environment.apiUrl}/tickets/mine` &&
        r.params.get('status') === 'Open' &&
        r.params.get('page') === '2' &&
        r.params.get('pageSize') === '10',
    );
    expect(req.request.method).toBe('GET');
    req.flush({ items: [], totalCount: 0, page: 2, pageSize: 10 });
  });

  it('fetches queue with optional toggles', () => {
    service.queue({ status: null, page: 1, pageSize: 10, unassignedOnly: true }).subscribe();
    const req = httpMock.expectOne(
      (r) =>
        r.url === `${environment.apiUrl}/tickets` &&
        r.params.get('unassignedOnly') === 'true' &&
        !r.params.has('assignedToMe'),
    );
    expect(req.request.method).toBe('GET');
    req.flush({ items: [], totalCount: 0, page: 1, pageSize: 10 });
  });

  it('posts addComment, patches assign and setStatus', () => {
    service.addComment(3, 'Looks good').subscribe();
    const cReq = httpMock.expectOne(`${environment.apiUrl}/tickets/3/comments`);
    expect(cReq.request.method).toBe('POST');
    expect(cReq.request.body).toEqual({ body: 'Looks good' });
    cReq.flush({ id: 3 });

    service.assign(3, 7).subscribe();
    const aReq = httpMock.expectOne(`${environment.apiUrl}/tickets/3/assign`);
    expect(aReq.request.method).toBe('PATCH');
    expect(aReq.request.body).toEqual({ assigneeId: 7 });
    aReq.flush({ id: 3 });

    service.setStatus(3, 'Closed').subscribe();
    const sReq = httpMock.expectOne(`${environment.apiUrl}/tickets/3/status`);
    expect(sReq.request.method).toBe('PATCH');
    expect(sReq.request.body).toEqual({ status: 'Closed' });
    sReq.flush({ id: 3 });
  });
});

describe('allowedAdminTransitions', () => {
  it('Open can go to InProgress, Resolved, Closed', () => {
    expect(allowedAdminTransitions('Open')).toEqual(['InProgress', 'Resolved', 'Closed']);
  });

  it('InProgress can go to Resolved, Closed', () => {
    expect(allowedAdminTransitions('InProgress')).toEqual(['Resolved', 'Closed']);
  });

  it('Resolved can go to InProgress, Closed', () => {
    expect(allowedAdminTransitions('Resolved')).toEqual(['InProgress', 'Closed']);
  });

  it('Closed has no transitions (terminal)', () => {
    expect(allowedAdminTransitions('Closed')).toEqual([]);
  });
});
