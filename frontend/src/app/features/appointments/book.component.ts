import { Component, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { apiErrorMessages } from '../../core/api-error';
import { ApiService } from '../../core/api.service';
import { LanguageService } from '../../core/language.service';
import { DoctorDto, SlotDto } from '../../core/models';

type State = 'loading' | 'ready' | 'error';

/** Patient booking in 3 steps: doctor → free slot (computed server-side) → reason + confirm. */
@Component({
  selector: 'mt-book',
  imports: [DatePipe, FormsModule, RouterLink],
  template: `
    <div class="page-head"><h1>{{ lang.t().book.title }}</h1></div>

    <div class="stepper">
      @for (label of lang.t().book.steps; track $index) {
        <div class="step" [class.active]="step() === $index" [class.done]="step() > $index">
          <span class="n num">{{ $index + 1 }}</span> {{ label }}
        </div>
      }
    </div>

    @if (done()) {
      <div class="card done-card">
        <p class="check">✓</p>
        <h2>{{ lang.t().book.doneTitle }}</h2>
        <p class="dim">{{ lang.t().book.doneBody }}</p>
        <div class="done-actions">
          <a routerLink="/appointments" class="btn btn-primary">{{ lang.t().book.viewAppointments }}</a>
          <button class="btn btn-outline" (click)="reset()">{{ lang.t().book.bookAnother }}</button>
        </div>
      </div>
    } @else {
      @switch (step()) {
        @case (0) {
          <h2 class="section">{{ lang.t().book.chooseDoctor }}</h2>
          @switch (state()) {
            @case ('loading') { <div class="skeleton" style="height: 220px"></div> }
            @case ('error') {
              <div class="state-box card">
                <p class="err">{{ lang.t().common.error }}</p>
                <button class="btn btn-outline" (click)="loadDoctors()">{{ lang.t().common.retry }}</button>
              </div>
            }
            @case ('ready') {
              <div class="grid doctors">
                @for (d of doctors(); track d.id) {
                  <button class="card doc" [class.selected]="doctor()?.id === d.id" (click)="pickDoctor(d)">
                    <span class="avatar avatar-blue">{{ initialsOf(d.fullName) }}</span>
                    <span class="doc-info">
                      <span class="name">{{ d.fullName }}</span>
                      <span class="spec">{{ lang.specialty(d.specialty) }}</span>
                      @if (d.bio) { <span class="bio">{{ d.bio }}</span> }
                    </span>
                  </button>
                }
              </div>
            }
          }
        }
        @case (1) {
          <div class="week-nav">
            <h2 class="section">{{ lang.t().book.chooseSlot }}</h2>
            <div class="nav-buttons">
              <button class="btn btn-outline btn-sm" (click)="moveWeek(-1)" [disabled]="weekOffset() === 0">‹</button>
              <span class="num">{{ lang.t().book.weekOf }} {{ weekStart() | date:'MMM d':undefined:lang.dateLocale() }}</span>
              <button class="btn btn-outline btn-sm" (click)="moveWeek(1)">›</button>
            </div>
          </div>
          @switch (state()) {
            @case ('loading') { <div class="skeleton" style="height: 220px"></div> }
            @case ('error') {
              <div class="state-box card">
                <p class="err">{{ lang.t().common.error }}</p>
                <button class="btn btn-outline" (click)="loadSlots()">{{ lang.t().common.retry }}</button>
              </div>
            }
            @case ('ready') {
              @if (slotsByDay().length === 0) {
                <div class="state-box card">{{ lang.t().book.noSlots }}</div>
              } @else {
                @for (day of slotsByDay(); track day.key) {
                  <p class="day-label">{{ day.date | date:'EEEE d MMM':undefined:lang.dateLocale() }}</p>
                  <div class="slots">
                    @for (s of day.slots; track s.startUtc) {
                      <button class="slot num" [class.selected]="slot()?.startUtc === s.startUtc" (click)="pickSlot(s)">
                        {{ s.startUtc | date:'HH:mm':undefined:lang.dateLocale() }}
                      </button>
                    }
                  </div>
                }
              }
            }
          }
          <button class="btn btn-outline" style="margin-top: 16px" (click)="step.set(0)">{{ lang.t().common.back }}</button>
        }
        @case (2) {
          <h2 class="section">{{ lang.t().book.reasonTitle }}</h2>
          <div class="card confirm-card">
            <div class="summary">
              <p><strong>{{ doctor()?.fullName }}</strong> · {{ lang.specialty(doctor()?.specialty ?? '') }}</p>
              <p class="num">{{ slot()?.startUtc | date:'EEEE d MMM, HH:mm':undefined:lang.dateLocale() }} · {{ slot()?.durationMinutes }} min</p>
            </div>
            <div class="field">
              <label for="reason">{{ lang.t().book.reasonLabel }}</label>
              <textarea id="reason" [(ngModel)]="reason" [placeholder]="lang.t().book.reasonPlaceholder"></textarea>
            </div>
            @if (error()) { <p class="error">{{ error() }}</p> }
            <div class="confirm-actions">
              <button class="btn btn-outline" (click)="step.set(1)">{{ lang.t().common.back }}</button>
              <button class="btn btn-primary" [disabled]="!reason.trim() || busy()" (click)="book()">
                {{ busy() ? lang.t().book.booking : lang.t().book.confirmBooking }}
              </button>
            </div>
          </div>
        }
      }
    }
  `,
  styles: `
    .stepper { display: flex; gap: 8px; margin-bottom: 24px; flex-wrap: wrap; }
    .step {
      display: flex; align-items: center; gap: 8px;
      font-size: 13px; font-weight: 600; color: var(--ink-dim);
      padding: 8px 14px; border-radius: 999px; border: 1px solid var(--border); background: #fff;
    }
    .step .n {
      display: grid; place-items: center; width: 22px; height: 22px; border-radius: 50%;
      background: var(--surface-dim); font-size: 12px;
    }
    .step.active { border-color: var(--trust-600); color: var(--trust-700); }
    .step.active .n { background: var(--trust-600); color: #fff; }
    .step.done { color: var(--health-600); }
    .step.done .n { background: var(--health-100); color: var(--health-600); }
    .section { margin-bottom: 14px; }
    .doctors { grid-template-columns: repeat(auto-fill, minmax(280px, 1fr)); }
    .doc { display: flex; gap: 14px; text-align: left; cursor: pointer; font-family: var(--font); transition: border-color 130ms ease; }
    .doc:hover { border-color: var(--trust-600); }
    .doc.selected { border-color: var(--trust-600); box-shadow: 0 0 0 3px var(--trust-100); }
    .doc-info { display: flex; flex-direction: column; gap: 2px; }
    .doc-info .name { font-weight: 600; }
    .doc-info .spec { font-size: 13px; color: var(--trust-700); }
    .doc-info .bio { font-size: 12px; color: var(--ink-dim); }
    .week-nav { display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 10px; }
    .nav-buttons { display: flex; align-items: center; gap: 10px; font-size: 13px; color: var(--ink-soft); }
    .day-label { font-weight: 600; font-size: 13px; margin: 14px 0 8px; color: var(--ink-soft); }
    .slots { display: flex; flex-wrap: wrap; gap: 8px; }
    .slot {
      font: 600 13px var(--font); padding: 9px 14px; min-height: 40px;
      border: 1px solid var(--border); border-radius: 10px; background: #fff; cursor: pointer;
      transition: all 130ms ease;
    }
    .slot:hover { border-color: var(--trust-600); }
    .slot.selected { background: var(--trust-600); color: #fff; border-color: var(--trust-600); }
    .confirm-card { max-width: 520px; }
    .summary { background: var(--trust-50); border-radius: var(--radius-sm); padding: 14px; margin-bottom: 16px; font-size: 14px; }
    .confirm-actions { display: flex; justify-content: flex-end; gap: 10px; }
    .error { color: var(--rose-600); font-size: 13px; font-weight: 600; margin-bottom: 10px; }
    .done-card { max-width: 440px; margin: 30px auto; text-align: center; padding: 36px; }
    .check {
      width: 56px; height: 56px; margin: 0 auto 14px; border-radius: 50%;
      display: grid; place-items: center; background: var(--health-100); color: var(--health-600);
      font-size: 28px; font-weight: 700;
    }
    .done-actions { display: flex; justify-content: center; gap: 10px; margin-top: 18px; flex-wrap: wrap; }
    .dim { color: var(--ink-dim); }
  `
})
export class BookComponent {
  protected readonly lang = inject(LanguageService);
  private readonly api = inject(ApiService);

  protected readonly state = signal<State>('loading');
  protected readonly step = signal(0);
  protected readonly doctors = signal<DoctorDto[]>([]);
  protected readonly doctor = signal<DoctorDto | null>(null);
  protected readonly slots = signal<SlotDto[]>([]);
  protected readonly slot = signal<SlotDto | null>(null);
  protected readonly weekOffset = signal(0);
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly done = signal(false);
  protected reason = '';

  protected readonly weekStart = computed(() => {
    const start = new Date();
    start.setDate(start.getDate() + this.weekOffset() * 7);
    return start;
  });

  protected readonly slotsByDay = computed(() => {
    const groups = new Map<string, { key: string; date: string; slots: SlotDto[] }>();
    for (const s of this.slots()) {
      const key = s.startUtc.slice(0, 10);
      if (!groups.has(key)) groups.set(key, { key, date: s.startUtc, slots: [] });
      groups.get(key)!.slots.push(s);
    }
    return [...groups.values()];
  });

  constructor() {
    this.loadDoctors();
  }

  protected initialsOf(name: string): string {
    return name.split(' ').map(w => w[0]).slice(0, 2).join('').toUpperCase();
  }

  protected loadDoctors(): void {
    this.state.set('loading');
    this.api.getDoctors().subscribe({
      next: list => { this.doctors.set(list); this.state.set('ready'); },
      error: () => this.state.set('error')
    });
  }

  protected pickDoctor(d: DoctorDto): void {
    this.doctor.set(d);
    this.step.set(1);
    this.weekOffset.set(0);
    this.loadSlots();
  }

  protected moveWeek(delta: number): void {
    this.weekOffset.update(v => Math.max(0, v + delta));
    this.loadSlots();
  }

  protected loadSlots(): void {
    const doctor = this.doctor();
    if (!doctor) return;
    this.state.set('loading');
    const from = this.weekStart();
    const to = new Date(from);
    to.setDate(to.getDate() + 7);
    this.api.getSlots(doctor.id, from.toISOString(), to.toISOString()).subscribe({
      next: list => { this.slots.set(list); this.state.set('ready'); },
      error: () => this.state.set('error')
    });
  }

  protected pickSlot(s: SlotDto): void {
    this.slot.set(s);
    this.step.set(2);
  }

  protected book(): void {
    const doctor = this.doctor();
    const slot = this.slot();
    if (!doctor || !slot) return;
    this.busy.set(true);
    this.error.set(null);

    this.api.bookAppointment({ doctorProfileId: doctor.id, startUtc: slot.startUtc, reason: this.reason.trim() }).subscribe({
      next: () => { this.busy.set(false); this.done.set(true); },
      error: (e) => {
        this.busy.set(false);
        this.error.set(apiErrorMessages(e, this.lang.t().book.errorFallback).join(' · '));
      }
    });
  }

  protected reset(): void {
    this.done.set(false);
    this.step.set(0);
    this.doctor.set(null);
    this.slot.set(null);
    this.reason = '';
  }
}
