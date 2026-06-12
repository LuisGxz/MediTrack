import { Component, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../core/api.service';
import { AuthService } from '../../core/auth.service';
import { LanguageService } from '../../core/language.service';
import { AdminDashboardDto, AppointmentDto, DoctorDashboardDto, PatientDashboardDto } from '../../core/models';
import { StatusBadgeComponent } from '../../shared/status-badge.component';

type State = 'loading' | 'ready' | 'error';

@Component({
  selector: 'mt-dashboard',
  imports: [DatePipe, RouterLink, StatusBadgeComponent],
  template: `
    @switch (state()) {
      @case ('loading') {
        <div class="grid kpis">
          @for (i of [1, 2, 3]; track i) { <div class="skeleton" style="height: 110px"></div> }
        </div>
      }
      @case ('error') {
        <div class="state-box card">
          <p class="err">{{ lang.t().common.error }}</p>
          <button class="btn btn-outline" (click)="load()">{{ lang.t().common.retry }}</button>
        </div>
      }
      @case ('ready') {
        @switch (auth.role()) {
          <!-- ══════════ Doctor (mockup screen 1) ══════════ -->
          @case ('Doctor') {
            <div class="page-head">
              <div class="who">
                <span class="avatar avatar-blue">{{ initials() }}</span>
                <div>
                  <h1>{{ lang.t().doctorDash.greeting }}, {{ auth.user()?.fullName }}</h1>
                  <p class="sub num">{{ today() | date:'fullDate':undefined:lang.dateLocale() }} ·
                    {{ doctor()!.appointmentsToday }} {{ lang.t().doctorDash.appointmentsToday.toLowerCase() }}</p>
                </div>
              </div>
            </div>

            <div class="grid kpis">
              <div class="card">
                <p class="kpi-label">{{ lang.t().doctorDash.appointmentsToday }}</p>
                <p class="kpi num">{{ doctor()!.appointmentsToday }}</p>
                <p class="kpi-sub num health">{{ doctor()!.confirmedToday }} · {{ doctor()!.pendingToday }} · {{ doctor()!.cancelledToday }}
                  <span class="dim">{{ lang.t().doctorDash.confirmedPendingCancelled }}</span></p>
              </div>
              <div class="card">
                <p class="kpi-label">{{ lang.t().doctorDash.patientsWeek }}</p>
                <p class="kpi num">{{ doctor()!.patientsThisWeek }}</p>
                <p class="kpi-sub dim">{{ lang.t().doctorDash.vsLastWeek }}</p>
              </div>
              <div class="card">
                <p class="kpi-label">{{ lang.t().doctorDash.toSign }}</p>
                <p class="kpi num amber">{{ doctor()!.prescriptionsToSign }}</p>
                <a routerLink="/patients" class="kpi-sub">{{ lang.t().doctorDash.reviewNow }}</a>
              </div>
            </div>

            <h2 class="section">{{ lang.t().doctorDash.schedule }}</h2>
            @if (doctor()!.todaySchedule.length === 0) {
              <div class="state-box card">{{ lang.t().doctorDash.noAppointments }}</div>
            } @else {
              <ol class="timeline">
                @for (a of doctor()!.todaySchedule; track a.id) {
                  <li [class.cancelled]="a.status === 'Cancelled'">
                    <span class="time num">{{ a.scheduledStartUtc | date:'HH:mm':undefined:lang.dateLocale() }}</span>
                    <span class="marker" [class]="'m-' + a.status.toLowerCase()"></span>
                    <div class="card entry">
                      <span class="avatar">{{ initialsOf(a.patientName) }}</span>
                      <span class="entry-main">
                        <span class="name">{{ a.patientName }}</span>
                        <span class="detail">{{ a.reason }} · {{ a.durationMinutes }} min</span>
                      </span>
                      <mt-status-badge [status]="a.status" />
                      <a class="btn btn-primary btn-sm" [routerLink]="['/patients', a.patientProfileId]">{{ lang.t().doctorDash.join }}</a>
                    </div>
                  </li>
                }
              </ol>
            }
          }

          <!-- ══════════ Patient ══════════ -->
          @case ('Patient') {
            <div class="page-head"><h1>{{ lang.t().patientDash.title }}</h1></div>

            <div class="grid kpis">
              <div class="card next-card">
                <p class="kpi-label">{{ lang.t().patientDash.next }}</p>
                @if (patient()!.nextAppointment; as next) {
                  <p class="next-when num">{{ next.scheduledStartUtc | date:'EEEE d MMM, HH:mm':undefined:lang.dateLocale() }}</p>
                  <p class="next-doc">{{ lang.t().patientDash.with }} {{ next.doctorName }} · {{ lang.specialty(next.specialty) }}</p>
                  <mt-status-badge [status]="next.status" />
                } @else {
                  <p class="dim">{{ lang.t().patientDash.noUpcoming }}</p>
                  <a routerLink="/book" class="btn btn-primary btn-sm" style="margin-top: 8px">{{ lang.t().patientDash.bookNow }}</a>
                }
              </div>
              <div class="card">
                <p class="kpi-label">{{ lang.t().patientDash.activePrescriptions }}</p>
                <p class="kpi num health">{{ patient()!.activePrescriptions }}</p>
                @if (auth.user()?.patientProfileId; as pid) {
                  <a [routerLink]="['/patients', pid]" class="kpi-sub">{{ lang.t().patientDash.viewHistory }} →</a>
                }
              </div>
            </div>

            <h2 class="section">{{ lang.t().patientDash.recent }}</h2>
            <div class="table-wrap">
              <table class="data">
                <thead>
                  <tr>
                    <th>{{ lang.t().appointments.colWhen }}</th>
                    <th>{{ lang.t().appointments.colDoctor }}</th>
                    <th>{{ lang.t().appointments.colReason }}</th>
                    <th>{{ lang.t().appointments.colStatus }}</th>
                  </tr>
                </thead>
                <tbody>
                  @for (a of patient()!.recent; track a.id) {
                    <tr>
                      <td class="num">{{ a.scheduledStartUtc | date:'MMM d, HH:mm':undefined:lang.dateLocale() }}</td>
                      <td>{{ a.doctorName }}</td>
                      <td>{{ a.reason }}</td>
                      <td><mt-status-badge [status]="a.status" /></td>
                    </tr>
                  } @empty {
                    <tr><td colspan="4" class="state-box">{{ lang.t().common.empty }}</td></tr>
                  }
                </tbody>
              </table>
            </div>
          }

          <!-- ══════════ Admin ══════════ -->
          @case ('Admin') {
            <div class="page-head"><h1>{{ lang.t().adminDash.title }}</h1></div>

            <div class="grid kpis four">
              <div class="card"><p class="kpi-label">{{ lang.t().adminDash.appointmentsToday }}</p><p class="kpi num">{{ admin()!.appointmentsToday }}</p></div>
              <div class="card"><p class="kpi-label">{{ lang.t().adminDash.pendingConfirmation }}</p><p class="kpi num amber">{{ admin()!.pendingConfirmation }}</p></div>
              <div class="card"><p class="kpi-label">{{ lang.t().adminDash.activeDoctors }}</p><p class="kpi num">{{ admin()!.activeDoctors }}</p></div>
              <div class="card"><p class="kpi-label">{{ lang.t().adminDash.activePatients }}</p><p class="kpi num">{{ admin()!.activePatients }}</p></div>
            </div>

            <h2 class="section">{{ lang.t().adminDash.todaySchedule }}</h2>
            <div class="table-wrap">
              <table class="data">
                <thead>
                  <tr>
                    <th>{{ lang.t().appointments.colWhen }}</th>
                    <th>{{ lang.t().appointments.colPatient }}</th>
                    <th>{{ lang.t().appointments.colDoctor }}</th>
                    <th>{{ lang.t().appointments.colStatus }}</th>
                    <th></th>
                  </tr>
                </thead>
                <tbody>
                  @for (a of admin()!.todayAll; track a.id) {
                    <tr>
                      <td class="num">{{ a.scheduledStartUtc | date:'HH:mm':undefined:lang.dateLocale() }}</td>
                      <td>{{ a.patientName }} <span class="dim num">{{ a.patientCode }}</span></td>
                      <td>{{ a.doctorName }}</td>
                      <td><mt-status-badge [status]="a.status" /></td>
                      <td>
                        @if (a.status === 'Pending') {
                          <button class="btn btn-outline btn-sm" (click)="confirm(a)">{{ lang.t().adminDash.confirmAction }}</button>
                        }
                      </td>
                    </tr>
                  } @empty {
                    <tr><td colspan="5" class="state-box">{{ lang.t().common.empty }}</td></tr>
                  }
                </tbody>
              </table>
            </div>
          }
        }
      }
    }
  `,
  styles: `
    .who { display: flex; align-items: center; gap: 14px; }
    .who .avatar { width: 48px; height: 48px; font-size: 16px; }
    .sub { color: var(--ink-dim); font-size: 14px; }
    .kpis { grid-template-columns: repeat(auto-fit, minmax(220px, 1fr)); margin-bottom: 26px; }
    .kpis.four { grid-template-columns: repeat(auto-fit, minmax(170px, 1fr)); }
    .kpi-sub { font-size: 12px; margin-top: 2px; display: inline-block; }
    .health { color: var(--health-600); }
    .amber { color: var(--amber-600); }
    .dim { color: var(--ink-dim); font-weight: 400; }
    .section { margin: 4px 0 14px; }
    .timeline { list-style: none; margin: 0; padding: 0 0 0 64px; position: relative; display: flex; flex-direction: column; gap: 12px; }
    .timeline::before { content: ''; position: absolute; left: 56px; top: 8px; bottom: 8px; width: 2px; background: var(--border); }
    .timeline li { position: relative; }
    .timeline li.cancelled .entry { opacity: 0.55; }
    .time { position: absolute; left: -64px; top: 18px; width: 44px; text-align: right; font-size: 12px; color: var(--ink-dim); }
    .marker { position: absolute; left: -13px; top: 20px; width: 12px; height: 12px; border-radius: 50%; border: 2px solid #fff; }
    .m-confirmed, .m-completed { background: var(--health-600); }
    .m-pending { background: var(--amber-600); }
    .m-cancelled, .m-noshow { background: var(--rose-600); }
    .entry { display: flex; align-items: center; gap: 14px; padding: 14px 16px; }
    .entry-main { flex: 1; min-width: 0; display: flex; flex-direction: column; }
    .entry-main .name { font-weight: 600; font-size: 14px; }
    .entry-main .detail { font-size: 12px; color: var(--ink-dim); }
    .next-card .next-when { font-size: 18px; font-weight: 700; margin: 2px 0; }
    .next-doc { font-size: 13px; color: var(--ink-soft); margin-bottom: 8px; }
    @media (max-width: 720px) {
      .timeline { padding-left: 50px; }
      .timeline::before { left: 42px; }
      .time { left: -50px; width: 34px; }
      .entry .btn { display: none; }
    }
  `
})
export class DashboardComponent {
  protected readonly lang = inject(LanguageService);
  protected readonly auth = inject(AuthService);
  private readonly api = inject(ApiService);

  protected readonly state = signal<State>('loading');
  protected readonly doctor = signal<DoctorDashboardDto | null>(null);
  protected readonly patient = signal<PatientDashboardDto | null>(null);
  protected readonly admin = signal<AdminDashboardDto | null>(null);
  protected readonly today = signal(new Date());

  protected readonly initials = computed(() =>
    (this.auth.user()?.fullName ?? '?').split(' ').map(w => w[0]).slice(0, 2).join('').toUpperCase());

  constructor() {
    this.load();
  }

  protected initialsOf(name: string): string {
    return name.split(' ').map(w => w[0]).slice(0, 2).join('').toUpperCase();
  }

  protected load(): void {
    this.state.set('loading');
    const onError = () => this.state.set('error');
    const ready = () => this.state.set('ready');

    switch (this.auth.role()) {
      case 'Doctor':
        this.api.getDoctorDashboard().subscribe({ next: d => { this.doctor.set(d); ready(); }, error: onError });
        break;
      case 'Admin':
        this.api.getAdminDashboard().subscribe({ next: d => { this.admin.set(d); ready(); }, error: onError });
        break;
      default:
        this.api.getPatientDashboard().subscribe({ next: d => { this.patient.set(d); ready(); }, error: onError });
    }
  }

  protected confirm(appointment: AppointmentDto): void {
    this.api.confirmAppointment(appointment.id).subscribe({
      next: () => this.load(),
      error: () => this.state.set('error')
    });
  }
}
