import { Component, computed, inject, input } from '@angular/core';
import { LanguageService } from '../core/language.service';

@Component({
  selector: 'mt-status-badge',
  template: `<span class="badge badge-{{ cls() }}">{{ label() }}</span>`
})
export class StatusBadgeComponent {
  private readonly lang = inject(LanguageService);

  readonly status = input.required<string>();

  protected readonly cls = computed(() => this.status().toLowerCase());
  protected readonly label = computed(() => this.lang.status(this.status()));
}
