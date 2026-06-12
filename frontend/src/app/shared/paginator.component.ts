import { Component, computed, inject, input, output } from '@angular/core';
import { LanguageService } from '../core/language.service';

@Component({
  selector: 'mt-paginator',
  template: `
    @if (totalPages() > 1) {
      <div class="paginator">
        <button class="btn btn-outline btn-sm" [disabled]="page() <= 1" (click)="pageChange.emit(page() - 1)">‹</button>
        <span class="num">{{ lang.t().common.page }} {{ page() }} {{ lang.t().common.of }} {{ totalPages() }}</span>
        <button class="btn btn-outline btn-sm" [disabled]="page() >= totalPages()" (click)="pageChange.emit(page() + 1)">›</button>
        <span class="total num">{{ total() }} {{ lang.t().common.total }}</span>
      </div>
    }
  `,
  styles: `
    .paginator { display: flex; align-items: center; gap: 12px; padding: 12px 4px; font-size: 13px; color: var(--ink-soft); }
    .total { margin-left: auto; color: var(--ink-dim); }
  `
})
export class PaginatorComponent {
  protected readonly lang = inject(LanguageService);

  readonly page = input.required<number>();
  readonly pageSize = input.required<number>();
  readonly total = input.required<number>();
  readonly pageChange = output<number>();

  protected readonly totalPages = computed(() => Math.max(1, Math.ceil(this.total() / this.pageSize())));
}
