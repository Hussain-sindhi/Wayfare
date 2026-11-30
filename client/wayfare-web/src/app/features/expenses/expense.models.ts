import { ApprovalStep, ApproverRole, TravelRequest } from '../travel-requests/travel-request.models';

export type ClaimStatus = 'Draft' | 'Submitted' | 'InApproval' | 'FinanceReview' | 'Approved' | 'Rejected' | 'Paid';
export type ExpenseCategory = 'Airfare' | 'Lodging' | 'Meals' | 'LocalTransport' | 'Visa' | 'Miscellaneous';

/** Statuses offered as filters. (Submitted is transitional and not stored.) */
export const CLAIM_STATUSES: ClaimStatus[] = [
  'Draft',
  'InApproval',
  'FinanceReview',
  'Approved',
  'Rejected',
  'Paid',
];

export const EXPENSE_CATEGORIES: { value: ExpenseCategory; label: string; icon: string }[] = [
  { value: 'Airfare', label: 'Airfare', icon: 'flight' },
  { value: 'Lodging', label: 'Lodging', icon: 'hotel' },
  { value: 'Meals', label: 'Meals', icon: 'restaurant' },
  { value: 'LocalTransport', label: 'Local transport', icon: 'local_taxi' },
  { value: 'Visa', label: 'Visa', icon: 'badge' },
  { value: 'Miscellaneous', label: 'Miscellaneous', icon: 'receipt' },
];

export const CATEGORY_META: Record<ExpenseCategory, { label: string; icon: string }> = Object.fromEntries(
  EXPENSE_CATEGORIES.map((c) => [c.value, { label: c.label, icon: c.icon }]),
) as Record<ExpenseCategory, { label: string; icon: string }>;

export interface ExpenseItem {
  id: number;
  category: ExpenseCategory;
  expenseDate: string;
  amount: number;
  currency: string;
  exchangeRate: number;
  amountInBase: number;
  vendor: string | null;
  description: string | null;
  isPolicyViolation: boolean;
  hasReceipt: boolean;
}

export interface ExpenseClaim {
  id: number;
  claimNumber: string;
  travelRequestId: number;
  travelRequestNumber: string | null;
  employeeId: number;
  employeeName: string | null;
  status: ClaimStatus;
  totalAmount: number;
  advanceAdjusted: number;
  netPayable: number;
  paymentReference: string | null;
  paidAt: string | null;
  hasPolicyViolation: boolean;
  rowVersion: string;
  createdAt: string;
  items: ExpenseItem[];
  approvals: ApprovalStep[];
}

export interface ExpenseItemCreate {
  category: ExpenseCategory;
  expenseDate: string; // yyyy-MM-dd
  amount: number;
  currency: string;
  vendor: string | null;
  description: string | null;
}

export interface ClaimQuery {
  status: ClaimStatus | null;
  page: number; // 1-based
  pageSize: number;
}

export type FinanceQueueStatus = 'FinanceReview' | 'Approved';

export interface FinanceQueueQuery {
  status: FinanceQueueStatus;
  page: number; // 1-based
  pageSize: number;
}

export interface ExchangeRate {
  currency: string;
  rateToBase: number;
  updatedAt: string;
}

export interface ApprovalDecide {
  decision: 'Approved' | 'Rejected';
  comments: string | null;
}

export interface PendingTripApproval {
  stepId: number;
  sequence: number;
  role: ApproverRole;
  dueAt: string | null;
  actingAsDelegate: boolean;
  employeeName: string;
  request: TravelRequest;
}

export interface PendingClaimApproval {
  stepId: number;
  sequence: number;
  role: ApproverRole;
  dueAt: string | null;
  actingAsDelegate: boolean;
  employeeName: string;
  claim: ExpenseClaim;
}

export interface ApprovalDecisionResult {
  stepId: number;
  decision: 'Approved' | 'Rejected';
  travelRequestId: number;
  requestNumber: string;
  requestStatus: string;
}

export interface ClaimDecisionResult {
  stepId: number;
  decision: 'Approved' | 'Rejected';
  claimId: number;
  claimNumber: string;
  claimStatus: ClaimStatus;
}
