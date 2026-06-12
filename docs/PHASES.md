# MediTrack — Estado de fases

> Leer este archivo al iniciar sesión de trabajo. Detalle en REQUIREMENTS.md. Mockup: `../../docs/portfolio-designs/02-meditrack.html`.

| Fase | Alcance | Estado |
|------|---------|--------|
| F1 | Fundaciones backend (solución, Domain, EF Core, migración, seed catálogos) | ✅ |
| F2 | Auth + RBAC (JWT + refresh rotativo + lockout + roles + auditoría base) | ✅ |
| F3 | Núcleo clínico: médicos, disponibilidad, slots, citas (máquina de estados) | ✅ |
| F4 | Historia clínica + recetas + notificaciones + dashboards + seed completo | ✅ |
| F5 | Frontend base (scaffold, design system, i18n EN/ES, auth UI, shell) | ✅ |
| F6 | Frontend features (dashboards, calendario, ficha, booking, admin) + E2E | ✅ 19/19 Playwright, 0 errores consola |
| F7 | Pulido y entrega (about, README, TECHNICAL, CI, deploy Azure+Pages, card) | ✅ DEMO FULL EN VIVO |

---

## Phase 1: Fundaciones backend ⬜
**Goal**: Solución .NET 9 con Domain completo, EF Core mapeado a SQL Server local y migración inicial aplicable.
**Depends on**: —
**Files to read**: `docs/REQUIREMENTS.md` §2,§4 · referencia de estilo: `../finpulse/backend/FinPulse.Domain/` (entidades) y `FinPulse.Infrastructure/Persistence/` (DbContext/configs)
**Files to create**: `backend/MediTrack.sln`, `backend/MediTrack.{Domain,Application,Infrastructure,Api}/*.csproj`, entidades + enums en Domain, `MediTrackDbContext` + configurations + migración `InitialCreate`, `backend/tests/MediTrack.Domain.Tests/`, `.gitignore`, `.editorconfig`
**Files to modify**: —
**Estimated tokens**: ~6,000 (read) + ~18,000 (write)
**Model recommendation**: Sonnet
**Acceptance criteria**:
- [ ] `dotnet build` y `dotnet test` verdes; paquetes Microsoft pineados a 9.0.x
- [ ] Migración aplica contra SQL Server local (Windows auth) y crea todas las tablas/índices de REQUIREMENTS §2
- [ ] AccessAuditLog sin SaveChanges de update/delete posible desde la app (entidad append-only)
- [ ] Tests de dominio: transiciones válidas/inválidas de AppointmentStatus

**Completion notes**: Solución de 5 proyectos (Domain/Application/Infrastructure/Api/Domain.Tests), paquetes EF 9.0.15. Domain con máquina de estados de Appointment (ctor de dominio + ctor privado EF), Prescription inmutable tras Sign, lockout en User, AccessAuditLog init-only + guard en `SaveChangesAsync` que rechaza Modified/Deleted. 36 tests verdes. Migración `InitialCreate` aplicada a SQL local (12 tablas). `IAppDbContext`+`IClock`+`PagedResult` en Application. Api mínima con `/health` y DbContext registrado.

## Phase 2: Auth + RBAC ⬜
**Goal**: Registro/login/refresh/logout con lockout, roles en JWT y políticas de autorización por rol listas para los endpoints clínicos.
**Depends on**: F1 (entidades User/RefreshToken, DbContext)
**Files to read**: `docs/REQUIREMENTS.md` §RF-01,§3(auth) · referencia: `../finpulse/backend/FinPulse.Application/Features/Auth/` y `FinPulse.Api/Controllers/AuthController.cs` (mismo patrón sin 2FA)
**Files to create**: `Application/Auth/` (AuthService, DTOs, validadores), `Infrastructure/Auth/` (JwtTokenService, PasswordHasher), `Api/Controllers/{Auth,Me}Controller.cs`, middleware ProblemDetails, Serilog, rate limiting /auth, políticas RBAC (`RequireDoctor`, etc.), `tests/MediTrack.Application.Tests/Auth/`
**Files to modify**: `Api/Program.cs`
**Estimated tokens**: ~8,000 (read) + ~15,000 (write)
**Model recommendation**: Sonnet (patrón ya probado en FinPulse; escalar a Opus solo si el RBAC se complica)
**Acceptance criteria**:
- [ ] Register(paciente)/login/refresh rotativo/logout funcionando; lockout a los 5 fallos
- [ ] JWT incluye rol; políticas Patient/Doctor/Admin aplicadas y testeadas (403 correctos)
- [ ] Errores como ProblemDetails; rate limiting en /auth; tests verdes

**Completion notes**:

## Phase 3: Núcleo clínico — agenda y citas ⬜
**Goal**: Médicos con disponibilidad, cálculo de slots libres y ciclo de vida completo de citas con reglas server-side.
**Depends on**: F2 (auth + políticas)
**Files to read**: `docs/REQUIREMENTS.md` §RF-03,RF-04,§3(doctors/appointments)
**Files to create**: `Application/{Doctors,Appointments}/` (servicios, DTOs, validadores, SlotCalculator), `Api/Controllers/{Doctors,Appointments}Controller.cs`, `Infrastructure/` repos necesarios, `tests/.../Appointments/` (slots, solapes, estados, reschedule)
**Files to modify**: `Program.cs` (DI)
**Estimated tokens**: ~6,000 (read) + ~18,000 (write)
**Model recommendation**: Sonnet
**Acceptance criteria**:
- [ ] GET slots excluye citas existentes y respeta disponibilidad/duración del médico
- [ ] Reserva valida solape en transacción (test concurrente o de doble reserva), no-pasado, slot válido
- [ ] Transiciones confirm/cancel/complete/no-show/reschedule con RBAC por rol y motivos
- [ ] Paginación server-side en listado de citas; tests del dominio crítico verdes

**Completion notes**:

## Phase 4: Historia clínica, recetas, notificaciones, dashboards, seed ⬜
**Goal**: API completa: registros clínicos auditados, recetas con firma, campana de notificaciones + recordatorios, dashboards por rol y seed demo realista.
**Depends on**: F3 (citas, pacientes)
**Files to read**: `docs/REQUIREMENTS.md` §RF-02,RF-05→RF-09,§2(seed),§3
**Files to create**: `Application/{Records,Prescriptions,Patients,Notifications,Dashboard,Audit}/`, `Infrastructure/Audit/AuditWriter.cs`, `Infrastructure/Notifications/{ReminderBackgroundService,DevEmailSender}.cs`, controllers correspondientes, `Infrastructure/Seed/DemoDataSeeder.cs`, tests (auditoría, firma, RBAC admin-sin-clínica)
**Files to modify**: `Program.cs`
**Estimated tokens**: ~7,000 (read) + ~22,000 (write)
**Model recommendation**: Sonnet
**Acceptance criteria**:
- [ ] Toda lectura/escritura clínica escribe AccessAuditLog (test); Admin recibe 403 en endpoints clínicos
- [ ] Receta Draft→Signed inmutable tras firma; búsqueda de pacientes paginada con filtros
- [ ] Recordatorio 24 h idempotente (ReminderSentAtUtc); notificaciones in-app por eventos de cita
- [ ] Seed completo (4 médicos, ~25 pacientes, ~120 citas, historias/recetas coherentes); smoke E2E con curl contra SQL local
- [ ] Suite de tests verde (objetivo ≥40 tests)

**Completion notes**:

## Phase 5: Frontend base ⬜
**Goal**: Angular 20 + Material con el sistema de diseño del mockup, i18n EN/ES completo, auth funcionando y shell navegable por rol.
**Depends on**: F4 (API estable)
**Files to read**: `../../docs/portfolio-designs/02-meditrack.html` (tokens/estética) · referencia i18n/auth: `../finpulse/frontend/src/app/core/{i18n.ts,language.service.ts,auth/*}` y `shared/lang-toggle.component.ts`
**Files to create**: `frontend/` (ng new con @angular/cli@20), tema Material custom (azul #2563EB/verde salud/Inter, paper #FBFCFE), `core/` (i18n, LanguageService, ApiClient, interceptor JWT+refresh, guards por rol), `features/auth/` (login/registro bilingües), `layout/` (shell con sidebar por rol, lang toggle, campana)
**Files to modify**: —
**Estimated tokens**: ~10,000 (read) + ~20,000 (write)
**Model recommendation**: Sonnet
**Acceptance criteria**:
- [ ] `ng build` verde, TS estricto, lazy routes; login/registro contra el API real con refresh y persistencia (F5)
- [ ] Toggle EN|ES en header (login incluido), persistido + autodetección; copy tipado a mano
- [ ] Shell con navegación según rol (paciente/médico/admin) y guards funcionando

**Completion notes**:

## Phase 6: Frontend features + verificación E2E ⬜
**Goal**: Todas las pantallas del producto (las 3 del mockup + paciente/admin) integradas al API y verificadas en navegador real.
**Depends on**: F5
**Files to read**: `docs/PROJECT_MAP.md` (rutas), mockup (detalle visual por pantalla)
**Files to create**: `features/dashboard/` (médico: KPIs+timeline; paciente; admin), `features/calendar/` (grilla semanal L–V con estados por color), `features/patients/` (búsqueda paginada + ficha con tabs y sidebar vitals/medicación), `features/records|prescriptions/` (consulta, receta, firmar), `features/appointments/` (booking 3 pasos, reprogramar/cancelar), `features/admin/` (médicos, disponibilidad, auditoría), `features/notifications/`
**Files to modify**: `app.routes.ts`, layout
**Estimated tokens**: ~8,000 (read) + ~30,000 (write)
**Model recommendation**: Sonnet; **Opus si la verificación E2E destapa bugs de integración que Sonnet no resuelva al primer intento**
**Acceptance criteria**:
- [ ] Flujo paciente completo en navegador (Playwright): registro → reservar en 3 pasos → ver cita → cancelar
- [ ] Flujo médico: dashboard con KPIs reales → confirmar cita → crear consulta con vitals → crear y firmar receta
- [ ] Flujo admin: búsqueda paginada de pacientes → auditoría muestra los accesos del flujo médico → 403 visual si admin intenta ver historia
- [ ] Estados loading/empty/error en toda vista; badges de estado con colores del mockup; 0 errores de consola

**Completion notes**:

## Phase 7: Pulido y entrega ⬜
**Goal**: Demo full en vivo + documentación de entrevista + card en el portfolio.
**Depends on**: F6
**Files to read**: `../finpulse/docs/TECHNICAL.md` (formato), `../finpulse/.github/workflows/` (CI/Pages), `../website/src/data/site.ts`, memoria de deploy Azure (trampas: tar.exe para zip, providers, centralus)
**Files to create**: `features/about/` (página pública bilingüe con credenciales demo), `README.md` con capturas en `docs/screenshots/`, `docs/TECHNICAL.md`, `.github/workflows/{ci.yml,deploy-pages.yml}`
**Files to modify**: `../website/src/data/site.ts` (card MediTrack), `../CLAUDE.md` (estado), `docs/PHASES.md`
**Estimated tokens**: ~12,000 (read) + ~15,000 (write)
**Model recommendation**: Sonnet (deploy mecánico, patrón FinPulse) · revisión final pre-producción con **Opus** (checklist de seguridad: RBAC, auditoría, secretos)
**Acceptance criteria**:
- [ ] Repo `LuisGxz/MediTrack` con CI verde; frontend en Pages; API en Azure (rg `meditrack-rg`, F1 + SQL serverless) con seed
- [ ] E2E verificado EN PRODUCCIÓN (login demo → dashboard → reservar cita real)
- [ ] `/about` pública bilingüe; README + TECHNICAL.md completos; card en el portfolio con live/source
- [ ] CLAUDE.md del workspace actualizado (MediTrack ✅, siguiente: FleetGo)

**Completion notes**:

---

## Log
- 2026-06-12 · Repo creado. Requerimientos, modelo de datos, API y plan de 7 fases definidos (project-init).
- 2026-06-12 · F5+F6 ✅ Angular 20 (signals, lazy routes, zoneless-ready) con design system SCSS propio fiel al mockup (decisión: Material sustituido — documentado en /about). Core: i18n EN/ES tipado a mano, AuthService con refresh rotativo, interceptor 401-retry, guards por rol con `withComponentInputBinding`. Features: dashboards por rol (timeline del médico del mockup), citas con acciones por rol + modal de cancelación, booking 3 pasos con slots reales, calendario semanal L–V, búsqueda paginada de pacientes (debounce), ficha con tabs + vitals sidebar + formularios de consulta/receta + firma, auditoría con filtros, campana de notificaciones, /about público bilingüe. **Verificación Playwright: 19/19 PASS, 0 errores de consola** (flujos doctor/paciente/admin completos, RBAC visual, i18n y sesión persistentes). Fixes: CORS 4200, rate limit /auth 10→30/min (cada reload de SPA refresca token), withComponentInputBinding faltante.
- 2026-06-12 · F1 ✅ Solución .NET 9 + Domain completo + EF Core + migración InitialCreate aplicada a SQL local + 36 tests de dominio.
- 2026-06-12 · F2 ✅ AuthService (register paciente con PT-code, login con lockout, refresh rotativo, logout idempotente), JwtTokenService+PasswordHasher (Identity PBKDF2), ProblemDetails global, Serilog, rate limiting /auth, CORS. Controllers Auth+Me. 10 tests Application (SQLite in-memory) + smoke E2E real contra SQL local (200/401 correctos). 46 tests totales.
- 2026-06-12 · F3 ✅ DoctorService (listado, disponibilidad semanal con validación de solapes, slots calculados), SlotCalculator puro, AppointmentService (book con doble verificación en transacción, confirm/complete/cancel/no-show/reschedule con RBAC por Actor, listado paginado por rol). ActorResolver en Api. Controllers Doctors+Appointments. 20 tests nuevos (66 total). Nota: RowVersion con default estático en SQLite (tests).
- 2026-06-12 · F4 ✅ RecordService+PrescriptionService auditados vía IAuditWriter (regla clave: Admin 403 en datos clínicos, doctor solo pacientes que trata, paciente solo lectura propia), PatientService paginado, NotificationService (eventos de cita EN/ES), DashboardService por rol, AuditQueryService (admin), ReminderBackgroundService idempotente (15 min, ventana 24 h) + DevEmailSender, DemoDataSeeder determinista (4 médicos, 24 pacientes, ~175 citas, historias/recetas/auditoría coherentes). 8 tests críticos nuevos (74 total). Smoke E2E completo contra SQL local: dashboards con KPIs, búsqueda, historia, 403 de admin y de doctor-en-auditoría, slots, notificaciones.

## Post-entrega
- 2026-06-12 · Fix UX (feedback del usuario): los 400 de validación mostraban el fallback genérico. Nuevo `core/api-error.ts` (`apiErrorMessages`: aplana `errors` por campo del ProblemDetails) aplicado en consulta/receta/registro/login/booking/cancelación + min/max en inputs de vitals. Verificado en navegador: los 3 mensajes de vitals inválidos se listan en el modal y este queda abierto. Estándar añadido a la sección 2 del doc maestro.

## ✅ Entrega completada (2026-06-12) — DEMO FULL EN VIVO
- Repo: https://github.com/LuisGxz/MediTrack (CI verde: backend build+74 tests, frontend build).
- Frontend: GitHub Pages — https://luisgxz.github.io/MediTrack/about (deploy-pages.yml inyecta `window.MEDITRACK_API_BASE`; SPA fallback 404.html; el status 404 en rutas profundas es normal en Pages).
- **Backend: Azure** — https://meditrack-api-luisgxz.azurewebsites.net (App Service F1 Linux `meditrack-api-luisgxz` + Azure SQL serverless tier gratuito `meditrack-db-luisgxz/MediTrack`, rg `meditrack-rg`, centralus). Migraciones+seed al arrancar (`SeedDemoData=true`). Secretos en app settings; copia local en `meditrack/.azure-secrets.local` (gitignored).
- E2E verificado EN PRODUCCIÓN: /about live → login doctor → dashboard con KPIs → tabla de pacientes (19 filas) desde Pages contra Azure.
- E2E local Playwright: 19/19 PASS, 0 errores de consola (flujos doctor/paciente/admin, booking 3 pasos, RBAC visual, i18n, F5-sesión).
- Card MediTrack en `website/src/data/site.ts` (pusheado, Pages del portfolio rebuilding).
- ⚠️ Cold start F1 + SQL serverless: primera carga ~30-60 s (el login lo avisa).

## Cómo correr (dev)
- DB: SQL Server local, Windows auth (`Server=localhost;Database=MediTrack;Trusted_Connection=True;TrustServerCertificate=True`).
- Demo: doctor@meditrack.dev · patient@meditrack.dev · admin@meditrack.dev / `Demo1234!`
