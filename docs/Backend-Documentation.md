# Wayfare — Backend Technical Documentation

> Corporate **Travel & Expense Management** system.
> This document describes the backend (`ASP.NET Core Web API`) — its architecture, folder
> structure, domain model, workflows, API surface, and design decisions — to support the project evaluation.

---

## 1. Executive Summary

**Wayfare** is an enterprise-grade corporate travel and expense platform. An employee raises a
**travel request** with an itinerary; it moves through a **multi-tier approval chain** (manager →
department head → admin/executive) driven by the employee's **grade-based travel policy**. After a
trip is approved and booked by the travel desk, the employee files an **expense claim**, which is
approved and then reimbursed by **Finance**. A **support ticket** desk and **reporting/audit** modules
round out the system.

The backend is a **layered (Clean-Architecture style) ASP.NET Core Web API** with a strict
dependency direction, a rich domain model, policy-driven business rules, optimistic concurrency,
full audit logging, JWT authentication with refresh-token rotation, and a background escalation job.

**At a glance**

| Aspect | Choice |
|---|---|
| Language / Runtime | C# / **.NET 10** |
| Web framework | ASP.NET Core Web API (Controllers) |
| ORM | **EF Core 10** (SQL Server provider) |
| Database | SQL Server (SQL Express in dev) |
| Identity | ASP.NET Core Identity (users/roles/hashing/lockout) |
| Auth | **JWT** access tokens + rotating refresh tokens |
| Validation | FluentValidation |
| API docs | OpenAPI + Scalar UI |
| Tests | xUnit + Moq |
| Frontend (separate) | Angular 21 SPA |

---

## 2. Technology Stack & Dependencies

**Wayfare.Api** (`net10.0`, `Microsoft.NET.Sdk.Web`)
- `Microsoft.AspNetCore.Authentication.JwtBearer` 10.0.15
- `Microsoft.AspNetCore.Identity.EntityFrameworkCore` 10.0.15
- `Microsoft.EntityFrameworkCore.SqlServer` / `.Design` / `.Tools` 10.0.15
- `Microsoft.AspNetCore.OpenApi` + `Swashbuckle.AspNetCore` + `Scalar.AspNetCore` (API UI)

**Wayfare.Business** (`net10.0`)
- `FluentValidation.DependencyInjectionExtensions` 12.2.0
- `System.IdentityModel.Tokens.Jwt` 8.23.0
- References `Wayfare.Data`

**Wayfare.Data** (`net10.0`)
- EF Core 10, Identity EF stores

**Wayfare.Tests** (`net10.0`)
- `xunit` 2.9.3, `Moq` 4.21.0, `Microsoft.NET.Test.Sdk`, `coverlet.collector`

---

## 3. Architecture Overview

The solution follows a **layered architecture** with a one-way dependency rule:

```
Wayfare.Api   ──►   Wayfare.Business   ──►   Wayfare.Data
(HTTP layer)        (business logic)          (persistence / domain entities)
```

| Layer | Project | Responsibility |
|---|---|---|
| **API** | `Wayfare.Api` | Controllers (routing, HTTP status), middleware, DI composition, seeding, background job, infra services (current-user, file storage) |
| **Business** | `Wayfare.Business` | Services (use cases), DTOs, interfaces, validators, exceptions, constants — **all business rules live here** |
| **Data** | `Wayfare.Data` | Domain entities, `AppDbContext`, repositories, EF migrations |

**Key architectural patterns**
- **Repository pattern** — repositories abstract EF Core; services never touch `DbContext` directly.
- **DTO mapping** — entities never leave the service boundary; DTOs are returned to the API/UI.
- **Service-layer authorization** — role checks happen in controllers (`[Authorize(Roles=...)]`) *and* fine-grained ownership checks happen in services (e.g. "only the owner can submit").
- **Constructor injection** throughout (primary constructors) with an `AddScoped` DI registration block in `Program.cs`.
- **Cross-cutting concerns** handled centrally: exception → HTTP mapping middleware, validation via FluentValidation, auditing via `DbContext.SaveChangesAsync` override.

---

## 4. Folder Structure

```
Wayfare/
├─ Wayfare.slnx                      Solution file (Api, Business, Data, Tests)
├─ README.md
├─ src/
│  ├─ Wayfare.Api/                   ── HTTP / composition layer ──
│  │  ├─ Controllers/                AuthController, TravelRequestsController,
│  │  │                              ApprovalsController, ExpenseClaimsController,
│  │  │                              PoliciesController, TicketsController,
│  │  │                              TravelDeskController, ReportsController,
│  │  │                              ExchangeRatesController, DepartmentsController,
│  │  │                              AdminUsersController, AdminAuditLogsController
│  │  ├─ Middleware/
│  │  │  └─ ExceptionHandlingMiddleware.cs   Global exception → ProblemDetails mapper
│  │  ├─ BackgroundJobs/
│  │  │  └─ ApprovalEscalationJob.cs         Hosted service: reassigns overdue approvers
│  │  ├─ Extensions/
│  │  │  └─ UserExtensions.cs                ClaimsPrincipal.GetEmployeeId()
│  │  ├─ Services/
│  │  │  ├─ HttpCurrentUser.cs               Reads user id from JWT for auditing
│  │  │  └─ LocalFileStorage.cs              Disk-backed receipt storage (IFileStorage)
│  │  ├─ Seed/
│  │  │  └─ DbSeeder.cs                      Dev-only demo users, departments, policies, rates
│  │  ├─ Program.cs                          App bootstrap + DI + middleware pipeline
│  │  └─ appsettings.json / appsettings.Development.json
│  │
│  ├─ Wayfare.Business/              ── business logic layer ──
│  │  ├─ Services/                   ApprovalService, ClaimWorkflowService,
│  │  │                              TravelRequestService, ExpenseClaimService,
│  │  │                              PolicyService, PolicyAdminService,
│  │  │                              EscalationService, AuthService, JwtTokenService,
│  │  │                              TravelDeskService, TicketService, ReportService,
│  │  │                              DepartmentAdminService, UserAdminService,
│  │  │                              AuditLogService, ExchangeRateService,
│  │  │                              IdentityGateway, *Mapper, RowVersionHelper,
│  │  │                              LoggingNotificationService, JwtSettings
│  │  ├─ Dtos/                       AuthDtos, TravelRequestDtos, ApprovalDtos,
│  │  │                              ExpenseDtos, ReportDtos, TicketDtos,
│  │  │                              TravelDeskDtos, AdminDtos, PagedResult
│  │  ├─ Interfaces/                 I*Service + infrastructure interfaces
│  │  ├─ Validators/                 FluentValidation validators (one file per area)
│  │  ├─ Exceptions/                 BusinessRuleException, ForbiddenException, NotFoundException
│  │  └─ Constants/                  Roles, Limits, ClaimNames, NumberPrefixes, ReceiptRules
│  │
│  └─ Wayfare.Data/                  ── persistence / domain layer ──
│     ├─ Entities/                   Department, Employee, TravelPolicy, TravelRequest,
│     │                              ItinerarySegment, ApprovalStep, ExpenseClaim,
│     │                              ExpenseItem, SupportTicket, TicketComment,
│     │                              AuditLog, RefreshToken, ExchangeRate, Enums,
│     │                              AuditableEntity (base)
│     ├─ Repositories/               I*Repository + implementations (EF Core queries)
│     ├─ Migrations/                 EF Core migrations (Initial → reporting/support indexes)
│     ├─ AppDbContext.cs             DbSets, model conventions, audit + stamping
│     └─ ICurrentUser.cs             Abstraction used for CreatedBy / audit user
│
└─ tests/
   └─ Wayfare.Tests/                 xUnit unit tests for the business layer
```

---

## 5. Domain Model (Entities & Enums)

### 5.1 Enumerations (`Enums.cs`)

| Enum | Values |
|---|---|
| `ApproverRole` | Manager(1), DepartmentHead(2), Finance(3), Executive(4) |
| `RequestStatus` | Draft, Submitted, InApproval, Approved, Rejected, Cancelled, ItineraryRecorded, Completed |
| `ApprovalDecision` | Pending(0), Approved(1), Rejected(2), Skipped(3) |
| `ClaimStatus` | Draft, Submitted, InApproval, FinanceReview, Approved, Rejected, Paid |
| `TravelMode` | Flight, Hotel, Cab, Train, Bus, Other |
| `FlightClass` | Economy(1) < PremiumEconomy(2) < Business(3) < First(4) — **ordered for numeric comparison** |
| `ExpenseCategory` | Airfare, Lodging, Meals, LocalTransport, Visa, Miscellaneous |
| `TicketStatus` | Open, InProgress, Resolved, Closed |

> All enums are persisted **as strings** in the database and serialized as strings in JSON.

### 5.2 Entity Relationships

```
Department 1 ──* Employee            (Department.HeadEmployeeId → an Employee)
Employee   1 ──* Employee            (Manager / DirectReports: self-referencing hierarchy)
Employee   1 ──* TravelRequest
TravelRequest 1 ──* ItinerarySegment (cascade delete)
TravelRequest 1 ──* ApprovalStep     (travel-request approvals)
TravelRequest 1 ──* ExpenseClaim
ExpenseClaim  1 ──* ExpenseItem      (cascade delete)
ExpenseClaim  1 ──* ApprovalStep     (claim approvals — shared table via nullable FKs)
SupportTicket 1 ──* TicketComment    (cascade delete)
Employee   1 ──* SupportTicket       (RaisedBy / AssignedTo)
TravelPolicy  * ── 1 Department|null (null = company-wide, per grade)
ExchangeRate  (one row per currency)
RefreshToken  * ── 1 IdentityUser
AuditLog      (append-only, no relationships)
```

**Full entity list**
- **Department** — name, cost center, head employee, annual travel budget.
- **Employee** — code, name, email, grade, department, manager, `IdentityUserId` link, `IsActive`.
- **TravelPolicy** — grade-scoped limits (see §9).
- **TravelRequest** — `RequestNumber` (`TR-YYYY-NNNNNN`), city pair, dates, estimated cost, currency, advance, status, policy-violation flags; owns segments, approval steps and claims.
- **ItinerarySegment** — travel mode, origin/destination, departure/arrival, flight class, cost, booking reference.
- **ApprovalStep** — the heart of the workflow: sequence, approver role, approver id, optional delegate, decision, comments, due date. Belongs to **either** a travel request **or** an expense claim (nullable FKs).
- **ExpenseClaim** — `ClaimNumber` (`EC-YYYY-NNNNNN`), total, advance-adjusted, payment reference, paid-at; `NetPayable` computed.
- **ExpenseItem** — category, date, amount, currency, exchange rate, `AmountInBase` computed, violation flag, receipt path.
- **SupportTicket / TicketComment** — the travel-desk helpdesk.
- **AuditLog** — old/new JSON snapshots per change.
- **RefreshToken** — hashed refresh token with expiry/revocation.
- **ExchangeRate** — currency → base-rate (INR).

### 5.3 Base class: `AuditableEntity`

Every business entity (except `RefreshToken`, `AuditLog`) derives from `AuditableEntity`:

```csharp
Id, CreatedAt, CreatedBy, UpdatedAt, RowVersion
```

---

## 6. Database Design (`AppDbContext`)

`AppDbContext : IdentityDbContext<IdentityUser>` is the single EF Core context. Notable design decisions:

1. **Global conventions** (`ConfigureConventions`)
   - All **enums stored as strings** (max 30 chars).
   - All **decimals = precision (18,2)** by default (overridden to `(18,6)` for exchange rates).

2. **Foreign keys default to `NoAction`**
   - A loop sets every FK between the project's own entities to `DeleteBehavior.NoAction`, avoiding multiple-cascade-path errors. Identity tables are untouched.
   - **Child rows that must cascade** are configured explicitly: `ItinerarySegment`, `ExpenseItem`, `TicketComment`.

3. **Optimistic concurrency**
   - Every `AuditableEntity` gets a `RowVersion` (`byte[]`) with `.IsRowVersion()`. Concurrent edits surface as `DbUpdateConcurrencyException` → HTTP **409**.

4. **Unique indexes**
   - `Employee.EmployeeCode`, `Employee.Email`
   - `TravelPolicy (DepartmentId, Grade)` — *one policy per department/grade* (company-wide rows included; `HasFilter(null)` keeps SQL Server NULL semantics)
   - `TravelRequest.RequestNumber`, `ExpenseClaim.ClaimNumber`, `SupportTicket.TicketNumber`
   - `ExchangeRate.Currency`, `RefreshToken.TokenHash`

5. **Performance indexes**
   - `SupportTicket.Status`, `AuditLog.Timestamp`, `AuditLog (EntityName, EntityId)`, `RefreshToken.IdentityUserId`.

6. **Database sequences**
   - SQL Server sequences `TravelRequestNumbers`, `ExpenseClaimNumbers`, `SupportTicketNumbers` power human-readable business numbers.
   - Generated via raw ADO.NET (`SELECT NEXT VALUE FOR ...`) to avoid an EF query-wrapping limitation.

7. **Automatic stamping + auditing**
   - `SaveChanges()` (sync) **throws deliberately** — everything must go through `SaveChangesAsync`.
   - `SaveChangesAsync`:
     - Stamps `CreatedAt/CreatedBy` on insert and `UpdatedAt` on update (protecting `CreatedAt/CreatedBy`).
     - Builds an `AuditLog` per changed entity (old values on delete/modify, new values on add/modify) with `RowVersion`/`UpdatedAt` skipped.
     - Writes audit rows **after** the main save (new entities only have their Id then), **inside one transaction** so it is all-or-nothing.

---

## 7. Security & Authentication

### 7.1 Identity
ASP.NET Core Identity is configured **without cookies or UI** — only users, roles, password hashing and lockout:
- Password min length 8, unique email.
- Lockout enabled: **5 failed attempts → 5-minute lockout**.
- Roles: `Employee`, `Manager`, `Finance`, `Admin`.

### 7.2 JWT (`JwtTokenService`)
- HS256 signed, symmetric key (≥32 chars, from user secrets).
- **Access token TTL 30 min**, claims: `sub` (user id), `email`, `employeeId`, `role` (multiple), `jti`.
- `MapInboundClaims = false` keeps claim names verbatim; `NameClaimType = sub`, `RoleClaimType = role`.
- Issuer/Audience validated, 30s clock skew.

### 7.3 Refresh tokens (`AuthService` + `RefreshToken`)
- Random 64-byte token, stored **SHA-256 hashed** (never in plain text), TTL **7 days**.
- **Rotation on refresh**: the old token is revoked and a new pair issued.
- **Revoked on**: logout, password change (all sessions), and employee deactivation.
- Refresh/logout return `null`/no-op silently — the endpoint never leaks token validity.

### 7.4 Authorization model
- **Coarse-grained**: `[Authorize(Roles = "Finance,Admin")]` etc. on controllers/actions.
- **Fine-grained (ownership)**: enforced in services — e.g. only the request owner can submit/cancel, only the assigned approver (or delegate) can decide, drafts are private, employees cannot approve their own claims.
- **`employeeId` is always taken from the JWT** via `User.GetEmployeeId()`, never from the request body — client cannot impersonate.

---

## 8. Core Workflows

### 8.1 Travel Request Lifecycle

```
Draft ──submit──► InApproval ──all approved──► Approved ──desk records──► ItineraryRecorded ──trip over──► Completed
                     │                                   │
                     └──reject──► Rejected               └──cancel (owner)──► Cancelled
```

**Create / edit (Draft only)** — `TravelRequestService`
- Owner-only; only **Draft** requests are editable.
- `RequestNumber` generated from the SQL sequence: `TR-YYYY-NNNNNN`.
- Itinerary segments: max **20** per request; each segment must depart inside the trip date range; `EstimatedCost` is the sum of segment costs.
- Deleting/updating requires the current `RowVersion` (optimistic concurrency).

**Submit** — `ApprovalService.SubmitAsync`
Guardrails before routing:
1. Only the owner may submit; only a `Draft` can be submitted.
2. At least **one itinerary segment**.
3. Currency must be **INR** (base) — multi-currency on requests not yet supported.
4. Trip start date cannot be in the past.
5. Employee **must have a manager** (otherwise routing is impossible).
6. The travel policy is resolved for the employee's grade and the request is **evaluated** (see §9).
7. An **approval chain** is built and steps are persisted; status → `InApproval`; the first approver is notified.

**Approval chain construction** (deduplicated, no self-approval):

| Tier | Approver | Condition |
|---|---|---|
| 1 | **Direct manager** (always) | — |
| 2 | **Department head** | `EstimatedCost > policy.ManagerOnlyLimit` **OR** the request has a policy violation |
| 3 | **Admin (Executive)** | `EstimatedCost > policy.ExecutiveApprovalAbove` (resolved by role) |

Each step gets a `DueAt` of **now + 48h** when it becomes current.

**Decide** — `ApprovalService.DecideAsync`
- Only the assigned approver or their delegate may act; step must be `Pending`; request must be `InApproval`.
- An earlier tier must be `Approved` first.
- **Reject** → request `Rejected`, remaining steps `Skipped`.
- **Approve** → next pending step becomes current (new 48h due) or, if none remain, request `Approved`.
- Notifications: approver gets "request needs approval"; requester gets the final decision.

**Cancel** — owner can cancel `Draft`, `InApproval` or `Approved`; pending steps become `Skipped`.

### 8.2 Approval Escalation (background job)

- `ApprovalEscalationJob` (hosted service) starts after **30 s**, then runs every **5 min**.
- `EscalationService.EscalateOverdueStepsAsync` finds steps whose `DueAt` has passed.
- It walks **up the original approver's own management line** (up to 5 hops) to find someone eligible (active, not the requester, not already in the chain) and sets `DelegatedToId` — delegating rather than mutating the step's owner, so history is preserved.
- The step is annotated with an `"Auto-escalated"` marker; **escalation happens at most once per step** (a second timeout is only logged and the due date is pushed forward to avoid log spam).
- Notifications are sent **only after the save succeeds**; a concurrent save failure is swallowed and retried on the next tick (the job never crashes the host).

### 8.3 Expense Claims (multi-tier + finance)

```
Draft ──submit──► InApproval ──manager(/head) approved──► FinanceReview ──finance approves──► Approved ──pay──► Paid
   │                  └──reject──► Rejected                        └──finance rejects──► Rejected
```

**Create / items** — `ExpenseClaimService`
- A claim can be created only for the owner's trip, only when the trip is `Approved`/`ItineraryRecorded`/`Completed`, and only **once per trip**.
- `ClaimNumber`: `EC-YYYY-NNNNNN`; `AdvanceAdjusted` auto-filled from the trip's requested advance.
- Items: max **50**; date cannot be in the future and cannot be more than **30 days** before trip start.
- **Currency conversion**: each item stores its own `ExchangeRate` snapshot (from the `ExchangeRate` table); `AmountInBase = round(Amount × ExchangeRate, 2)`.
- **Receipts**: uploaded as `multipart/form-data`, validated (type + byte signature), stored via `IFileStorage`; the file is deleted if the DB save fails. **Required above 500 INR** per item.
- Policy flags and claim total are recalculated on every add/remove.

**Submit** — `ClaimWorkflowService.SubmitAsync`
- Owner-only, Draft-only, at least one item; every item above 500 INR must have a receipt; employee must have a manager.
- Final policy pass at submit time; chain = **manager (tier 1)** + **department head** only if any item is a policy violation; status → `InApproval`.

**Decide (manager/head)** — mirrors the travel-request decision engine; when the last tier approves, status → **`FinanceReview`**.

**Finance** (role `Finance` only)
- `FinanceQueue` lists `FinanceReview` (or `Approved`) claims.
- `FinanceDecide` — cannot review own claim; appends a `Finance` approval step (preserving comments/history); → `Approved` or `Rejected`.
- `Pay` — cannot pay own claim; only `Approved` claims; records `PaymentReference` + `PaidAt`; → `Paid`.

### 8.4 Travel Desk (role `Admin`)

`TravelDeskService` — queue over `Approved` / `ItineraryRecorded` / `Completed` requests:
- **RecordBooking** — attach a booking reference to a segment (allowed for `Approved`/`ItineraryRecorded`).
- **MarkRecorded** — requires **every** segment to have a booking reference (use "N/A" if nothing booked); → `ItineraryRecorded`.
- **Complete** — only after the trip end date has passed; → `Completed`.

### 8.5 Support Tickets

`TicketService` — helpdesk for travel/booking issues:
- Employee creates a ticket (`TK-YYYY-NNNNNN`, status `Open`), optionally linked to their own travel request.
- Staff = `Admin`. Staff see the full queue, can `Assign` (to an active admin; `Open` → `InProgress`) and change status.
- **Status transitions are a strict state machine**: `Open → {InProgress, Resolved, Closed}`, `InProgress → {Resolved, Closed}`, `Resolved → {InProgress, Closed}`, `Closed` is **final**.
- The requester can only **close** their own ticket; closed tickets accept no comments/reassignment.

---

## 9. Policy Engine (`PolicyService`)

Policies are **per grade**, optionally **per department** (with a company-wide fallback).

**Policy resolution**: a department-specific policy wins; otherwise the company-wide policy for that grade; if neither exists → `BusinessRuleException`.

**Travel-request evaluation** (`EvaluateTravelRequest`) flags:
1. **Advance booking** — `StartDate − today < policy.AdvanceBookingDays`.
2. **Flight class** — segment's class must not exceed `policy.AllowedFlightClass` (enum ordering).
3. **Hotel cost/night** — `EstimatedCost ÷ nights > policy.MaxHotelPerNight`.

Violations set `HasPolicyViolation` + `ViolationNotes` on the request and **force department-head approval**.

**Expense evaluation** (`FlagExpenseItems`) flags:
- **Lodging** — a single item above `MaxHotelPerNight`.
- **Meals / Local transport** — the **daily total** of that category above the daily limit (all items that day are flagged).

A single policy row carries: hotel/night, meal/day, local-transport/day, allowed flight class, advance-booking days, `ManagerOnlyLimit`, and `ExecutiveApprovalAbove` (both drive the approval chain).

---

## 10. API Reference

Base route pattern: `/api/...`. All endpoints require `Authorization: Bearer <token>` unless marked *anonymous*.
Enums travel as **strings** in requests/responses.

### Authentication — `AuthController` (`/api/auth`)
| Method | Route | Notes |
|---|---|---|
| POST | `/login` | anonymous; returns access + refresh token, roles, employeeId |
| POST | `/Refresh` | anonymous; rotates refresh token |
| POST | `/logout` | anonymous; revokes refresh token |
| GET | `/me` | echoes decoded claims (diagnostic) |
| POST | `/change-password` | revokes all refresh tokens |

### Travel Requests — `/api/travel-requests`
| Method | Route | Notes |
|---|---|---|
| POST | `/` | create draft |
| GET | `/mine` | paged, filterable by status |
| GET | `/team` | direct reports + (for a head) their department |
| GET | `/{id}` | owner, approver, manager/head, or Finance/Admin |
| PUT | `/{id}` | draft-only; RowVersion |
| POST | `/{id}/segments` | add segment |
| DELETE | `/{id}/segments/{segmentId}` | remove segment |
| POST | `/{id}/submit` | start approval |
| POST | `/{id}/cancel` | cancel |

### Approvals — `/api/...`
| Method | Route | Notes |
|---|---|---|
| GET | `/api/pending-approvals` | travel-request steps this user can act on |
| POST | `/api/approvals/{stepId}/decide` | approve / reject |

### Expense Claims — `/api/claims`
| Method | Route | Notes |
|---|---|---|
| POST | `/` | create claim for an approved trip |
| GET | `/mine` | paged |
| GET | `/{id}` | owner / approver / Finance/Admin |
| POST | `/{id}/items` | multipart; includes receipt |
| DELETE | `/{id}/items/{itemId}` | remove item |
| GET | `/{id}/items/{itemId}/receipt` | download receipt |
| POST | `/{id}/submit` | start approval |
| GET | `/pending-approvals` | claim steps this user can act on |
| POST | `/approvals/{stepId}/decide` | manager/head decision |
| GET | `/finance-queue` | **Finance** only |
| POST | `/{id}/finance-decision` | **Finance** only |
| POST | `/{id}/pay` | **Finance** only |

### Policies — `/api/policies` (Admin only)
`GET /`, `GET /{id}`, `POST /`, `PUT /{id}`, `DELETE /{id}`.

### Travel Desk — `/api/travel-desk` (Admin only)
`GET /queue`, `PUT /requests/{id}/segments/{segmentId}/booking`, `POST /requests/{id}/mark-recorded`, `POST /requests/{id}/complete`.

### Tickets — `/api/tickets`
`POST /`, `GET /mine`, `GET /` (Admin queue), `GET /assignees` (Admin), `GET /{id}`, `POST /{id}/comments`, `PATCH /{id}/assign` (Admin), `PATCH /{id}/status`.

### Reports — `/api/reports`
`GET /spend-by-department` (Finance/Admin; head = own dept), `GET /policy-violations` (same), `GET /pending-reimbursements` (Finance/Admin).

### Exchange Rates — `/api/exchange-rates`
`GET /` (any signed-in user), `PUT /{currency}` (Finance/Admin).

### Departments — `/api/departments`
`GET /lookup` (any signed-in user), `GET /`, `GET /{id}` (Admin/Finance), `POST /`, `PUT /{id}` (Admin).

### Admin — `/api/admin/...` (Admin only)
- `/users`: `GET roles`, `GET`, `GET /{id}`, `POST`, `PUT /{id}`, `POST /{id}/deactivate`, `POST /{id}/activate`, `POST /{id}/reset-password`.
- `/audit-logs`: `GET` (paged, filterable).

---

## 11. Cross-Cutting Concerns

### 11.1 Error handling (`ExceptionHandlingMiddleware`)
Maps exceptions to RFC-7807 `ProblemDetails`:

| Exception | Status | Meaning |
|---|---|---|
| `ValidationException` (FluentValidation) | **400** | field-level errors in a `ValidationProblemDetails` |
| `BusinessRuleException` | **400** | business rule violated |
| `ForbiddenException` | **403** | not authorized for this action/record |
| `NotFoundException` | **404** | missing resource |
| `DbUpdateConcurrencyException` | **409** | stale RowVersion — "reload and retry" |
| anything else | **500** | stack trace only in Development |

### 11.2 Validation
FluentValidation validators are auto-registered (`AddValidatorsFromAssemblyContaining<...>`) and invoked in services via `ValidateAndThrowAsync`, so rules are enforced no matter which entry point is used.

### 11.3 Pagination
`PagedResult<T>` (`Items`, `Page`, `PageSize`, `TotalCount`); page sizing clamped by `Limits` (default 10, max 50).

### 11.4 Notifications
`INotificationService` has a logging implementation (`LoggingNotificationService`) — a seam for real email later. All notification calls are wrapped in try/catch so **notification failures never fail a business operation**.

### 11.5 File storage
`IFileStorage` → `LocalFileStorage`: writes receipts under `uploads/receipts` (or `Storage:ReceiptsRoot`), generates GUID keys, and **guards against path traversal**. `ReceiptRules` validates extension **and** file signature (magic bytes), and reports the correct content type on download.

### 11.6 CORS & middleware pipeline
```csharp
app.UseCors("Angular");                       // first, so preflight + error responses get CORS headers
app.UseMiddleware<ExceptionHandlingMiddleware>();
// dev: MapOpenApi + MapScalarApiReference (/scalar/v1) + seed
app.UseHttpsRedirection();
app.UseAuthentication();                       // before Authorization
app.UseAuthorization();
app.MapControllers();
```
Allowed origin default: `http://localhost:4200` (Angular dev server); `Content-Disposition` is exposed so the SPA can read receipt download filenames.

### 11.7 Configuration
- `Jwt`: Issuer, Audience, `AccessTokenMinutes` (30), `RefreshTokenDays` (7). The signing **key comes from user secrets** (startup throws if missing or <32 chars).
- `Cors:AllowedOrigins`, `ConnectionStrings:DefaultConnection`, `Storage:ReceiptsRoot`, `Seed:DemoPassword`.

### 11.8 Seeding (Development only)
`DbSeeder` (run only in Development) creates roles, demo exchange rates (USD/EUR/GBP), two departments (Engineering, Finance), four demo users (admin / manager / employee / finance) with a reporting line, company-wide policies for grades G1–G7 (INR limits and thresholds), plus one department-specific override to exercise the fallback logic.

---

## 12. Testing (`tests/Wayfare.Tests`)

Unit tests target the **business layer** with **Moq** for repositories/gateways:

`AuthServiceTests`, `TravelRequestServiceTests`, `TravelRequestValidatorTests`, `TravelRequestViewTests`,
`ApprovalServiceTests`, `ClaimWorkflowServiceTests`, `ExpenseServiceTests`, `EscalationServiceTests`,
`PolicyServiceTests`, `PolicyServiceExpenseTests`, `ReportServiceTests`, `TicketServiceTests`,
`TravelDeskServiceTests`, `DepartmentAdminServiceTests`, `PolicyAdminServiceTests`,
`UserAdminServiceTests`, `AuditLogServiceTests` (+ `TestHelpers`).

Coverage focuses on state-machine transitions, authorization rules, policy evaluation, approval chain construction, escalation, and admin safeguards.

---

## 13. Running the Backend (Local)

```bash
# from the Wayfare solution folder
dotnet restore
dotnet ef database update --project src/Wayfare.Data --startup-project src/Wayfare.Api
dotnet run --project src/Wayfare.Api
```

- Provide the JWT key and `Seed:DemoPassword` via **user secrets**:
  ```bash
  dotnet user-secrets set "Jwt:Key" "<at-least-32-characters>" --project src/Wayfare.Api
  dotnet user-secrets set "Seed:DemoPassword" "<demo-password>" --project src/Wayfare.Api
  ```
- API docs (Development): **`/scalar/v1`** (OpenAPI with a Bearer "Authorize" box).
- Database: SQL Server (`Server=HUSSAIN\SQLEXPRESS;Database=WayfareDb` in the dev settings).
- Run tests: `dotnet test`.

---

## 14. Design Highlights (Good Talking Points for Evaluation)

1. **Clean layering** with a strict `Api → Business → Data` dependency direction — the API knows nothing about EF; business rules are independent of the web layer.
2. **Policy-driven, data-configurable approvals** — grades, limits and approval tiers are database rows, not hard-coded constants.
3. **A reusable approval engine** (`ApprovalStep`) serving two different documents (travel requests and expense claims) with sequence enforcement, delegation and escalation.
4. **Robust concurrency** — `RowVersion` optimistic locking surfaces as HTTP 409, preventing lost updates (e.g. two Finance users paying the same claim).
5. **Automatic auditing** baked into `SaveChangesAsync` with a transactional old/new-value snapshot.
6. **Solid security posture** — Identity lockout, JWT with refresh-token rotation and hashing, ownership checks in the service layer, `employeeId` derived from the token.
7. **Defensive integrations** — notifications and escalations are failure-isolated; file uploads validate type and byte signature; storage blocks path traversal; the DB save and file write are kept consistent.
8. **Human-readable business identifiers** via SQL sequences (`TR-…`, `EC-…`, `TK-…`).
9. **Self-healing workflow** — the background escalation job reassigns overdue approvals without blocking the request.

---

## 15. Known Limitations & Planned Work

- **Multi-currency travel requests** are not yet allowed (submission is restricted to the base currency INR); expense items already support per-item currency + stored rate.
- `RequestStatus.Submitted` and `ClaimStatus.Submitted` exist in the enums but submission transitions directly to `InApproval` — these values are reserved/unused today.
- **Notifications are log-only** (`LoggingNotificationService`) — a real email/SMS provider is a planned swap behind `INotificationService`.
- **File storage is local disk** for development; production should use Azure Blob / S3 behind `IFileStorage`.
- **No external booking API** — the travel desk records booking references manually.
- **Refresh tokens are not purged** periodically (revoked/expired rows accumulate).
- Sync `SaveChanges` is intentionally disabled; all writes must use async APIs.
