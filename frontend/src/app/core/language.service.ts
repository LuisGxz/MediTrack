import { Injectable, computed, signal } from '@angular/core';
import { AUDIT_ACTION_ES, COPY, Lang, SPECIALTY_ES, STATUS_ES } from './i18n';

const LANG_KEY = 'meditrack.lang';

@Injectable({ providedIn: 'root' })
export class LanguageService {
  readonly lang = signal<Lang>(readStoredLang());

  /** App-wide copy for the active language. */
  readonly t = computed(() => COPY[this.lang()]);

  /** Locale id for date pipes ('en-US' | 'es'). */
  readonly dateLocale = computed(() => this.lang() === 'es' ? 'es' : 'en-US');

  set(lang: Lang): void {
    this.lang.set(lang);
    localStorage.setItem(LANG_KEY, lang);
  }

  /** Display name for API catalog values (stored in English in the DB). */
  status(value: string): string {
    return this.lang() === 'es' ? (STATUS_ES[value] ?? value) : value;
  }

  specialty(value: string): string {
    return this.lang() === 'es' ? (SPECIALTY_ES[value] ?? value) : value;
  }

  auditAction(value: string): string {
    return this.lang() === 'es' ? (AUDIT_ACTION_ES[value] ?? value) : value;
  }
}

function readStoredLang(): Lang {
  const stored = localStorage.getItem(LANG_KEY);
  if (stored === 'en' || stored === 'es') return stored;
  return navigator.language?.toLowerCase().startsWith('es') ? 'es' : 'en';
}
