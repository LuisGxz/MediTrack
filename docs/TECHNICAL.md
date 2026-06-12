# MediTrack — Technical deep-dive

> For technical interviewers. What was built, how, and which trade-offs were accepted — honestly.

## 1. Scope

Clinic management + telemedicine groundwork: appointment scheduling (computed slots, full lifecycle), electronic medical records with vitals, prescriptions with digital signing, role dashboards, in-app notifications with a reminder background service, and an append-only audit trail of every clinical data access. Out of scope (deliberately): video calls, billing, per-clinic timezones, real SMTP.

## 2. Stack (versions)

| Layer | Tech |
|---|---|
| API | .NET 9 (ASP.NET Core), C# 13, EF Core 9.0.15 |
| DB | SQL Server 2022 (dev) / Azure SQL serverless (prod) |
| Frontend | Angular 20 (standalone, signals), TypeScript strict, SCSS |
| Auth | JWT HS256 + rotating refresh tokens (System.IdentityModel.Tokens.Jwt 8.x) |
| Validation / errors / logs | FluentValidation 12, RFC 7807 ProblemDetails, Serilog |
| Tests | xUnit, SQLite in-memory (Microsoft.Data.Sqlite) |
| CI/CD | GitHub Actions → GitHub Pages (frontend), Azure App Service F1 (API) |

## 3. Architecture

Clean Architecture, four projects:

```
MediTrack.Domain          entities WITH behavior, enums, domain exceptions
MediTrack.Application     feature services, DTOs, validators, interfaces (IAppDbContext, IAuditWriter, IClock, IEmailSender)
MediTrack.Infrastructure  EF Core (DbContext, configurations, migrations), JWT, audit writer, reminders, seeder
MediTrack.Api             thin controllers, ActorResolver, auth pipeline, rate limiting, ProblemDetails handler
```

Service layer (no MediatR — FinPulse, the sibling flagship, demonstrates the vertical-slice/MediatR style; this project shows the classic service-layer style on purpose).

### Patterns — where and why

| Pattern | Where | Why |
|---|---|---|
| Rich domain model | `Appointment`, `Prescription`, `User` | Transitions/immutability/lockout live in the entity; invalid states unrepresentable; unit-testable without DB |
| State machine | `Appointment.Confirm/Complete/Cancel/MarkNoShow/Reschedule` | Each transition validates preconditions and throws typed domain exceptions → 422 |
| Computed projection | `SlotCalculator` (pure static) | Free slots = weekly availability − active appointments. No slot table to drift or corrupt |
| Actor pattern | `Actor(UserId, Role, DoctorProfileId, PatientProfileId)` resolved per request | Every service method knows *who* asks and applies RBAC itself — authorization is testable application logic, not just attributes |
| Cross-cutting audit | `IAuditWriter` called explicitly by clinical services | Explicit > interceptor magic: the audit write is visible at the call site and in code review |
| Rotating refresh tokens | `AuthService` + `RefreshToken` (hash at rest, `ReplacedByTokenHash`) | Replay of a rotated token fails; sessions revocable server-side |
| Background worker | `ReminderBackgroundService` | 15-min scan, 24 h window, idempotent via `Appointment.ReminderSentAtUtc` |

## 4. The RBAC differentiator

The core design decision: **separation of administrative and clinical data**.

| Resource | Patient | Doctor | Admin |
|---|---|---|---|
| Appointments | own | own agenda | all |
| Medical records | own, read-only | patients they treat (appointment link required) | **403 — never** |
| Prescriptions | own, read-only | create + sign own | **403 — never** |
| Patient demographics | own | their patients | ✓ |
| Audit log | — | — | ✓ read-only |

Enforced twice: `[Authorize(Roles=…)]` at the edge **and** per-method checks in services (e.g. `RecordService.EnsureClinicalReadAccessAsync` verifies the doctor actually treats the patient via an appointment link). Tests cover the 403 paths explicitly.

### Audit integrity

`AccessAuditLog` is append-only at three levels: init-only C# properties, a guard in `SaveChangesAsync` that throws on any Modified/Deleted audit entry, and `DeleteBehavior.Restrict` from users. Every clinical read *and* write logs who/what/whose-record/when/IP.

## 5. Data integrity

- Booking runs inside an explicit transaction (`ExecuteInTransactionAsync`, wrapped in the SQL retry strategy) and **re-checks overlap inside the transaction** — the slot-list check alone would race under concurrency.
- `Appointment.RowVersion` (SQL Server rowversion) for optimistic concurrency on writes.
- Transactions immutability: signed prescriptions reject any item changes (domain-level).
- Key indexes: `(DoctorProfileId, ScheduledStartUtc)`, `(PatientProfileId, OccurredAtUtc DESC)`, unique `(DoctorProfileId, DayOfWeek, StartTime)` on availability, unique `Email`, unique hashed refresh token.

## 6. Security

- JWT 15 min; refresh 7 days, **rotated on every use**, SHA-256 hashed at rest, revocable (logout is idempotent).
- Lockout after 5 failed logins (15 min); the same error message for unknown email vs wrong password (no user enumeration).
- PBKDF2 via ASP.NET Identity `PasswordHasher` (versioned format).
- Rate limiting on `/auth` (30/min/IP — sized for an SPA that refreshes on every full page load), CORS allow-list, ProblemDetails that never leak internals, secrets via app settings/env (never committed).

## 7. Performance

- Server-side pagination everywhere (`{items, page, pageSize, total}`, page size clamped ≤100).
- Lazy-loaded Angular routes (every feature is its own chunk); initial bundle ≈ 90 kB gz.
- `AsNoTracking` on all read paths; projection queries for lists (audit log resolves names in a single query).
- Slot computation bounded to 35-day windows.

## 8. i18n

Hand-written EN/ES copy objects sharing one `AppCopy` interface (compile-time parity), `LanguageService` over signals, `localStorage` persistence + `navigator.language` autodetect, display maps for API enum values, `registerLocaleData(es)` for dates. Notifications are stored bilingual (TitleEn/TitleEs) so the client renders either language for historical items.

## 9. Testing — 74 tests

| Suite | Covers |
|---|---|
| Domain (36) | Appointment state machine (every legal/illegal transition), overlap math, reschedule notice/history, prescription sign/immutability, lockout, availability validation |
| Application (38) | Auth (rotation, replay, expiry, lockout E2E, role claim), slots (booked/cancelled/past/multi-block), booking (taken slot, RBAC by role, admin booking), listing visibility per role, clinical access matrix (admin 403, non-treating doctor 403, patient read-only), audit trail written + append-only guard |

Application tests run against **SQLite in-memory with real SQL semantics** (FKs, unique indexes, transactions) — not the EF in-memory provider. Browser verification: 19-step Playwright flow (doctor/patient/admin journeys, booking, RBAC redirects, i18n persistence, F5 session restore) — 0 console errors.

## 10. Honest trade-offs

- **Email = log-only** behind `IEmailSender`. Wiring SendGrid/ACS is config, not architecture.
- **Custom SCSS over Angular Material**: truer to the design mockup and a smaller bundle; Material's a11y and team-scale wins are acknowledged.
- **UTC everywhere** including display. Per-clinic timezones are the obvious next iteration and why all columns are `*Utc`.
- **SQLite for app tests**: rowversion differs from SQL Server (static default in tests); the booking race re-check is tested logically, the real rowversion is exercised in smoke tests against SQL Server.
- **Azure F1 cold start** (~30–60 s after idle): the login screen warns the user instead of looking frozen.

## 11. What I would build next

Per-clinic timezones · video consultation (WebRTC/ACS) · doctor availability self-service UI with exceptions (vacations) · PDF export of records/prescriptions (QuestPDF, as done in FinPulse) · SignalR for live dashboard updates · outbox pattern for notifications if the system grew distributed.
