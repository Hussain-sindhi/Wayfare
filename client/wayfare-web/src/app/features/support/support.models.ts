export type TicketStatus = 'Open' | 'InProgress' | 'Resolved' | 'Closed';

export const TICKET_STATUSES: TicketStatus[] = ['Open', 'InProgress', 'Resolved', 'Closed'];

export interface TicketSummary {
  id: number;
  ticketNumber: string;
  subject: string;
  status: TicketStatus;
  raisedById: number;
  raisedByName: string;
  assignedToId: number | null;
  assignedToName: string | null;
  travelRequestId: number | null;
  createdAt: string;
  updatedAt: string;
}

export interface TicketComment {
  id: number;
  authorId: number;
  authorName: string;
  body: string;
  createdAt: string;
}

export interface TicketDto extends TicketSummary {
  description: string;
  travelRequestNumber: string | null;
  comments: TicketComment[];
}

export interface TicketAssignee {
  id: number;
  fullName: string;
  email: string;
}

export interface TicketCreate {
  subject: string;
  description: string;
  travelRequestId: number | null;
}

export interface TicketQuery {
  status: TicketStatus | null;
  page: number;
  pageSize: number;
}

export interface DeskTicketQuery extends TicketQuery {
  unassignedOnly?: boolean;
  assignedToMe?: boolean;
}

const ADMIN_TRANSITIONS: Record<TicketStatus, TicketStatus[]> = {
  Open: ['InProgress', 'Resolved', 'Closed'],
  InProgress: ['Resolved', 'Closed'],
  Resolved: ['InProgress', 'Closed'],
  Closed: [],
};

/** Returns the statuses an Admin can transition to from the given current status. */
export function allowedAdminTransitions(current: TicketStatus): TicketStatus[] {
  return ADMIN_TRANSITIONS[current] ?? [];
}
