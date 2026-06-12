import { Component, inject } from '@angular/core';
import { LanguageService } from '../core/language.service';

@Component({
  selector: 'mt-lang-toggle',
  template: `
    <div class="lang-toggle" role="group" aria-label="Language / Idioma">
      <button type="button" [class.active]="svc.lang() === 'en'" (click)="svc.set('en')">EN</button>
      <button type="button" [class.active]="svc.lang() === 'es'" (click)="svc.set('es')">ES</button>
    </div>
  `,
  styles: `
    .lang-toggle { display: inline-flex; border: 1px solid var(--border); border-radius: 999px; overflow: hidden; background: #fff; }
    button {
      background: transparent; border: none; cursor: pointer;
      color: var(--ink-dim); font-family: var(--font); font-weight: 600; font-size: 12px;
      padding: 7px 14px; transition: background 130ms ease, color 130ms ease;
    }
    button.active { background: var(--trust-600); color: #fff; }
  `
})
export class LangToggleComponent {
  protected readonly svc = inject(LanguageService);
}
