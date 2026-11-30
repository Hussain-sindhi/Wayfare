import { fromIsoDate, startOfToday } from '../../shared/format';
import { TravelRequest } from '../travel-requests/travel-request.models';

export type TravelDeskStatus = 'Approved' | 'ItineraryRecorded' | 'Completed';

export interface TravelDeskQuery {
  status: TravelDeskStatus;
  page: number; // 1-based
  pageSize: number;
}

const MS_PER_DAY = 86_400_000;

/** Whole calendar days from today until startDate (0 = today, negative = already started). */
export function daysUntilStart(startDate: string, today: Date = startOfToday()): number {
  const start = fromIsoDate(startDate);
  const t = new Date(today.getFullYear(), today.getMonth(), today.getDate());
  return Math.round((start.getTime() - t.getTime()) / MS_PER_DAY);
}

/** True when endDate <= today (local calendar day). */
export function isTripEnded(endDate: string, today: Date = startOfToday()): boolean {
  const end = fromIsoDate(endDate);
  const t = new Date(today.getFullYear(), today.getMonth(), today.getDate());
  return end.getTime() <= t.getTime();
}

/** True when every segment has a non-empty saved bookingReference. */
export function allSegmentsBooked(req: TravelRequest): boolean {
  return req.segments.length > 0 && req.segments.every((s) => (s.bookingReference ?? '').trim().length > 0);
}
