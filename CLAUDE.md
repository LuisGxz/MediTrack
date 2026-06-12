# MediTrack — Telemedicina & gestión clínica

Proyecto flagship #2 del portfolio. Repo git propio dentro del workspace `C:\Emprendimiento\Portfolio`.

## Al iniciar sesión
1. Leer `docs/PHASES.md` (estado actual). NO releer fases ✅.
2. Para la fase activa, leer solo los "Files to read" listados.
3. Mockup de diseño: `../docs/portfolio-designs/02-meditrack.html` · Estándares: sección 2 de `../docs/PORTFOLIO_PROJECTS.md`.

## Stack real (no el nominal del doc maestro)
- **Backend:** .NET 9 Web API (SDK 9 instalado; pinear paquetes Microsoft a **9.0.x**, nunca 10.x). Clean Architecture con capa de servicios (sin MediatR). EF Core + SQL Server. Serilog, FluentValidation, ProblemDetails.
- **Frontend:** Angular 20 (`@angular/cli@20` — Node local 24.14 no soporta CLI más nuevo) standalone + signals + **Angular Material** con tema custom.
- **DB dev:** SQL Server 2022 local, Windows auth: `Server=localhost;Database=MediTrack;Trusted_Connection=True;TrustServerCertificate=True`. No usar Docker.
- **Auth:** JWT (15 min) + refresh rotativo (7 d) + lockout. RBAC `Patient`/`Doctor`/`Admin`. **Sin 2FA** (eso ya lo demuestra FinPulse; aquí el diferenciador es RBAC estricto + auditoría).
- **Deploy:** Azure App Service F1 + Azure SQL serverless (rg `meditrack-rg`) + GitHub Pages. Patrón y trampas documentadas en FinPulse (`../finpulse/docs/PHASES.md` sección entrega).

## Reglas del dominio (no negociables)
- **Admin NO accede a datos clínicos** (notas, diagnósticos, recetas) — 403. Gestiona usuarios, agenda y auditoría.
- **Todo acceso clínico se audita** en `AccessAuditLog` (append-only, sin update/delete).
- Recetas firmadas son inmutables. Transiciones de cita validadas server-side. Slots se calculan, nunca se persisten.

## Comandos
```bash
dotnet build backend/MediTrack.sln
dotnet test backend/MediTrack.sln
dotnet run --project backend/MediTrack.Api --urls http://localhost:5190   # migra + seed en Development
npm start --prefix frontend                                               # http://localhost:4200
ng build                                                                  # desde frontend/
```
Demo: `doctor@meditrack.dev` · `patient@meditrack.dev` · `admin@meditrack.dev` / `Demo1234!`

## Convenciones
- TS estricto, sin `any`. Estados loading/empty/error en toda vista.
- **Errores de formulario siempre legibles**: parsear ProblemDetails con `core/api-error.ts` (`apiErrorMessages`) y listar los mensajes por campo en el formulario — nunca un fallback genérico si el server explicó el porqué. Inputs con min/max espejando las reglas del server.
- **i18n EN/ES a mano** (objetos tipados, patrón FinPulse `core/i18n.ts`); toggle en TODAS las pantallas; nunca traducción automática.
- Paginación server-side `{items,page,pageSize,total}` en listados.
- Tests del dominio crítico: slots/solapes, estados de cita, RBAC, auditoría, firma de recetas.
- Reutilizar patrones de FinPulse (auth, interceptor, deploy) en vez de reinventar — leer el archivo de referencia indicado en cada fase.
- Evitar `cd X && <comando de escritura>` (fuerza prompt de permisos): usar rutas absolutas / `--project` / `git -C`.
- Al terminar cada fase: actualizar `docs/PHASES.md` (tabla + log) y `/compact`.

## Referencias
- `docs/REQUIREMENTS.md` — funcionales, modelo de datos, API, matriz RBAC.
- `docs/PROJECT_MAP.md` — estructura y dependencias.
- `docs/PHASES.md` — plan de 7 fases y estado.
