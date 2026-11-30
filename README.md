# Wayfare — Corporate Travel & Expense Management System

[![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-10.0-5C2D91?logo=.net&logoColor=white)](https://dotnet.microsoft.com/)
[![Angular](https://img.shields.io/badge/Angular-21-DD0031?logo=angular&logoColor=white)](https://angular.io/)
[![SQL Server](https://img.shields.io/badge/SQL%20Server-Express-CC2927?logo=microsoftsqlserver&logoColor=white)](https://www.microsoft.com/sql-server)
[![License](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)

> From **request to reimbursement** — a policy-driven travel & expense platform for enterprise teams.

Wayfare is a full-stack corporate travel and expense management application. Employees raise travel requests with itineraries, which move through a **multi-tier approval chain** driven by their grade-based travel policy. After a trip is approved and booked by the travel desk, the employee files an **expense claim**, which is routed through managers and Finance for reimbursement. A **support ticket desk**, **reporting/analytics**, and full **audit logging** round out the system.

---

## ✨ Features

### 🏢 Employee & Identity
- ASP.NET Core Identity (users, roles, password hashing, lockout)
- JWT access tokens (30 min) + rotating refresh tokens (7 days), stored hashed
- Role-based access: **Employee · Manager · Finance · Admin**
- Fine-grained ownership checks at the service layer

### ✈️ Travel Requests
- Draft, save, and submit travel requests with multi-segment itineraries (flight/hotel/cab/train/bus)
- Auto-generated request numbers (`TR-YYYY-NNNNNN`)
- **Policy evaluation** at submit time (advance booking, flight class, hotel-per-night)
- **Dynamic approval chain**: Manager → Department Head (if cost > limit or policy violation) → Admin/Executive (if cost > executive threshold)
- Optimistic concurrency (RowVersion) + automatic audit logging

### ✅ Approval Workflow
- Sequential tiered approval with comments and 48h per-step SLA
- Delegation for overdue approvals via a **background escalation job**
- Reject / approve / cancel with full history

### 💼 Expense Claims
- Multi-currency line items with per-item exchange-rate snapshot
- Receipt upload (PDF/JPG/PNG, validated by extension + byte signature)
- Receipt required above a threshold; policy flags applied per item
- Manager → Department Head → **Finance review → payment** (`EC-YYYY-NNNNNN`)
- Reimbursement tracking with payment reference

### 🎟️ Support Desk
- Raise tickets (`TK-YYYY-NNNNNN`), link to a travel request
- Assign to admins, comment, and a strict status state machine (Open → InProgress → Resolved → Closed)

### 📊 Reports & Analytics
- Spend-by-department vs. budget
- Policy violations across trips and claims
- Pending reimbursements with net-payable calculation

### 🔧 Admin & Governance
- Department, user, and policy CRUD
- Automatic audit trail (old/new value snapshots) on every entity change
- Exchange rate management (base currency INR)

---

## 🏗️ Architecture

Clean, **layered architecture** with a strict one-way dependency direction:

```
Wayfare.Api  →  Wayfare.Business  →  Wayfare.Data
  (HTTP)         (business logic)     (entities / EF Core)
```

| Layer | Project | Responsibility |
|---|---|---|
| **API** | `Wayfare.Api` | Controllers, middleware, DI composition, seeding, background job, infra services |
| **Business** | `Wayfare.Business` | Services, DTOs, interfaces, validators, exceptions, constants — all business rules |
| **Data** | `Wayfare.Data` | Entities, `AppDbContext`, repositories, EF Core migrations |

Key patterns: **Repository**, **DTO mapping** (entities never leave the service boundary), **service-layer authorization**, **FluentValidation**, and centralised exception → HTTP mapping middleware.

### Domain model (simplified)
```
Department ──< Employee ──< TravelRequest ──< ItinerarySegment
                          └──< TravelRequest ──< ApprovalStep
Employee ──< ExpenseClaim ──< ExpenseItem
                  └──< ApprovalStep
Employee ──< SupportTicket ──< TicketComment
TravelPolicy (per grade, optionally per department)
ExchangeRate, RefreshToken, AuditLog
```

---

## 🛠️ Tech Stack

| Area | Technology |
|---|---|
| Backend | **ASP.NET Core Web API (.NET 10)** |
| ORM / DB | **EF Core 10** · SQL Server |
| Auth | ASP.NET Core Identity + **JWT** + refresh tokens |
| Validation | FluentValidation |
| API Docs | OpenAPI + Scalar UI |
| Background jobs | ASP.NET Core hosted service |
| Frontend | **Angular 21** (standalone, signals, SPA) |
| Tests | **xUnit** + **Moq** |

---

## 📂 Project Structure

```
Wayfare/
├─ src/
│  ├─ Wayfare.Api/            Controllers, middleware, Program.cs, background job, seed
│  │   ├─ Controllers/        12 controllers (Auth, TravelRequests, Approvals, Claims, ...)
│  │   ├─ Middleware/         ExceptionHandlingMiddleware
│  │   ├─ BackgroundJobs/     ApprovalEscalationJob
│  │   ├─ Services/           HttpCurrentUser, LocalFileStorage
│  │   └─ Seed/               DbSeeder (dev demo data)
│  │
│  ├─ Wayfare.Business/       Services, DTOs, Interfaces, Validators, Constants, Exceptions
│  │   ├─ Services/           ApprovalService, ClaimWorkflowService, PolicyService, ...
│  │   ├─ Dtos/               Request/response DTOs per domain
│  │   ├─ Validators/         FluentValidation validators
│  │   └─ Constants/          Roles, Limits, NumberPrefixes, ReceiptRules
│  │
│  └─ Wayfare.Data/           Entities, AppDbContext, Repositories, Migrations
│      ├─ Entities/           Department, Employee, TravelRequest, ExpenseClaim, ...
│      ├─ Repositories/       EF Core repositories
│      └─ Migrations/         EF Core code-first migrations
│
├─ tests/
│  └─ Wayfare.Tests/          xUnit unit tests (business layer)
│
└─ client/
   └─ wayfare-web/            Angular SPA
```

---

## 🚀 Getting Started

### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [SQL Server](https://www.microsoft.com/sql-server/sql-server-downloads) (Express works)
- [Node.js 20+](https://nodejs.org/) (for the Angular client)

### 1. Clone
```bash
git clone https://github.com/<your-username>/Wayfare.git
cd Wayfare
```

### 2. Configure secrets
```bash
dotnet user-secrets set "Jwt:Key" "<at-least-32-character-secret>" --project src/Wayfare.Api
dotnet user-secrets set "Seed:DemoPassword" "<demo-password>" --project src/Wayfare.Api
```

> The JWT key must be at least 32 characters; the app refuses to start if it's missing or too short.

### 3. Set up the database
Update the connection string in `src/Wayfare.Api/appsettings.Development.json`, then run migrations:
```bash
dotnet ef database update --project src/Wayfare.Data --startup-project src/Wayfare.Api
```

### 4. Run the API
```bash
dotnet run --project src/Wayfare.Api
```
- API: `https://localhost:5001` / `http://localhost:5000`
- API docs (dev): **`/scalar/v1`** (use the Authorize box to paste a Bearer token)

### 5. Run the Angular client
```bash
cd client/wayfare-web
npm install
npm start
```
- Client: `http://localhost:4200`

### 6. Run the tests
```bash
dotnet test
```

---

## 🧭 API Overview

Base route: `/api/...`. Enums are serialized as **strings**.

| Module | Routes | Access |
|---|---|---|
| Auth | `POST /auth/login`, `/auth/Refresh`, `/auth/logout`, `/auth/change-password`, `GET /auth/me` | public / bearer |
| Travel Requests | `GET /travel-requests/mine`, `/team`, `{id}` · `POST /`, `/submit`, `/cancel` · `PUT /{id}` · segments CRUD | bearer |
| Approvals | `GET /pending-approvals`, `POST /approvals/{stepId}/decide` | bearer |
| Expense Claims | `GET /claims/mine`, `/pending-approvals`, `/finance-queue` · submit / decide / finance-decision / pay | bearer / Finance |
| Policies | CRUD `/policies` | Admin |
| Travel Desk | `/travel-desk/queue`, booking & completion endpoints | Admin |
| Tickets | `/tickets`, `/mine`, comments, assign, status | bearer / Admin |
| Reports | `/reports/spend-by-department`, `/policy-violations`, `/pending-reimbursements` | Finance/Admin |
| Exchange Rates | `GET /exchange-rates`, `PUT /exchange-rates/{currency}` | Finance/Admin |
| Departments | `GET /departments/lookup`, CRUD | bearer / Admin/Finance |
| Admin | `/admin/users`, `/admin/audit-logs` | Admin |

---

## 🔐 Security

- **Authentication**: JWT (HS256) access tokens + rotation of hashed refresh tokens.
- **Authorization**: role-based (`[Authorize(Roles=...)]`) plus service-layer ownership checks.
- **Lockout**: 5 failed login attempts → 5-minute lockout.
- **Impersonation-proof**: `employeeId` is always read from the JWT, never from the request body.
- **Concurrency**: `RowVersion` optimistic locking → HTTP 409 on stale writes.
- **Audit**: every entity change records old/new JSON snapshots in `AuditLog`.
- **File uploads**: type + byte-signature validation; path-traversal-safe storage.

---

## 🧪 Testing

Unit tests cover the business layer with **Moq** mocks for repositories and gateways:
- Approval & claim workflow state machines
- Policy evaluation & approval-chain construction
- Escalation logic
- Admin, ticket, travel desk, and reporting services

Run:
```bash
dotnet test
```

---

## 🗺️ Workflow

```
Employee Creates Request
        │
        ▼
Save as Draft & Submit  ──►  policy check + build approval chain
        │
        ▼
Manager Review  (Tier 1)  ──►  overdue → auto-escalate to manager's manager
        │ (approved)
        ▼
Dept. Head Review  (Tier 2, if required)
        │ (approved)
        ▼
Finance / Executive Review  (Tier 3, if required)
        │ (approved)
        ▼
Travel Desk → book & record itinerary → complete trip
        │
        ▼
Employee files Expense Claim  (multi-currency + receipts)
        │
        ▼
Manager → Dept. Head → Finance Review → Approved → Paid
```

---

## 📄 License

This project is licensed under the **MIT License** — see the [LICENSE](LICENSE) file for details.

---

## 🤝 Contributing

Contributions are welcome! Please open an issue or submit a pull request.
