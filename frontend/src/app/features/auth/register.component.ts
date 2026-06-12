import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { apiErrorMessages } from '../../core/api-error';
import { AuthService } from '../../core/auth.service';
import { LanguageService } from '../../core/language.service';
import { LangToggleComponent } from '../../shared/lang-toggle.component';

@Component({
  selector: 'mt-register',
  imports: [ReactiveFormsModule, RouterLink, LangToggleComponent],
  template: `
    <div class="auth-page">
      <div class="auth-card card">
        <div class="head">
          <span class="logo">🩺</span>
          <mt-lang-toggle />
        </div>
        <h1>{{ lang.t().register.title }}</h1>
        <p class="tagline">{{ lang.t().register.subtitle }}</p>

        <form [formGroup]="form" (ngSubmit)="submit()">
          <div class="field">
            <label for="fullName">{{ lang.t().register.fullName }}</label>
            <input id="fullName" formControlName="fullName" autocomplete="name">
          </div>
          <div class="field">
            <label for="email">{{ lang.t().register.email }}</label>
            <input id="email" type="email" formControlName="email" autocomplete="email">
          </div>
          <div class="field">
            <label for="password">{{ lang.t().register.password }}</label>
            <input id="password" type="password" formControlName="password" autocomplete="new-password">
            <span class="hint">{{ lang.t().register.passwordHint }}</span>
          </div>
          <div class="field">
            <label for="dob">{{ lang.t().register.dateOfBirth }}</label>
            <input id="dob" type="date" formControlName="dateOfBirth">
          </div>
          <div class="field">
            <label for="phone">{{ lang.t().register.phone }} ({{ lang.t().common.optional }})</label>
            <input id="phone" type="tel" formControlName="phone" autocomplete="tel">
          </div>

          @if (errors().length) {
            <ul class="error">@for (msg of errors(); track $index) { <li>{{ msg }}</li> }</ul>
          }

          <button class="btn btn-primary full" type="submit" [disabled]="form.invalid || busy()">
            {{ busy() ? lang.t().register.creating : lang.t().register.create }}
          </button>
        </form>

        <p class="alt">
          {{ lang.t().register.already }}
          <a routerLink="/auth/login">{{ lang.t().register.signIn }}</a>
        </p>
      </div>
    </div>
  `,
  styles: `
    .auth-page { min-height: 100vh; display: grid; place-items: center; padding: 20px; }
    .auth-card { width: 100%; max-width: 420px; padding: 28px; }
    .head { display: flex; justify-content: space-between; align-items: center; margin-bottom: 14px; }
    .logo { display: grid; place-items: center; width: 42px; height: 42px; background: var(--trust-600); border-radius: 12px; font-size: 21px; }
    .tagline { color: var(--ink-dim); font-size: 14px; margin-bottom: 20px; }
    .full { width: 100%; margin-top: 6px; }
    .error { color: var(--rose-600); font-size: 13px; font-weight: 600; margin: 0 0 10px; padding-left: 18px; }
    .error li { margin: 2px 0; }
    .alt { font-size: 13px; color: var(--ink-soft); margin-top: 16px; text-align: center; }
  `
})
export class RegisterComponent {
  protected readonly lang = inject(LanguageService);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly fb = inject(FormBuilder);

  protected readonly form = this.fb.nonNullable.group({
    fullName: ['', [Validators.required, Validators.maxLength(150)]],
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required, Validators.minLength(8), Validators.pattern(/^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).+$/)]],
    dateOfBirth: ['', Validators.required],
    phone: ['']
  });

  protected readonly busy = signal(false);
  protected readonly errors = signal<string[]>([]);

  protected async submit(): Promise<void> {
    if (this.form.invalid) return;
    this.busy.set(true);
    this.errors.set([]);

    try {
      const value = this.form.getRawValue();
      await this.auth.register({
        email: value.email,
        password: value.password,
        fullName: value.fullName,
        dateOfBirth: value.dateOfBirth,
        phone: value.phone || undefined
      });
      this.router.navigate(['/dashboard']);
    } catch (e: unknown) {
      this.errors.set(apiErrorMessages(e, this.lang.t().register.errorFallback));
    } finally {
      this.busy.set(false);
    }
  }
}
