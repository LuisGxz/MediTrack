import { Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { LanguageService } from '../../core/language.service';
import { LangToggleComponent } from '../../shared/lang-toggle.component';

interface AboutCopy {
  title: string; lede: string; demoBtn: string; sourceBtn: string;
  scopeTitle: string; scope: string[];
  stackTitle: string;
  archTitle: string; arch: string;
  patternsTitle: string; patternCols: [string, string, string];
  patterns: Array<[string, string, string]>;
  securityTitle: string; security: string[];
  rbacTitle: string; rbacIntro: string;
  rbacCols: [string, string, string, string];
  rbacRows: Array<[string, string, string, string]>;
  testingTitle: string; testing: string[];
  tradeoffsTitle: string; tradeoffs: string[];
  credsTitle: string; credsNote: string;
  backHome: string;
}

const EN_COPY: AboutCopy = {
  title: 'About this project',
  lede: 'MediTrack is a clinic management & telemedicine platform built as a portfolio flagship: appointment scheduling with computed free slots, electronic medical records, prescriptions with digital signing, and a full access-audit trail — with strict role separation at its core.',
  demoBtn: 'Open the demo', sourceBtn: 'View source on GitHub',
  scopeTitle: 'Scope',
  scope: [
    'Appointment lifecycle: Pending → Confirmed → Completed, plus Cancelled / No-show, with server-side state machine and 2-hour reschedule notice.',
    'Free slots computed from weekly availability minus active appointments — never persisted, no stale data.',
    'Electronic medical records with vitals; prescriptions are Draft until signed, then immutable.',
    'Append-only audit log of every clinical data access (who, what, whose record, when, from where).',
    'Role dashboards: doctor (day timeline + KPIs), patient (next appointment), admin (operations).',
    'In-app notifications and a 24h-reminder background service (idempotent).'
  ],
  stackTitle: 'Stack',
  archTitle: 'Architecture',
  arch: 'Clean Architecture in .NET 9: Domain (entities with behavior — the appointment state machine and prescription immutability live in the entities, not in services), Application (feature services + DTOs + FluentValidation), Infrastructure (EF Core, audit writer, background services, seeding) and a thin API layer. Angular 20 standalone with signals, lazy routes, a typed bilingual copy system, and a JWT interceptor with transparent refresh-retry.',
  patternsTitle: 'Design patterns',
  patternCols: ['Pattern', 'Where', 'Why'],
  patterns: [
    ['Rich domain model', 'Appointment, Prescription entities', 'Invalid state transitions are impossible to express; tested in isolation'],
    ['State machine', 'Appointment.Confirm/Cancel/…', 'Each transition validates its preconditions and throws domain exceptions'],
    ['Cross-cutting audit', 'IAuditWriter, called by clinical services', 'Explicit calls (not interceptor magic) make the trail visible in code review'],
    ['Computed projection', 'SlotCalculator', 'Free slots derive from availability + bookings; no slot table to corrupt'],
    ['Actor pattern', 'Actor record resolved per request', 'Every service method receives who is asking and applies RBAC itself'],
    ['Rotating refresh tokens', 'AuthService + RefreshToken entity', 'Replay of an old token fails; sessions are revocable server-side']
  ],
  securityTitle: 'Security',
  security: [
    'JWT (15 min) + rotating refresh tokens (7 days, hashed at rest, revocable).',
    'Account lockout after 5 failed logins; identical error for unknown email vs wrong password.',
    'PBKDF2 password hashing via ASP.NET Identity PasswordHasher.',
    'Rate limiting on /auth; CORS allow-list; ProblemDetails errors that never leak internals.',
    'RBAC enforced in the service layer (not just attributes) — see the matrix below.'
  ],
  rbacTitle: 'The RBAC differentiator',
  rbacIntro: 'The deliberate design decision of this project: administrators run the clinic but can NEVER read clinical content. Separation between administrative and clinical data is enforced server-side and audited.',
  rbacCols: ['Resource', 'Patient', 'Doctor', 'Admin'],
  rbacRows: [
    ['Own appointments', '✓', '✓ (their agenda)', '✓ (all)'],
    ['Medical records', 'own, read-only', 'patients they treat', '✗ 403'],
    ['Prescriptions', 'own, read-only', 'create & sign own', '✗ 403'],
    ['Patient demographics', 'own', 'their patients', '✓'],
    ['Audit log', '✗', '✗', '✓']
  ],
  testingTitle: 'Testing',
  testing: [
    '74 xUnit tests: 36 domain (state machine, immutability, lockout) + 38 application-level.',
    'Application tests run against SQLite in-memory with real SQL semantics (FKs, unique indexes, transactions).',
    'Critical paths covered: slot collisions, double-booking race, admin-clinical 403, audit append-only guard, prescription signing.'
  ],
  tradeoffsTitle: 'Honest trade-offs',
  tradeoffs: [
    'Email reminders are log-only (no SMTP in the demo) behind an IEmailSender abstraction.',
    'Custom SCSS design system instead of Angular Material: closer to the mockup, lighter bundle; Material would win for a larger team.',
    'Times are handled and displayed in UTC; per-clinic timezones would be the next iteration.',
    'Video consultation is out of scope — the "telemedicine" focus here is records, scheduling and access control.',
    'Azure F1 free tier: first request after idle can take ~30–60 s (cold start), the login screen warns about it.'
  ],
  credsTitle: 'Demo credentials',
  credsNote: 'Three roles, same password — try the admin and watch it get 403 on clinical data while everything it does shows up in the audit log.',
  backHome: '← Back to login'
};

const ES_COPY: AboutCopy = {
  title: 'Sobre este proyecto',
  lede: 'MediTrack es una plataforma de gestión clínica y telemedicina construida como flagship de portfolio: agenda de citas con slots libres calculados, historia clínica electrónica, recetas con firma digital y un registro de auditoría de accesos completo — con separación estricta de roles como núcleo.',
  demoBtn: 'Abrir la demo', sourceBtn: 'Ver código en GitHub',
  scopeTitle: 'Alcance',
  scope: [
    'Ciclo de vida de citas: Pendiente → Confirmada → Completada, más Cancelada / No asistió, con máquina de estados server-side y preaviso de 2 horas para reprogramar.',
    'Slots libres calculados a partir de la disponibilidad semanal menos las citas activas — nunca se persisten, no hay datos obsoletos.',
    'Historia clínica electrónica con signos vitales; las recetas son Borrador hasta firmarse, luego inmutables.',
    'Log de auditoría append-only de cada acceso a datos clínicos (quién, qué, de qué paciente, cuándo, desde dónde).',
    'Dashboards por rol: médico (timeline del día + KPIs), paciente (próxima cita), admin (operación).',
    'Notificaciones in-app y servicio de recordatorios a 24 h (idempotente).'
  ],
  stackTitle: 'Stack',
  archTitle: 'Arquitectura',
  arch: 'Clean Architecture en .NET 9: Domain (entidades con comportamiento — la máquina de estados de la cita y la inmutabilidad de la receta viven en las entidades, no en servicios), Application (servicios por feature + DTOs + FluentValidation), Infrastructure (EF Core, audit writer, background services, seed) y una capa API delgada. Angular 20 standalone con signals, rutas lazy, sistema de copy bilingüe tipado e interceptor JWT con refresh-retry transparente.',
  patternsTitle: 'Patrones de diseño',
  patternCols: ['Patrón', 'Dónde', 'Por qué'],
  patterns: [
    ['Modelo de dominio rico', 'Entidades Appointment, Prescription', 'Las transiciones inválidas son imposibles de expresar; testeado aislado'],
    ['Máquina de estados', 'Appointment.Confirm/Cancel/…', 'Cada transición valida sus precondiciones y lanza excepciones de dominio'],
    ['Auditoría transversal', 'IAuditWriter, llamado por los servicios clínicos', 'Llamadas explícitas (no magia de interceptores): el rastro se ve en el code review'],
    ['Proyección calculada', 'SlotCalculator', 'Los slots libres derivan de disponibilidad + reservas; no hay tabla de slots que corromper'],
    ['Patrón Actor', 'Record Actor resuelto por request', 'Cada método de servicio recibe quién pregunta y aplica RBAC él mismo'],
    ['Refresh tokens rotativos', 'AuthService + entidad RefreshToken', 'Reusar un token viejo falla; las sesiones son revocables en el servidor']
  ],
  securityTitle: 'Seguridad',
  security: [
    'JWT (15 min) + refresh tokens rotativos (7 días, hasheados en reposo, revocables).',
    'Bloqueo de cuenta tras 5 intentos fallidos; mismo error para email desconocido y contraseña incorrecta.',
    'Hash de contraseñas PBKDF2 vía PasswordHasher de ASP.NET Identity.',
    'Rate limiting en /auth; allow-list de CORS; errores ProblemDetails que nunca filtran internals.',
    'RBAC aplicado en la capa de servicios (no solo atributos) — ver la matriz abajo.'
  ],
  rbacTitle: 'El diferenciador: RBAC',
  rbacIntro: 'La decisión de diseño deliberada de este proyecto: los administradores operan la clínica pero NUNCA pueden leer contenido clínico. La separación entre datos administrativos y clínicos se aplica server-side y se audita.',
  rbacCols: ['Recurso', 'Paciente', 'Médico', 'Admin'],
  rbacRows: [
    ['Citas propias', '✓', '✓ (su agenda)', '✓ (todas)'],
    ['Historia clínica', 'propia, solo lectura', 'pacientes que trata', '✗ 403'],
    ['Recetas', 'propias, solo lectura', 'crea y firma las suyas', '✗ 403'],
    ['Datos demográficos', 'propios', 'sus pacientes', '✓'],
    ['Log de auditoría', '✗', '✗', '✓']
  ],
  testingTitle: 'Testing',
  testing: [
    '74 tests xUnit: 36 de dominio (máquina de estados, inmutabilidad, lockout) + 38 de aplicación.',
    'Los tests de aplicación corren contra SQLite in-memory con semántica SQL real (FKs, índices únicos, transacciones).',
    'Rutas críticas cubiertas: colisiones de slots, carrera de doble reserva, 403 admin-clínico, guard append-only de auditoría, firma de recetas.'
  ],
  tradeoffsTitle: 'Trade-offs honestos',
  tradeoffs: [
    'Los recordatorios por email son log-only (sin SMTP en la demo) detrás de una abstracción IEmailSender.',
    'Sistema de diseño SCSS propio en lugar de Angular Material: más fiel al mockup y bundle más ligero; Material ganaría en un equipo grande.',
    'Las horas se manejan y muestran en UTC; zonas horarias por clínica serían la siguiente iteración.',
    'La videoconsulta queda fuera de alcance — el foco "telemedicina" aquí es historia, agenda y control de acceso.',
    'Azure F1 gratuito: la primera petición tras inactividad puede tardar ~30–60 s (cold start); el login lo avisa.'
  ],
  credsTitle: 'Credenciales demo',
  credsNote: 'Tres roles, misma contraseña — prueba con el admin y observa cómo recibe 403 en datos clínicos mientras todo lo que hace queda en el log de auditoría.',
  backHome: '← Volver al login'
};

const STACK = [
  'Angular 20 · signals · lazy routes', '.NET 9 Web API · Clean Architecture', 'EF Core 9 + SQL Server',
  'JWT + rotating refresh + lockout', 'FluentValidation · ProblemDetails · Serilog', 'xUnit (74 tests) · SQLite in-memory',
  'GitHub Actions CI', 'Azure App Service + Azure SQL · GitHub Pages'
];

@Component({
  selector: 'mt-about',
  imports: [RouterLink, LangToggleComponent],
  template: `
    <div class="about-page">
      <header class="bar">
        <a routerLink="/auth/login" class="brand"><span class="logo">🩺</span> MediTrack</a>
        <mt-lang-toggle />
      </header>

      <main>
        <h1>{{ c().title }}</h1>
        <p class="lede">{{ c().lede }}</p>

        <div class="cta">
          <a routerLink="/auth/login" class="btn btn-primary">{{ c().demoBtn }}</a>
          <a href="https://github.com/LuisGxz/MediTrack" target="_blank" rel="noopener" class="btn btn-outline">{{ c().sourceBtn }}</a>
        </div>

        <section>
          <h2>{{ c().credsTitle }}</h2>
          <p class="dim">{{ c().credsNote }}</p>
          <div class="creds num">
            <code>doctor&#64;meditrack.dev</code>
            <code>patient&#64;meditrack.dev</code>
            <code>admin&#64;meditrack.dev</code>
            <code class="pass">Demo1234!</code>
          </div>
        </section>

        <section>
          <h2>{{ c().scopeTitle }}</h2>
          <ul>@for (item of c().scope; track $index) { <li>{{ item }}</li> }</ul>
        </section>

        <section>
          <h2>{{ c().stackTitle }}</h2>
          <div class="chips">@for (chip of stack; track chip) { <span class="chip">{{ chip }}</span> }</div>
        </section>

        <section>
          <h2>{{ c().archTitle }}</h2>
          <p>{{ c().arch }}</p>
          <pre class="diagram num">Angular 20 (signals · i18n EN/ES · JWT interceptor)
        │ HTTPS + Bearer
        ▼
MediTrack.Api        controllers · auth · rate limit · ProblemDetails
MediTrack.Application  feature services · RBAC per Actor · validation
MediTrack.Domain     entities w/ behavior · state machine · exceptions
MediTrack.Infrastructure  EF Core · AuditWriter · reminders · seed
        │
        ▼
SQL Server (Azure SQL serverless / localhost dev)</pre>
        </section>

        <section>
          <h2>{{ c().rbacTitle }}</h2>
          <p class="dim">{{ c().rbacIntro }}</p>
          <div class="table-wrap">
            <table class="data">
              <thead><tr>@for (col of c().rbacCols; track $index) { <th>{{ col }}</th> }</tr></thead>
              <tbody>
                @for (row of c().rbacRows; track $index) {
                  <tr>@for (cell of row; track $index) { <td [class.deny]="cell.startsWith('✗')">{{ cell }}</td> }</tr>
                }
              </tbody>
            </table>
          </div>
        </section>

        <section>
          <h2>{{ c().patternsTitle }}</h2>
          <div class="table-wrap">
            <table class="data">
              <thead><tr>@for (col of c().patternCols; track $index) { <th>{{ col }}</th> }</tr></thead>
              <tbody>
                @for (row of c().patterns; track $index) {
                  <tr><td><strong>{{ row[0] }}</strong></td><td class="num">{{ row[1] }}</td><td>{{ row[2] }}</td></tr>
                }
              </tbody>
            </table>
          </div>
        </section>

        <section>
          <h2>{{ c().securityTitle }}</h2>
          <ul>@for (item of c().security; track $index) { <li>{{ item }}</li> }</ul>
        </section>

        <section>
          <h2>{{ c().testingTitle }}</h2>
          <ul>@for (item of c().testing; track $index) { <li>{{ item }}</li> }</ul>
        </section>

        <section>
          <h2>{{ c().tradeoffsTitle }}</h2>
          <ul>@for (item of c().tradeoffs; track $index) { <li>{{ item }}</li> }</ul>
        </section>

        <a routerLink="/auth/login" class="back">{{ c().backHome }}</a>
      </main>

      <footer>MediTrack · Luis Chiquito Vera · Portfolio 2026</footer>
    </div>
  `,
  styles: `
    .about-page { max-width: 860px; margin: 0 auto; padding: 0 20px 40px; }
    .bar { display: flex; justify-content: space-between; align-items: center; padding: 16px 0; }
    .brand { display: flex; align-items: center; gap: 8px; font-weight: 700; color: var(--ink); text-decoration: none !important; }
    .logo { display: grid; place-items: center; width: 30px; height: 30px; background: var(--trust-600); border-radius: 9px; font-size: 15px; }
    h1 { font-size: 30px; margin-top: 20px; }
    .lede { font-size: 16px; color: var(--ink-soft); margin: 10px 0 20px; max-width: 64ch; }
    .cta { display: flex; gap: 12px; flex-wrap: wrap; margin-bottom: 10px; }
    section { margin-top: 34px; }
    h2 { font-size: 18px; margin-bottom: 10px; color: var(--trust-700); }
    ul { margin: 0; padding-left: 20px; display: flex; flex-direction: column; gap: 6px; font-size: 14px; color: var(--ink-soft); }
    .dim { color: var(--ink-dim); font-size: 14px; margin-bottom: 12px; }
    .chips { display: flex; flex-wrap: wrap; gap: 8px; }
    .chip {
      font-size: 13px; font-weight: 600; padding: 7px 13px; border-radius: 999px;
      background: var(--trust-50); color: var(--trust-700); border: 1px solid var(--trust-100);
    }
    .diagram {
      background: var(--ink); color: #cbd5e1; font-size: 12.5px; line-height: 1.6;
      border-radius: var(--radius); padding: 18px; overflow-x: auto; margin-top: 12px;
    }
    .creds { display: flex; flex-wrap: wrap; gap: 10px; }
    .creds code {
      background: var(--surface-dim); border: 1px solid var(--border); border-radius: 9px;
      padding: 8px 13px; font-size: 13px;
    }
    .creds .pass { background: var(--health-100); border-color: var(--health-600); color: var(--health-600); font-weight: 700; }
    td.deny { color: var(--rose-600); font-weight: 700; }
    .back { display: inline-block; margin-top: 36px; font-weight: 600; }
    footer { margin-top: 40px; padding-top: 16px; border-top: 1px solid var(--border); font-size: 12px; color: var(--ink-dim); text-align: center; }
  `
})
export class AboutComponent {
  protected readonly lang = inject(LanguageService);
  protected readonly stack = STACK;
  protected readonly c = computed(() => this.lang.lang() === 'es' ? ES_COPY : EN_COPY);
}
