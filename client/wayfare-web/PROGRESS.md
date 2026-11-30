# Wayfare frontend progress

API reachable at start: no (Invoke-WebRequest -SkipCertificateCheck not supported on this PowerShell version; could not get HTTP status. NOT VERIFIED.)

## Tasks
- T0  | DONE
- T1  | DONE
- T2  | DONE
- T3  | DONE
- T4  | TODO
- T5  | TODO
- T6  | TODO
- T7  | TODO
- T8  | TODO
- T9  | TODO
- T10 | TODO
- T11 | TODO
- T12 | TODO

## Current task
**T3 – Support desk** → IN_PROGRESS

### Plan
- Create `features/support/` with:
  - `support.models.ts` (TicketStatus, TicketSummary, TicketDto, TicketComment, TicketAssignee, allowedAdminTransitions helper)
  - `support.service.ts` (create, mine, queue, assignees, get, addComment, assign, setStatus)
  - `new-ticket-dialog.component.ts` (subject max 200, description max 4000 with counter, optional Related trip from GET /travel-requests/mine?pageSize=50)
  - `support-list.component.ts/.html/.scss` (My tickets tab; Admin also gets Desk queue tab as default with Unassigned only & Assigned to me toggles)
  - `support-detail.component.ts/.html/.scss` (/support/:id, chat-style comments, assign & status transition for Admin, Close ticket for raiser, 403 -> Ticket unavailable)
  - `support.routes.ts`
  - `support.service.spec.ts`
- Update `app.routes.ts` for `/support`

## Log
- 2026-11-30 21:31 | T2 | ng build → PASS | ng test → 30/30 PASS | travel-desk/*, app.routes.ts
- 2026-11-30 21:27 | T1 | ng build → PASS | ng test → 26/26 PASS | finance/*, expense.service.*, app.routes.ts
- 2026-11-30 21:15 | T0 | ng build → PASS | ng test → 23/23 PASS | PROGRESS.md created

## Assumptions
- A1: API reachability cannot be confirmed without a compatible PowerShell curl equivalent; noted as NOT VERIFIED
- A2: exchange-rates PUT is exposed via ExpenseService (will add method to service)
- A3: Finance finance-decision endpoint (not in ExpenseService) will be added as financeDecision() method
- A4: Finance pay endpoint will be added as pay() method
- A5: PaymentDialogComponent will be a small standalone dialog in the finance feature folder

## NOT VERIFIED
- API reachable: yes/no (PowerShell Invoke-WebRequest -SkipCertificateCheck unavailable on this version)
- Live screen behaviour against real API

## Backend requests
(see BACKEND_REQUESTS.md)
