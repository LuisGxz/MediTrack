import { Component, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../core/api.service';
import { AuthService } from '../../core/auth.service';
import { LanguageService } from '../../core/language.service';
import { AppointmentDto, DoctorDto } from '../../core/models';

type State = 'loading' | 'ready' | 'error';

const HOURS = ['09:00', '09:30', '10:00', '10:30', '11:00', '11:30', '13:00', '13:30', '14:00', '14:30', '15:00', '15:30'];

/** Weekly Mon–Fri grid per doctor (mockup screen 3). Times shown in UTC like the API. */
@Component({
  selector: 'mt-calendar',
  imports: [DatePipe, FormsModule],
  template: `
    <div class="page-head">
      <h1>{{ lang.t().calendar.title }}</h1>
      @if (auth.role() === 'Admin') {
        <select class="filter" [ngModel]="doctorId()" (ngModelChange)="setDoctor($event)">
          @for (d of doctors(); track d.id) { <option [value]="d.id">{{ d.fullName }}</option> }
        </select>
      }
    </div>

    <div class="bar">
      <div class="nav">
        <button class="btn btn-outline btn-sm" (click)="moveWeek(-1)" [attr.aria-label]="lang.t().calendar.prevWeek">‹</button>
        <span class="num">{{ monday() | date:'MMM d':undefined:lang.dateLocale() }} – {{ friday() | date:'MMM d, y':undefined:lang.dateLocale() }}</span>
        <button class="btn btn-outline btn-sm" (click)="moveWeek(1)" [attr.aria-label]="lang.t().calendar.nextWeek">›</button>
      </div>
      <div class="legend">
        <span><i class="dot d-confirmed"></i>{{ lang.t().calendar.legendConfirmed }}</span>
        <span><i class="dot d-pending"></i>{{ lang.t().calendar.legendPending }}</span>
        <span><i class="dot d-cancelled"></i>{{ lang.t().calendar.legendCancelled }}</span>
      </div>
    </div>

    @switch (state()) {
      @case ('loading') { <div class="skeleton" style="height: 420px"></div> }
      @case ('error') {
        <div class="state-box card">
          <p class="err">{{ lang.t().common.error }}</p>
          <button class="btn btn-outline" (click)="load()">{{ lang.t().common.retry }}</button>
        </div>
      }
      @case ('ready') {
        <div class="cal-wrap">
          <div class="cal">
            <div class="corner"></div>
            @for (day of weekDays(); track day.toISOString()) {
              <div class="day-head" [class.today]="isToday(day)">
                {{ day | date:'EEE d':undefined:lang.dateLocale() }}
              </div>
            }
            @for (hour of hours; track hour) {
              <div class="hour num">{{ hour }}</div>
              @for (day of weekDays(); track day.toISOString()) {
                <div class="cell" [class.today]="isToday(day)">
                  @if (findAppointment(day, hour); as a) {
                    <div class="event e-{{ a.status.toLowerCase() }}" [title]="a.reason + ' · ' + a.patientName">
                      {{ a.patientName }}
                    </div>
                  }
                </div>
              }
            }
          </div>
        </div>
      }
    }
  `,
  styles: `
    .filter { font: 400 14px var(--font); border: 1px solid var(--border); border-radius: 10px; padding: 9px 12px; background: #fff; }
    .bar { display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 12px; margin-bottom: 14px; }
    .nav { display: flex; align-items: center; gap: 12px; font-weight: 600; font-size: 14px; }
    .legend { display: flex; gap: 14px; font-size: 12px; color: var(--ink-soft); }
    .legend span { display: flex; align-items: center; gap: 5px; }
    .dot { width: 10px; height: 10px; border-radius: 50%; display: inline-block; }
    .d-confirmed { background: var(--health-600); }
    .d-pending { background: var(--amber-600); }
    .d-cancelled { background: var(--rose-600); }
    .cal-wrap { overflow-x: auto; background: #fff; border: 1px solid var(--border); border-radius: var(--radius); }
    .cal { display: grid; grid-template-columns: 64px repeat(5, minmax(120px, 1fr)); min-width: 700px; }
    .corner, .hour { background: var(--surface-dim); border-right: 1px solid var(--border); }
    .day-head {
      padding: 10px; text-align: center; font-weight: 600; font-size: 13px;
      border-bottom: 1px solid var(--border);
    }
    .day-head.today { background: var(--trust-50); color: var(--trust-700); }
    .hour { font-size: 11px; color: var(--ink-dim); text-align: right; padding: 8px; border-top: 1px solid var(--border); }
    .cell { border-top: 1px solid var(--border); border-left: 1px solid var(--border); min-height: 44px; padding: 3px; }
    .cell.today { background: rgb(239 246 255 / 0.5); }
    .event {
      font-size: 11px; font-weight: 600; border-radius: 7px; padding: 5px 7px;
      border-left: 3px solid; overflow: hidden; text-overflow: ellipsis; white-space: nowrap;
    }
    .e-confirmed, .e-completed { background: var(--health-100); color: var(--health-600); border-color: var(--health-600); }
    .e-pending { background: var(--amber-100); color: var(--amber-600); border-color: var(--amber-600); }
    .e-cancelled, .e-noshow { background: var(--rose-100); color: var(--rose-600); border-color: var(--rose-600); text-decoration: line-through; }
  `
})
export class CalendarComponent {
  protected readonly lang = inject(LanguageService);
  protected readonly auth = inject(AuthService);
  private readonly api = inject(ApiService);

  protected readonly hours = HOURS;
  protected readonly state = signal<State>('loading');
  protected readonly doctors = signal<DoctorDto[]>([]);
  protected readonly doctorId = signal<string>('');
  protected readonly weekOffset = signal(0);
  protected readonly appointments = signal<AppointmentDto[]>([]);

  protected readonly monday = computed(() => {
    const now = new Date();
    const day = now.getUTCDay() || 7;
    const monday = new Date(Date.UTC(now.getUTCFullYear(), now.getUTCMonth(), now.getUTCDate() - day + 1));
    monday.setUTCDate(monday.getUTCDate() + this.weekOffset() * 7);
    return monday;
  });

  protected readonly friday = computed(() => {
    const friday = new Date(this.monday());
    friday.setUTCDate(friday.getUTCDate() + 4);
    return friday;
  });

  protected readonly weekDays = computed(() =>
    Array.from({ length: 5 }, (_, i) => {
      const date = new Date(this.monday());
      date.setUTCDate(date.getUTCDate() + i);
      return date;
    }));

  constructor() {
    if (this.auth.role() === 'Admin') {
      this.api.getDoctors().subscribe({
        next: list => {
          this.doctors.set(list);
          if (list.length) {
            this.doctorId.set(list[0].id);
            this.load();
          }
        },
        error: () => this.state.set('error')
      });
    } else {
      this.load();
    }
  }

  protected isToday(day: Date): boolean {
    const now = new Date();
    return day.getUTCFullYear() === now.getUTCFullYear()
      && day.getUTCMonth() === now.getUTCMonth()
      && day.getUTCDate() === now.getUTCDate();
  }

  protected setDoctor(id: string): void {
    this.doctorId.set(id);
    this.load();
  }

  protected moveWeek(delta: number): void {
    this.weekOffset.update(v => v + delta);
    this.load();
  }

  protected load(): void {
    this.state.set('loading');
    const from = this.monday().toISOString();
    const to = new Date(this.monday().getTime() + 5 * 86_400_000).toISOString();
    const doctorFilter = this.auth.role() === 'Admin' ? this.doctorId() : undefined;

    this.api.getAppointments({ fromUtc: from, toUtc: to, doctorProfileId: doctorFilter, pageSize: 100 }).subscribe({
      next: result => { this.appointments.set(result.items); this.state.set('ready'); },
      error: () => this.state.set('error')
    });
  }

  protected findAppointment(day: Date, hour: string): AppointmentDto | undefined {
    const key = `${day.toISOString().slice(0, 10)}T${hour}`;
    return this.appointments().find(a => a.scheduledStartUtc.startsWith(key));
  }
}
