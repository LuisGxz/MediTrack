# MediTrack — Project Map

> Estructura objetivo. Se va materializando por fases (ver PHASES.md). Consultar ANTES de explorar directorios.

## Estructura

```
meditrack/
├── CLAUDE.md
├── README.md                          (F7)
├── docs/
│   ├── REQUIREMENTS.md                ← funcionales, modelo de datos, API, RBAC
│   ├── PHASES.md                      ← estado de fases (fuente de verdad de avance)
│   ├── PROJECT_MAP.md                 ← este archivo
│   ├── TECHNICAL.md                   (F7) deep-dive para entrevistadores
│   └── screenshots/                   (F7)
├── .github/workflows/                 (F7) ci.yml + deploy-pages.yml
├── backend/
│   ├── MediTrack.sln
│   ├── MediTrack.Domain/              (F1) entidades, enums, excepciones de dominio
│   │   ├── Entities/                  User, RefreshToken, DoctorProfile, PatientProfile,
│   │   │                              DoctorAvailability, Appointment, MedicalRecordEntry,
│   │   │                              Prescription(+Item), Notification, AccessAuditLog
│   │   └── Enums/                     UserRole, AppointmentStatus, PrescriptionStatus, AuditAction
│   ├── MediTrack.Application/         (F2-F4) servicios por feature + DTOs + FluentValidation
│   │   ├── Auth/  Doctors/  Appointments/  Patients/
│   │   ├── Records/  Prescriptions/  Notifications/  Dashboard/  Audit/
│   │   └── Common/                    interfaces (IAuditWriter, IEmailSender, IClock), PagedResult<T>
│   ├── MediTrack.Infrastructure/      (F1-F4)
│   │   ├── Persistence/               MediTrackDbContext, Configurations/, Migrations/
│   │   ├── Auth/                      JwtTokenService
│   │   ├── Audit/                     AuditWriter (append-only)
│   │   ├── Notifications/             ReminderBackgroundService, DevEmailSender
│   │   └── Seed/                      DemoDataSeeder
│   ├── MediTrack.Api/                 (F2-F4) controllers delgados, Program.cs, middleware
│   └── tests/
│       ├── MediTrack.Domain.Tests/      (F1) máquina de estados
│       └── MediTrack.Application.Tests/ (F2-F4) auth, slots/solapes, RBAC, auditoría, firma
└── frontend/                          (F5-F7) Angular 20 standalone + signals + Material
    └── src/app/
        ├── core/                      i18n.ts, language.service.ts, api-client, auth (interceptor JWT+refresh, guards por rol)
        ├── layout/                    shell (sidebar por rol, lang toggle, campana notificaciones)
        ├── shared/                    lang-toggle, status-badge, paginator, empty/error states
        └── features/
            ├── auth/                  login, registro de paciente
            ├── dashboard/             doctor (KPIs+timeline) · patient · admin
            ├── calendar/              grilla semanal L–V por médico
            ├── appointments/          booking 3 pasos, mis citas, reprogramar/cancelar
            ├── patients/              búsqueda paginada, ficha con tabs (datos/historia/recetas)
            ├── records/               consulta + vitals (crear/ver)
            ├── prescriptions/         crear, firmar, listar
            ├── admin/                 médicos+disponibilidad, auditoría
            ├── notifications/         campana
            └── about/                 (F7) pública bilingüe
```

## Archivos clave (prioridad de lectura)

| Archivo | Propósito | Tamaño est. | Leer cuando |
|---|---|---|---|
| docs/PHASES.md | Estado y plan | ~3k tokens | SIEMPRE al iniciar sesión |
| docs/REQUIREMENTS.md | Contrato funcional/datos/API | ~5k | Al implementar la fase que lo cite |
| Domain/Entities/Appointment.cs | Máquina de estados | ~1k | F3+ |
| Application/Appointments/SlotCalculator.cs | Lógica de slots | ~1k | F3, F6 (calendario) |
| Infrastructure/Audit/AuditWriter.cs | Cross-cutting auditoría | ~0.5k | F4 |
| frontend/src/app/core/i18n.ts | Todo el copy EN/ES | ~4k | F5+ (crece por feature) |
| Api/Program.cs | DI, auth, políticas | ~1.5k | Al añadir servicios |

## Dependencias entre módulos

```
Domain ← Application ← Api
   ↖ Infrastructure ↗
Auth → (todo lo demás)
Doctors/Availability → Slots → Appointments → Records → Prescriptions
Appointments → Notifications/Reminders · Records/Prescriptions → AuditLog
Dashboards → Appointments + Records + Prescriptions (solo lectura)
Frontend core (i18n/auth) → todas las features
```

## Integraciones externas

- SQL Server local (dev, Windows auth) → Azure SQL serverless (prod).
- Azure App Service F1 (API) + GitHub Pages (frontend, `window.MEDITRACK_API_BASE`).
- Email: ninguna real — `IEmailSender` con implementación dev (log). Asunción documentada.
- GitHub Actions: CI (build+test back, build front) + deploy Pages.
