# MediTrack — Clinic management & telemedicine

A clinic platform built as a portfolio flagship: appointment scheduling with **computed free slots**, electronic **medical records**, **prescriptions with digital signing**, and a full **access-audit trail** — with strict role separation at its core: **administrators run the clinic but can never read clinical data**.

**Live demo:** https://luisgxz.github.io/MediTrack/about · **API:** Azure App Service (free tier — first request after idle may take ~30–60 s)

| | |
|---|---|
| ![Login](docs/screenshots/01-login.png) | ![Doctor dashboard](docs/screenshots/02-doctor-dashboard.png) |
| ![Patient record](docs/screenshots/03-patient-record.png) | ![Weekly calendar](docs/screenshots/04-calendar.png) |
| ![3-step booking](docs/screenshots/05-booking.png) | ![Audit log](docs/screenshots/06-audit.png) |

## Demo accounts

| Role | Email | Password |
|---|---|---|
| Doctor | `doctor@meditrack.dev` | `Demo1234!` |
| Patient | `patient@meditrack.dev` | `Demo1234!` |
| Admin | `admin@meditrack.dev` | `Demo1234!` |

Try the admin: it manages appointments and users, but gets **403** on any medical record or prescription — and every clinical access by anyone shows up in its audit log.

## Stack

- **Backend:** .NET 9 Web API · Clean Architecture (Domain / Application / Infrastructure / Api) · EF Core 9 · SQL Server
- **Frontend:** Angular 20 (standalone, signals, lazy routes) · hand-written bilingual EN/ES copy system · custom SCSS design system
- **Auth:** JWT (15 min) + rotating refresh tokens + account lockout · RBAC enforced in the service layer
- **Tests:** 74 xUnit tests (domain state machine, slot collisions, RBAC, audit append-only, prescription signing) — application tests run on SQLite in-memory
- **Delivery:** GitHub Actions CI · frontend on GitHub Pages · API + DB on Azure (App Service F1 + Azure SQL serverless)

## Highlights

- **Appointment state machine** lives in the entity (`Pending → Confirmed → Completed`, `Cancelled`/`NoShow`), so invalid transitions are unrepresentable. Rescheduling requires 2-hour notice and keeps the original date.
- **Free slots are never stored** — computed from each doctor's weekly availability minus active appointments, with a second overlap check inside the booking transaction to kill double-booking races.
- **Append-only audit log**: the `DbContext` rejects any update/delete on audit entries; clinical services write the trail explicitly via `IAuditWriter`.
- **Signed prescriptions are immutable** — enforced in the domain entity, verified by tests.
- Reminder `BackgroundService` (24 h window, idempotent via `ReminderSentAtUtc`), in-app bilingual notifications.

## Run locally

Requirements: .NET 9 SDK, Node 20+, SQL Server (local, Windows auth).

```bash
# API — migrates and seeds demo data automatically in Development (http://localhost:5190)
dotnet run --project backend/MediTrack.Api --urls http://localhost:5190

# Frontend (http://localhost:4200)
cd frontend && npm install && npm start
```

```bash
dotnet test backend/MediTrack.sln   # 74 tests
```

## Documentation

- [`docs/TECHNICAL.md`](docs/TECHNICAL.md) — architecture deep-dive for technical interviewers
- [`/about`](https://luisgxz.github.io/MediTrack/about) — the same summary inside the app, bilingual, no login needed

---

Luis Chiquito Vera · [Portfolio](https://luisgxz.github.io/portfolio/) · 2026
