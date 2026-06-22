import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { apiErrorMessages } from '../../core/api-error';
import { AuthService } from '../../core/auth.service';
import { LanguageService } from '../../core/language.service';
import { LangToggleComponent } from '../../shared/lang-toggle.component';

@Component({
  selector: 'mt-login',
  imports: [ReactiveFormsModule, RouterLink, LangToggleComponent],
  template: `
    <div class="auth-page">
      <div class="auth-card card">
        <div class="head">
          <span class="logo">🩺</span>
          <mt-lang-toggle />
        </div>
        <h1>MediTrack</h1>
        <p class="tagline">{{ lang.t().login.tagline }}</p>

        <form [formGroup]="form" (ngSubmit)="submit()">
          <div class="field">
            <label for="email">{{ lang.t().login.email }}</label>
            <input id="email" type="email" formControlName="email" autocomplete="email">
          </div>
          <div class="field">
            <label for="password">{{ lang.t().login.password }}</label>
            <input id="password" type="password" formControlName="password" autocomplete="current-password">
          </div>

          @if (error()) { <p class="error">{{ error() }}</p> }
          @if (slow()) { <p class="slow">{{ lang.t().login.coldStart }}</p> }

          <button class="btn btn-primary full" type="submit" [disabled]="form.invalid || busy()">
            {{ busy() ? lang.t().login.signingIn : lang.t().login.signIn }}
          </button>
        </form>

        <p style="margin-top:1.1rem;text-align:center;font-size:11px;line-height:1.5;opacity:.6;">
          ⏳ Free-tier demo — the backend may take ~30s to wake up on the first request.<br>
          Demo gratuita — el backend puede tardar ~30s en despertar en la primera petición.
        </p>

        <p class="alt">
          {{ lang.t().login.noAccount }}
          <a routerLink="/auth/register">{{ lang.t().login.createOne }}</a>
        </p>

        <div class="demo">
          <p class="label">{{ lang.t().login.demoLabel }}</p>
          <button type="button" class="cred num" (click)="fill('doctor@meditrack.dev')">doctor&#64;meditrack.dev</button>
          <button type="button" class="cred num" (click)="fill('patient@meditrack.dev')">patient&#64;meditrack.dev</button>
          <button type="button" class="cred num" (click)="fill('admin@meditrack.dev')">admin&#64;meditrack.dev</button>
          <p class="pass num">Demo1234!</p>
        </div>

        <a class="about" routerLink="/about">{{ lang.t().login.aboutLink }}</a>
      </div>
    </div>
  `,
  styles: `
    .auth-page { min-height: 100vh; display: grid; place-items: center; padding: 20px; }
    .auth-card { width: 100%; max-width: 400px; padding: 28px; }
    .head { display: flex; justify-content: space-between; align-items: center; margin-bottom: 14px; }
    .logo { display: grid; place-items: center; width: 42px; height: 42px; background: var(--trust-600); border-radius: 12px; font-size: 21px; }
    .tagline { color: var(--ink-dim); font-size: 14px; margin-bottom: 20px; }
    .full { width: 100%; margin-top: 6px; }
    .error { color: var(--rose-600); font-size: 13px; font-weight: 600; margin-bottom: 10px; }
    .slow { color: var(--amber-600); font-size: 13px; margin-bottom: 10px; }
    .alt { font-size: 13px; color: var(--ink-soft); margin-top: 16px; text-align: center; }
    .demo { margin-top: 18px; padding: 14px; background: var(--trust-50); border-radius: var(--radius-sm); }
    .demo .label { font-size: 11px; font-weight: 700; text-transform: uppercase; letter-spacing: 0.05em; color: var(--trust-700); margin-bottom: 8px; }
    .cred { display: block; width: 100%; text-align: left; background: none; border: none; cursor: pointer; color: var(--trust-700); font-size: 13px; padding: 3px 0; }
    .cred:hover { text-decoration: underline; }
    .pass { font-size: 12px; color: var(--ink-dim); margin-top: 6px; }
    .about { display: block; text-align: center; margin-top: 16px; font-size: 13px; }
  `
})
export class LoginComponent {
  protected readonly lang = inject(LanguageService);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly fb = inject(FormBuilder);

  protected readonly form = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', Validators.required]
  });

  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly slow = signal(false);

  protected fill(email: string): void {
    this.form.setValue({ email, password: 'Demo1234!' });
  }

  protected async submit(): Promise<void> {
    if (this.form.invalid) return;
    this.busy.set(true);
    this.error.set(null);
    this.slow.set(false);

    // Azure F1 + serverless SQL cold start can take ~30-60s; surface a hint instead of looking frozen.
    const slowTimer = setTimeout(() => this.slow.set(true), 6000);

    try {
      const { email, password } = this.form.getRawValue();
      await this.auth.login(email, password);
      this.router.navigate(['/dashboard']);
    } catch (e: unknown) {
      this.error.set(apiErrorMessages(e, this.lang.t().login.errorFallback).join(' · '));
    } finally {
      clearTimeout(slowTimer);
      this.slow.set(false);
      this.busy.set(false);
    }
  }
}
