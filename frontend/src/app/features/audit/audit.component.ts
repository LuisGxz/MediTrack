import { Component, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../core/api.service';
import { LanguageService } from '../../core/language.service';
import { AuditEntryDto, PagedResult } from '../../core/models';
import { PaginatorComponent } from '../../shared/paginator.component';

type State = 'loading' | 'ready' | 'error';

const ACTIONS = ['RecordViewed', 'RecordCreated', 'PrescriptionViewed', 'PrescriptionCreated', 'PrescriptionSigned', 'PatientListViewed', 'PatientViewed'];

@Component({
  selector: 'mt-audit',
  imports: [DatePipe, FormsModule, PaginatorComponent],
  template: `
    <div class="page-head">
      <div>
        <h1>{{ lang.t().audit.title }}</h1>
        <p class="sub">{{ lang.t().audit.subtitle }}</p>
      </div>
      <select class="filter" [ngModel]="action()" (ngModelChange)="setAction($event)">
        <option value="">{{ lang.t().audit.allActions }}</option>
        @for (a of actions; track a) { <option [value]="a">{{ lang.auditAction(a) }}</option> }
      </select>
    </div>

    @switch (state()) {
      @case ('loading') { <div class="skeleton" style="height: 360px"></div> }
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
                <th>{{ lang.t().audit.colWhen }}</th>
                <th>{{ lang.t().audit.colUser }}</th>
                <th>{{ lang.t().audit.colRole }}</th>
                <th>{{ lang.t().audit.colAction }}</th>
                <th>{{ lang.t().audit.colPatient }}</th>
                <th>{{ lang.t().audit.colIp }}</th>
              </tr>
            </thead>
            <tbody>
              @for (entry of result()!.items; track entry.id) {
                <tr>
                  <td class="num">{{ entry.occurredAtUtc | date:'MMM d, HH:mm:ss':undefined:lang.dateLocale() }}</td>
                  <td>{{ entry.userName }}</td>
                  <td><span class="badge badge-completed">{{ entry.userRole }}</span></td>
                  <td>{{ lang.auditAction(entry.action) }}</td>
                  <td>{{ entry.patientName ?? '—' }}</td>
                  <td class="num dim">{{ entry.ipAddress ?? '—' }}</td>
                </tr>
              } @empty {
                <tr><td colspan="6" class="state-box">{{ lang.t().common.empty }}</td></tr>
              }
            </tbody>
          </table>
        </div>
        <mt-paginator [page]="page()" [pageSize]="20" [total]="result()!.total" (pageChange)="setPage($event)" />
      }
    }
  `,
  styles: `
    .sub { color: var(--ink-dim); font-size: 13px; }
    .filter { font: 400 14px var(--font); border: 1px solid var(--border); border-radius: 10px; padding: 9px 12px; background: #fff; }
    .dim { color: var(--ink-dim); font-size: 12px; }
  `
})
export class AuditComponent {
  protected readonly lang = inject(LanguageService);
  private readonly api = inject(ApiService);

  protected readonly actions = ACTIONS;
  protected readonly state = signal<State>('loading');
  protected readonly result = signal<PagedResult<AuditEntryDto> | null>(null);
  protected readonly action = signal('');
  protected readonly page = signal(1);

  constructor() {
    this.load();
  }

  protected setAction(value: string): void {
    this.action.set(value);
    this.page.set(1);
    this.load();
  }

  protected setPage(value: number): void {
    this.page.set(value);
    this.load();
  }

  protected load(): void {
    this.state.set('loading');
    this.api.searchAudit({ action: this.action() || undefined, page: this.page(), pageSize: 20 }).subscribe({
      next: result => { this.result.set(result); this.state.set('ready'); },
      error: () => this.state.set('error')
    });
  }
}
