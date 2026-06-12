# MediTrack — Requerimientos y Arquitectura

> Plataforma de telemedicina y gestión clínica: agenda de citas, historia clínica electrónica, recetas, paneles por rol. Proyecto flagship #2 del portfolio.
> Stack: Angular 20 (standalone + signals) + Angular Material · .NET 9 Web API (Clean Architecture) · SQL Server · JWT + RBAC estricto + auditoría de acceso.
> Diseño: mockup `../../docs/portfolio-designs/02-meditrack.html` — clínica moderna, blancos limpios, azul #2563EB + verde salud, Inter, accesibilidad AA.

---

## 1. Requerimientos funcionales

### RF-01 Autenticación y RBAC
- Registro de **pacientes** self-service (email + contraseña, PasswordHasher de ASP.NET Identity). Médicos y admin se crean por seed/panel admin.
- Login → access token JWT (15 min) + refresh token rotativo (7 días, persistido, revocable). Lockout tras 5 intentos fallidos.
- Roles: `Patient`, `Doctor`, `Admin` (recepción/administración). **RBAC estricto server-side**:

| Recurso | Patient | Doctor | Admin |
|---|---|---|---|
| Sus propios datos/citas | ✅ | ✅ | ✅ |
| Citas (todas) | — | solo las suyas | ✅ gestiona |
| Historia clínica | solo la propia (lectura) | de pacientes que atiende (lectura/escritura) | ❌ sin acceso clínico |
| Recetas | propias (lectura) | crea/firma las suyas | ❌ |
| Pacientes (búsqueda/CRUD demográfico) | — | búsqueda de sus pacientes | ✅ |
| Médicos y disponibilidad | lectura (para reservar) | la propia | ✅ CRUD |
| Log de auditoría | — | — | ✅ lectura |

- Regla clave del dominio: **Admin gestiona la operación pero NO ve notas clínicas** (separación administrativo/clínico — el diferenciador RBAC del proyecto).

### RF-02 Auditoría de acceso a historias (inmutable)
- Toda lectura o escritura de historia clínica / receta registra: quién (UserId+rol), qué acción (`RecordViewed`, `RecordCreated`, `PrescriptionSigned`, …), sobre qué paciente/recurso, cuándo (UTC) e IP.
- Tabla append-only (sin UPDATE/DELETE desde la app). Pantalla de consulta para Admin con filtros (usuario, paciente, acción, rango de fechas) y paginación.

### RF-03 Médicos y disponibilidad
- Perfil de médico: especialidad, número de licencia, bio, duración de slot (p. ej. 30 min).
- Disponibilidad semanal recurrente por médico (día de semana + hora inicio/fin, múltiples bloques).
- Los slots libres se calculan: disponibilidad − citas existentes no canceladas (nunca se persisten slots).

### RF-04 Citas
- Paciente reserva en 3 pasos: especialidad/médico → fecha y slot libre → motivo + confirmación. La cita nace `Pending`.
- Estados: `Pending → Confirmed → Completed` · `Cancelled` (por paciente, médico o admin, con motivo) · `NoShow` (marca el médico/admin). Transiciones validadas (máquina de estados simple).
- Reprogramación: paciente o admin mueven la cita a otro slot libre (hasta 2 h antes); guarda referencia a la fecha original.
- Reglas server-side: sin solapes por médico (validado en BD dentro de transacción), sin citas en pasado, slot dentro de la disponibilidad.
- Confirmación: médico o admin confirman citas `Pending`.

### RF-05 Historia clínica
- Entrada de consulta por paciente: título, notas, diagnóstico, signos vitales (PA sistólica/diastólica, pulso, peso, SpO₂), médico y especialidad, fecha. Ligada opcionalmente a la cita que la originó.
- Ficha de paciente (vista médico): demografía + alergias + tipo de sangre, tabs Historia / Recetas, sidebar con últimos vitales y medicación activa (del mockup).
- El paciente ve su propia historia en modo lectura.

### RF-06 Recetas
- Receta ligada a una consulta: N ítems (medicamento, dosis, frecuencia, duración, instrucciones). Estados `Draft → Signed` (firmar = inmutable + auditoría `PrescriptionSigned`).
- Contador "recetas por firmar" en el dashboard del médico (del mockup).

### RF-07 Búsqueda de pacientes
- Listado paginado **server-side** (page/pageSize/total) con búsqueda por nombre/código y filtros (estado, médico). Para Doctor: solo pacientes con cita con él.

### RF-08 Notificaciones y recordatorios
- Notificaciones in-app (campana): cita confirmada/cancelada/reprogramada, receta firmada, recordatorio 24 h antes.
- Recordatorios generados por un `BackgroundService` que escanea citas próximas. Email vía abstracción `IEmailSender` (implementación dev = log/archivo; demo no envía email real — *asunción documentada*).

### RF-09 Dashboards
- **Médico** (pantalla 1 del mockup): KPIs (citas hoy con desglose por estado, pacientes de la semana, recetas por firmar) + timeline de agenda del día.
- **Paciente**: próxima cita, citas recientes, recetas activas, botón reservar.
- **Admin**: citas del día (todas), pendientes de confirmar, registro de auditoría reciente, gestión de médicos.
- **Calendario semanal** (pantalla 3 del mockup): grilla horaria L–V por médico con estados por color.

### RF-10 Estándares de entrega (sección 2 del doc maestro)
- App **bilingüe EN/ES** completa: `LanguageService` con signals, objetos de copy tipados a mano, toggle en header, `localStorage` + `navigator.language`, `registerLocaleData(es)`. Referencia: `finpulse/frontend/src/app/core/i18n.ts`.
- Página pública `/about` bilingüe con resumen técnico, credenciales demo y links a código/demo. Referencia: `finpulse/.../features/about/`.
- `docs/TECHNICAL.md` deep-dive, README con capturas, CI (lint+build+test), seed realista, deploy Azure + GitHub Pages.

---

## 2. Modelo de datos (SQL Server)

```
User              (Id PK, Email UQ, PasswordHash, FullName, Role [Patient|Doctor|Admin],
                   FailedLoginCount, LockoutEndUtc?, CreatedAtUtc)
RefreshToken      (Id PK, UserId FK, TokenHash UQ, ExpiresAtUtc, RevokedAtUtc?, ReplacedByTokenHash?, CreatedAtUtc)
DoctorProfile     (Id PK, UserId FK UQ, Specialty, LicenseNumber, Bio, SlotMinutes int, IsActive)
PatientProfile    (Id PK, UserId FK UQ, PatientCode UQ ['PT-#####'], DateOfBirth, BloodType?,
                   AllergiesNote?, Phone?, IsActive)
DoctorAvailability(Id PK, DoctorProfileId FK, DayOfWeek tinyint, StartTime time, EndTime time)
                   -- UQ(DoctorProfileId, DayOfWeek, StartTime)
Appointment       (Id PK, PatientProfileId FK, DoctorProfileId FK, ScheduledStartUtc, DurationMinutes,
                   Status [Pending|Confirmed|Completed|Cancelled|NoShow], Reason, CancellationReason?,
                   RescheduledFromUtc?, CreatedAtUtc, rowversion)
                   -- INDEX (DoctorProfileId, ScheduledStartUtc); INDEX (PatientProfileId, ScheduledStartUtc DESC)
                   -- solape: UQ filtrado no basta → validación en tx serializable por médico
MedicalRecordEntry(Id PK, PatientProfileId FK, DoctorProfileId FK, AppointmentId FK?, Title, Notes,
                   Diagnosis?, BpSystolic?, BpDiastolic?, HeartRate?, WeightKg?, SpO2?, OccurredAtUtc, CreatedAtUtc)
                   -- INDEX (PatientProfileId, OccurredAtUtc DESC)
Prescription      (Id PK, MedicalRecordEntryId FK, PatientProfileId FK, DoctorProfileId FK,
                   Status [Draft|Signed], SignedAtUtc?, CreatedAtUtc)
PrescriptionItem  (Id PK, PrescriptionId FK, DrugName, Dose, Frequency, DurationDays?, Instructions?)
Notification      (Id PK, UserId FK, Type, TitleEn, TitleEs, BodyEn, BodyEs, IsRead, RelatedAppointmentId?, CreatedAtUtc)
AccessAuditLog    (Id PK bigint, UserId FK, UserRole, Action, ResourceType, ResourceId, PatientProfileId?,
                   IpAddress, OccurredAtUtc)  -- append-only; INDEX (PatientProfileId, OccurredAtUtc DESC)
```

Notas:
- Citas y vitals en unidades del mockup (lb se convierte en UI; BD guarda kg).
- Recordatorios: columna `ReminderSentAtUtc?` en Appointment para idempotencia del background service.
- Seed: 4 médicos (Cardiología, Neurología, Medicina general, Pediatría) con disponibilidad L–V, ~25 pacientes con nombres realistas (los del mockup incluidos: Maria Reyes PT-20831, James Carter…), ~120 citas (pasadas Completed con consulta+receta, semana actual mixta, futuras), notificaciones y auditoría coherentes. Demo: `doctor@meditrack.dev`, `patient@meditrack.dev`, `admin@meditrack.dev` / `Demo1234!`.

---

## 3. API (prefijo `/api/v1`, DTOs + FluentValidation, ProblemDetails, paginación `{items,page,pageSize,total}`)

| Método | Ruta | Rol | Descripción |
|---|---|---|---|
| POST | /auth/register | público | Registro de paciente |
| POST | /auth/login · /auth/refresh · /auth/logout | público/auth | Tokens (refresh rotativo) |
| GET | /me | auth | Perfil + rol |
| GET | /doctors · /doctors/{id} | auth | Listado con especialidad (para reservar) |
| GET | /doctors/{id}/slots?from&to | auth | Slots libres calculados |
| GET/PUT | /doctors/{id}/availability | Doctor(propio)/Admin | Disponibilidad semanal |
| POST | /appointments | Patient/Admin | Reservar (nace Pending) |
| GET | /appointments?from&to&status&doctorId&page | por rol | Mis citas / agenda del médico / todas (admin) |
| PATCH | /appointments/{id}/confirm·cancel·complete·no-show | Doctor/Admin (cancel: también Patient propio) | Transiciones de estado |
| PATCH | /appointments/{id}/reschedule | Patient(propia)/Admin | Mover a slot libre (≥2 h antes) |
| GET | /patients?search&page&pageSize | Doctor(suyos)/Admin | Búsqueda paginada server-side |
| GET | /patients/{id} | Doctor/Admin(sin clínica)/Patient(propio) | Ficha demográfica |
| GET/POST | /patients/{id}/records | Doctor (Patient propio: GET) | Historia clínica — **auditado** |
| GET/POST | /patients/{id}/prescriptions | Doctor (Patient propio: GET) | Recetas — **auditado** |
| PATCH | /prescriptions/{id}/sign | Doctor propio | Firmar (inmutable) — **auditado** |
| GET | /dashboard/doctor · /dashboard/patient · /dashboard/admin | rol respectivo | KPIs + agenda |
| GET/PATCH | /notifications · /notifications/{id}/read | auth | Campana in-app |
| GET | /audit?userId&patientId&action&from&to&page | Admin | Log de auditoría |
| GET/POST/PATCH | /admin/doctors · /admin/patients | Admin | Gestión de usuarios |

---

## 4. Arquitectura

- **Backend** `backend/` — Clean Architecture igual que FinPulse: `MediTrack.Domain` (entidades, enums, reglas), `MediTrack.Application` (servicios por feature, DTOs, validadores, interfaces), `MediTrack.Infrastructure` (EF Core, repos, auditoría, email, background service), `MediTrack.Api` (controllers delgados, auth, middleware ProblemDetails, Serilog, rate limiting en /auth). Capa de **servicios** (sin MediatR — el doc maestro pide service layer; FinPulse ya muestra el otro estilo).
- **Auditoría** como cross-cutting: `IAuditWriter` invocado por los servicios clínicos (explícito > interceptor mágico, y es lo que se cuenta en TECHNICAL.md).
- **Frontend** `frontend/` — Angular 20 standalone + signals + **Angular Material** (tema custom con tokens del mockup), feature folders (`core/`, `features/{auth,dashboard,appointments,calendar,patients,records,prescriptions,admin,about}`, `layout/`, `shared/`), lazy loading por ruta, interceptor JWT + refresh, guards por rol.
- **Tests**: xUnit en dominio crítico — slots/solapes, máquina de estados de cita, RBAC de historia clínica, firma de recetas, auditoría. Frontend: specs de servicios clave.
- **Deploy**: Azure App Service F1 + Azure SQL serverless (patrón FinPulse, rg propio `meditrack-rg`) + frontend en GitHub Pages con `window.MEDITRACK_API_BASE`.

## 5. Plan de fases

Ver `PHASES.md`.
