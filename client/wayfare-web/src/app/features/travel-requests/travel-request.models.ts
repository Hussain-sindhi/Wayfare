export type RequestStatus =
  | 'Draft' | 'Submitted' | 'InApproval' | 'Approved' | 'Rejected'
  | 'Cancelled' | 'ItineraryRecorded' | 'Completed';

export type TravelMode = 'Flight' | 'Hotel' | 'Cab' | 'Train' | 'Bus' | 'Other';
export type FlightClass = 'Economy' | 'PremiumEconomy' | 'Business' | 'First';
export type ApprovalDecision = 'Pending' | 'Approved' | 'Rejected' | 'Skipped';
export type ApproverRole = 'Manager' | 'DepartmentHead' | 'Finance' | 'Executive';

/** Statuses offered as filters. (Submitted is never stored, so it is left out.) */
export const REQUEST_STATUSES: RequestStatus[] = [
  'Draft', 'InApproval', 'Approved', 'Rejected', 'Cancelled', 'ItineraryRecorded', 'Completed',
];

export const TRAVEL_MODES: { value: TravelMode; label: string; icon: string }[] = [
  { value: 'Flight', label: 'Flight', icon: 'flight' },
  { value: 'Hotel', label: 'Hotel', icon: 'hotel' },
  { value: 'Cab', label: 'Cab', icon: 'local_taxi' },
  { value: 'Train', label: 'Train', icon: 'train' },
  { value: 'Bus', label: 'Bus', icon: 'directions_bus' },
  { value: 'Other', label: 'Other', icon: 'more_horiz' },
];

export const MODE_ICONS: Record<TravelMode, string> = Object.fromEntries(
  TRAVEL_MODES.map((m) => [m.value, m.icon]),
) as Record<TravelMode, string>;

export const FLIGHT_CLASSES: { value: FlightClass; label: string }[] = [
  { value: 'Economy', label: 'Economy' },
  { value: 'PremiumEconomy', label: 'Premium economy' },
  { value: 'Business', label: 'Business' },
  { value: 'First', label: 'First' },
];

export interface ItinerarySegment {
  id: number;
  mode: TravelMode;
  origin: string;
  destination: string;
  departureAt: string;
  arrivalAt: string;
  travelClass: FlightClass | null;
  estimatedCost: number;
  bookingReference: string | null;
}

export interface ApprovalStep {
  id: number;
  sequence: number;
  role: ApproverRole;
  approverId: number;
  approverName: string | null;
  delegatedToId: number | null;
  decision: ApprovalDecision;
  comments: string | null;
  decidedAt: string | null;
  dueAt: string | null;
}

export interface TravelRequest {
  id: number;
  requestNumber: string;
  employeeId: number;
  employeeName: string | null;
  purpose: string;
  fromCity: string;
  toCity: string;
  startDate: string;
  endDate: string;
  estimatedCost: number;
  currency: string;
  advanceRequested: number;
  status: RequestStatus;
  hasPolicyViolation: boolean;
  violationNotes: string | null;
  rowVersion: string;
  createdAt: string;
  segments: ItinerarySegment[];
  approvals: ApprovalStep[];
}

export interface TravelRequestSave {
  purpose: string;
  fromCity: string;
  toCity: string;
  startDate: string;   // yyyy-MM-dd
  endDate: string;
  currency: string;
  advanceRequested: number;
}

export interface TravelRequestUpdate extends TravelRequestSave {
  rowVersion: string;
}

export interface SegmentSave {
  mode: TravelMode;
  origin: string;
  destination: string;
  departureAt: string;
  arrivalAt: string;
  travelClass: FlightClass | null;
  estimatedCost: number;
}

export interface TripQuery {
  status: RequestStatus | null;
  page: number;       // 1-based, as the API expects
  pageSize: number;
}