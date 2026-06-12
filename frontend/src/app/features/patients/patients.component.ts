import { Component, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Subject, debounceTime } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ApiService } from '../../core/api.service';
import { LanguageService } from '../../core/language.service';
import { PagedResult, PatientSummaryDto } from '../../core/models';
import { PaginatorComponent } from '../../shared/paginator.component';

type State = 'loading' | 'ready' | 'error';

@Component({
  selector: 'mt-patients',
  imports: [DatePipe, FormsModule, RouterLink, PaginatorComponent],
  template: `
    <div class="page-head">
      <h1>{{ lang.t().patients.title }}</h1>
      <input class="search" type="search" [placeholder]="lang.t().patients.searchPlaceholder"
             [ngModel]="search()" (ngModelChange)="onSearch($event)">
    </div>

    @switch (state()) {
      @case ('loading') { <div class="skeleton" style="height: 320px"></div> }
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
                <th>{{ lang.t().patients.colCode }}</th>
                <th>{{ lang.t().patients.colName }}</th>
                <th>{{ lang.t().patients.colAge }}</th>
                <th>{{ lang.t().patients.colBlood }}</th>
                <th>{{ lang.t().patients.colLastVisit }}</th>
              </tr>
            </thead>
            <tbody>
              @for (p of result()!.items; track p.id) {
                <tr>
                  <td class="num code">{{ p.patientCode }}</td>
                  <td><a [routerLink]="['/patients', p.id]" class="plink">{{ p.fullName }}</a></td>
                  <td class="num">{{ age(p.dateOfBirth) }} {{ lang.t().patients.yrs }}</td>
                  <td class="num">{{ p.bloodType ?? '—' }}</td>
                  <td class="num">
                    @if (p.lastVisitUtc) { {{ p.lastVisitUtc | date:'MMM d, y':undefined:lang.dateLocale() }} }
                    @else { <span class="dim">{{ lang.t().common.never }}</span> }
                  </td>
                </tr>
              } @empty {
                <tr><td colspan="5" class="state-box">{{ lang.t().common.empty }}</td></tr>
              }
            </tbody>
          </table>
        </div>
        <mt-paginator [page]="page()" [pageSize]="20" [total]="result()!.total" (pageChange)="setPage($event)" />
      }
    }
  `,
  styles: `
    .search {
      font: 400 14px var(--font); border: 1px solid var(--border); border-radius: 12px;
      padding: 11px 14px; min-width: 260px; background: #fff;
    }
    .search:focus { outline: none; border-color: var(--trust-600); box-shadow: 0 0 0 3px var(--trust-100); }
    .code { color: var(--ink-dim); font-size: 13px; }
    .plink { font-weight: 600; }
    .dim { color: var(--ink-dim); }
  `
})
export class PatientsComponent {
  protected readonly lang = inject(LanguageService);
  private readonly api = inject(ApiService);

  protected readonly state = signal<State>('loading');
  protected readonly result = signal<PagedResult<PatientSummaryDto> | null>(null);
  protected readonly search = signal('');
  protected readonly page = signal(1);

  private readonly search$ = new Subject<string>();

  constructor() {
    this.search$.pipe(debounceTime(300), takeUntilDestroyed()).subscribe(() => {
      this.page.set(1);
      this.load();
    });
    this.load();
  }

  protected age(dateOfBirth: string): number {
    const dob = new Date(dateOfBirth);
    const diff = Date.now() - dob.getTime();
    return Math.floor(diff / (365.25 * 86_400_000));
  }

  protected onSearch(value: string): void {
    this.search.set(value);
    this.search$.next(value);
  }

  protected setPage(value: number): void {
    this.page.set(value);
    this.load();
  }

  protected load(): void {
    this.state.set('loading');
    this.api.searchPatients({ search: this.search() || undefined, page: this.page(), pageSize: 20 }).subscribe({
      next: result => { this.result.set(result); this.state.set('ready'); },
      error: () => this.state.set('error')
    });
  }
}
