import { Component, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { apiErrorMessages } from '../../core/api-error';
import { ApiService } from '../../core/api.service';
import { AuthService } from '../../core/auth.service';
import { LanguageService } from '../../core/language.service';
import { AppointmentDto, PagedResult } from '../../core/models';
import { PaginatorComponent } from '../../shared/paginator.component';
import { StatusBadgeComponent } from '../../shared/status-badge.component';

type State = 'loading' | 'ready' | 'error';

@Component({
  selector: 'mt-appointments',
  imports: [DatePipe, FormsModule, PaginatorComponent, StatusBadgeComponent],
  template: `
    <div class="page-head">
      <h1>{{ auth.role() === 'Patient' ? lang.t().appointments.mine : lang.t().appointments.title }}</h1>
      <select class="filter" [ngModel]="status()" (ngModelChange)="setStatus($event)">
        <option value="">{{ lang.t().appointments.all }}</option>
        @for (s of statuses; track s) { <option [value]="s">{{ lang.status(s) }}</option> }
      </select>
    </div>

    @switch (state()) {
      @case ('loading') { <div class="skeleton" style="height: 300px"></div> }
      @case ('error') {
        <div class="state-box card">
          <p class="err">{{ lang.t().common.error }}</p>
          <button class="btn btn-outline" (click)="load()">{{ lang.t().common.retry }}</button>
        </div>
      }
      @case ('ready') {
        <div class="table-wrap">
          <table class="data">
            <thead>
              <tr>
                <th>{{ lang.t().appointments.colWhen }}</th>
                @if (auth.role() !== 'Patient') { <th>{{ lang.t().appointments.colPatient }}</th> }
                @if (auth.role() !== 'Doctor') { <th>{{ lang.t().appointments.colDoctor }}</th> }
                <th>{{ lang.t().appointments.colReason }}</th>
                <th>{{ lang.t().appointments.colStatus }}</th>
                <th>{{ lang.t().common.actions }}</th>
              </tr>
            </thead>
            <tbody>
              @for (a of result()!.items; track a.id) {
                <tr>
                  <td class="num">
                    {{ a.scheduledStartUtc | date:'MMM d, HH:mm':undefined:lang.dateLocale() }}
                    @if (a.rescheduledFromUtc) {
                      <div class="resched">{{ lang.t().appointments.rescheduledFrom }}
                        {{ a.rescheduledFromUtc | date:'MMM d, HH:mm':undefined:lang.dateLocale() }}</div>
                    }
                  </td>
                  @if (auth.role() !== 'Patient') { <td>{{ a.patientName }} <span class="dim num">{{ a.patientCode }}</span></td> }
                  @if (auth.role() !== 'Doctor') { <td>{{ a.doctorName }}</td> }
                  <td class="reason">{{ a.reason }}</td>
                  <td><mt-status-badge [status]="a.status" /></td>
                  <td class="actions">
                    @if (a.status === 'Pending' && auth.role() !== 'Patient') {
                      <button class="btn btn-outline btn-sm" (click)="confirm(a)">{{ lang.t().appointments.confirm }}</button>
                    }
                    @if (a.status === 'Confirmed' && auth.role() === 'Doctor') {
                      <button class="btn btn-outline btn-sm" (click)="complete(a)">{{ lang.t().appointments.complete }}</button>
                    }
                    @if ((a.status === 'Pending' || a.status === 'Confirmed') && isFuture(a)) {
                      <button class="btn btn-sm cancel-btn" (click)="openCancel(a)">{{ lang.t().common.cancel }}</button>
                    }
                  </td>
                </tr>
              } @empty {
                <tr><td colspan="6" class="state-box">{{ lang.t().appointments.noResults }}</td></tr>
              }
            </tbody>
          </table>
        </div>
        <mt-paginator [page]="page()" [pageSize]="20" [total]="result()!.total" (pageChange)="setPage($event)" />
      }
    }

    @if (cancelTarget(); as target) {
      <div class="overlay" (click)="cancelTarget.set(null)">
        <div class="modal card" (click)="$event.stopPropagation()">
          <h2>{{ lang.t().appointments.cancelTitle }}</h2>
          <p class="dim">{{ target.reason }} · {{ target.scheduledStartUtc | date:'MMM d, HH:mm':undefined:lang.dateLocale() }}</p>
          <div class="field" style="margin-top: 12px">
            <label for="creason">{{ lang.t().appointments.cancelReason }}</label>
            <textarea id="creason" [(ngModel)]="cancelReason"></textarea>
          </div>
          @if (cancelErrors().length) {
            <ul class="modal-error">@for (msg of cancelErrors(); track $index) { <li>{{ msg }}</li> }</ul>
          }
          <div class="modal-actions">
            <button class="btn btn-outline" (click)="cancelTarget.set(null)">{{ lang.t().common.back }}</button>
            <button class="btn btn-danger" [disabled]="!cancelReason.trim()" (click)="cancel(target)">
              {{ lang.t().appointments.cancelConfirm }}
            </button>
          </div>
        </div>
      </div>
    }
  `,
  styles: `
    .filter { font: 400 14px var(--font); border: 1px solid var(--border); border-radius: 10px; padding: 9px 12px; background: #fff; }
    .dim { color: var(--ink-dim); font-size: 12px; }
    .reason { max-width: 260px; }
    .resched { font-size: 11px; color: var(--amber-600); }
    .actions { display: flex; gap: 6px; flex-wrap: wrap; }
    .cancel-btn { background: var(--rose-100); color: var(--rose-600); }
    .overlay { position: fixed; inset: 0; background: rgb(15 23 42 / 0.4); display: grid; place-items: center; z-index: 60; padding: 16px; }
    .modal { width: 100%; max-width: 440px; }
    .modal-actions { display: flex; justify-content: flex-end; gap: 10px; margin-top: 8px; }
    .modal-error { color: var(--rose-600); font-size: 13px; font-weight: 600; margin: 0 0 8px; padding-left: 18px; }
  `
})
export class AppointmentsComponent {
  protected readonly lang = inject(LanguageService);
  protected readonly auth = inject(AuthService);
  private readonly api = inject(ApiService);

  protected readonly statuses = ['Pending', 'Confirmed', 'Completed', 'Cancelled', 'NoShow'];
  protected readonly state = signal<State>('loading');
  protected readonly result = signal<PagedResult<AppointmentDto> | null>(null);
  protected readonly status = signal('');
  protected readonly page = signal(1);
  protected readonly cancelTarget = signal<AppointmentDto | null>(null);
  protected readonly cancelErrors = signal<string[]>([]);
  protected cancelReason = '';

  constructor() {
    this.load();
  }

  protected isFuture(a: AppointmentDto): boolean {
    return new Date(a.scheduledStartUtc) > new Date();
  }

  protected setStatus(value: string): void {
    this.status.set(value);
    this.page.set(1);
    this.load();
  }

  protected setPage(value: number): void {
    this.page.set(value);
    this.load();
  }

  protected load(): void {
    this.state.set('loading');
    this.api.getAppointments({ status: this.status() || undefined, page: this.page(), pageSize: 20 }).subscribe({
      next: result => { this.result.set(result); this.state.set('ready'); },
      error: () => this.state.set('error')
    });
  }

  protected confirm(a: AppointmentDto): void {
    this.api.confirmAppointment(a.id).subscribe({ next: () => this.load(), error: () => this.state.set('error') });
  }

  protected complete(a: AppointmentDto): void {
    this.api.completeAppointment(a.id).subscribe({ next: () => this.load(), error: () => this.state.set('error') });
  }

  protected openCancel(a: AppointmentDto): void {
    this.cancelErrors.set([]);
    this.cancelTarget.set(a);
  }

  protected cancel(a: AppointmentDto): void {
    this.cancelErrors.set([]);
    this.api.cancelAppointment(a.id, this.cancelReason.trim()).subscribe({
      next: () => {
        this.cancelTarget.set(null);
        this.cancelReason = '';
        this.load();
      },
      error: e => this.cancelErrors.set(apiErrorMessages(e, this.lang.t().common.error))
    });
  }
}
