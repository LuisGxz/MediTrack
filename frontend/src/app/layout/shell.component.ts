import { Component, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { ApiService } from '../core/api.service';
import { AuthService } from '../core/auth.service';
import { LanguageService } from '../core/language.service';
import { NotificationDto } from '../core/models';
import { LangToggleComponent } from '../shared/lang-toggle.component';

interface NavItem { path: string; labelKey: 'dashboard' | 'appointments' | 'calendar' | 'patients' | 'book' | 'audit'; }

@Component({
  selector: 'mt-shell',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, LangToggleComponent, DatePipe],
  template: `
    <div class="shell">
      <header class="topbar">
        <button class="burger" (click)="menuOpen.set(!menuOpen())" aria-label="Menu">☰</button>
        <a routerLink="/dashboard" class="brand">
          <span class="logo">🩺</span> MediTrack
        </a>
        <div class="spacer"></div>
        <mt-lang-toggle />
        <div class="bell-wrap">
          <button class="bell" (click)="toggleNotifications()" aria-label="Notifications">
            🔔
            @if (unread() > 0) { <span class="dot num">{{ unread() }}</span> }
          </button>
          @if (notifOpen()) {
            <div class="notif-panel card">
              <h3>{{ lang.t().notifications.title }}</h3>
              @if (notifications().length === 0) {
                <p class="empty">{{ lang.t().notifications.empty }}</p>
              }
              @for (n of notifications(); track n.id) {
                <div class="notif" [class.read]="n.isRead">
                  <p class="title">{{ lang.lang() === 'es' ? n.titleEs : n.titleEn }}</p>
                  <p class="body">{{ lang.lang() === 'es' ? n.bodyEs : n.bodyEn }}</p>
                  <div class="meta">
                    <span class="num">{{ n.createdAtUtc | date:'MMM d, HH:mm':undefined:lang.dateLocale() }}</span>
                    @if (!n.isRead) {
                      <button class="link" (click)="markRead(n)">{{ lang.t().notifications.markRead }}</button>
                    }
                  </div>
                </div>
              }
            </div>
          }
        </div>
        <div class="user">
          <span class="avatar avatar-blue">{{ initials() }}</span>
          <div class="who">
            <span class="name">{{ auth.user()?.fullName }}</span>
            <span class="role">{{ auth.user()?.role }}</span>
          </div>
        </div>
      </header>

      <div class="body">
        <nav class="sidenav" [class.open]="menuOpen()">
          @for (item of navItems(); track item.path) {
            <a [routerLink]="item.path" routerLinkActive="active" (click)="menuOpen.set(false)">
              {{ lang.t().nav[item.labelKey] }}
            </a>
          }
          <div class="nav-spacer"></div>
          <a routerLink="/about">{{ lang.t().nav.about }}</a>
          <button class="signout" (click)="auth.logout()">{{ lang.t().nav.signOut }}</button>
        </nav>

        <main class="content">
          <router-outlet />
        </main>
      </div>
    </div>
  `,
  styles: `
    .shell { min-height: 100vh; display: flex; flex-direction: column; }
    .topbar {
      position: sticky; top: 0; z-index: 40;
      display: flex; align-items: center; gap: 14px;
      padding: 10px 20px;
      background: rgb(255 255 255 / 0.92); backdrop-filter: blur(8px);
      border-bottom: 1px solid var(--border);
    }
    .brand { display: flex; align-items: center; gap: 8px; font-weight: 700; color: var(--ink); text-decoration: none !important; }
    .logo { display: grid; place-items: center; width: 30px; height: 30px; background: var(--trust-600); border-radius: 9px; font-size: 15px; }
    .spacer { flex: 1; }
    .burger { display: none; background: none; border: none; font-size: 20px; cursor: pointer; }
    .bell-wrap { position: relative; }
    .bell { position: relative; background: none; border: 1px solid var(--border); border-radius: 50%; width: 38px; height: 38px; cursor: pointer; font-size: 15px; }
    .dot {
      position: absolute; top: -4px; right: -4px;
      background: var(--rose-600); color: #fff; font-size: 10px; font-weight: 700;
      border-radius: 999px; padding: 1px 5px; min-width: 16px;
    }
    .notif-panel {
      position: absolute; right: 0; top: 46px; width: 320px; max-height: 420px; overflow-y: auto;
      box-shadow: 0 12px 32px rgb(15 23 42 / 0.14); z-index: 50;
    }
    .notif { padding: 10px 0; border-top: 1px solid var(--border); }
    .notif.read { opacity: 0.6; }
    .notif .title { font-weight: 600; font-size: 13px; }
    .notif .body { font-size: 13px; color: var(--ink-soft); }
    .notif .meta { display: flex; justify-content: space-between; font-size: 12px; color: var(--ink-dim); margin-top: 4px; }
    .link { background: none; border: none; color: var(--trust-600); font-size: 12px; font-weight: 600; cursor: pointer; padding: 0; }
    .empty { color: var(--ink-dim); font-size: 13px; padding: 8px 0; }
    .user { display: flex; align-items: center; gap: 10px; }
    .who { display: flex; flex-direction: column; line-height: 1.2; }
    .who .name { font-size: 13px; font-weight: 600; }
    .who .role { font-size: 11px; color: var(--ink-dim); }
    .body { display: flex; flex: 1; }
    .sidenav {
      width: 220px; flex-shrink: 0;
      display: flex; flex-direction: column; gap: 2px;
      padding: 18px 12px;
      border-right: 1px solid var(--border);
      background: #fff;
    }
    .sidenav a {
      padding: 10px 14px; border-radius: 10px;
      color: var(--ink-soft); font-size: 14px; font-weight: 500;
      text-decoration: none !important;
    }
    .sidenav a:hover { background: var(--surface-dim); }
    .sidenav a.active { background: var(--trust-50); color: var(--trust-700); font-weight: 600; }
    .nav-spacer { flex: 1; }
    .signout {
      text-align: left; background: none; border: none; cursor: pointer;
      padding: 10px 14px; border-radius: 10px;
      color: var(--rose-600); font: 500 14px var(--font);
    }
    .signout:hover { background: var(--rose-100); }
    .content { flex: 1; padding: 24px; max-width: 1100px; margin: 0 auto; width: 100%; }
    @media (max-width: 860px) {
      .burger { display: block; }
      .who { display: none; }
      .sidenav {
        position: fixed; inset: 59px auto 0 0; z-index: 35;
        transform: translateX(-100%); transition: transform 180ms ease;
        box-shadow: 0 0 40px rgb(15 23 42 / 0.18);
      }
      .sidenav.open { transform: translateX(0); }
      .content { padding: 16px; }
    }
  `
})
export class ShellComponent {
  protected readonly auth = inject(AuthService);
  protected readonly lang = inject(LanguageService);
  private readonly api = inject(ApiService);
  private readonly router = inject(Router);

  protected readonly menuOpen = signal(false);
  protected readonly notifOpen = signal(false);
  protected readonly notifications = signal<NotificationDto[]>([]);
  protected readonly unread = computed(() => this.notifications().filter(n => !n.isRead).length);

  protected readonly navItems = computed<NavItem[]>(() => {
    switch (this.auth.role()) {
      case 'Doctor':
        return [
          { path: '/dashboard', labelKey: 'dashboard' },
          { path: '/appointments', labelKey: 'appointments' },
          { path: '/calendar', labelKey: 'calendar' },
          { path: '/patients', labelKey: 'patients' }
        ];
      case 'Admin':
        return [
          { path: '/dashboard', labelKey: 'dashboard' },
          { path: '/appointments', labelKey: 'appointments' },
          { path: '/calendar', labelKey: 'calendar' },
          { path: '/patients', labelKey: 'patients' },
          { path: '/audit', labelKey: 'audit' }
        ];
      default:
        return [
          { path: '/dashboard', labelKey: 'dashboard' },
          { path: '/appointments', labelKey: 'appointments' },
          { path: '/book', labelKey: 'book' }
        ];
    }
  });

  constructor() {
    this.api.getNotifications().subscribe({
      next: list => this.notifications.set(list),
      error: () => { /* bell stays empty; not critical */ }
    });
  }

  protected readonly initials = computed(() =>
    (this.auth.user()?.fullName ?? '?')
      .split(' ')
      .map(w => w[0])
      .slice(0, 2)
      .join('')
      .toUpperCase());

  protected toggleNotifications(): void {
    this.notifOpen.set(!this.notifOpen());
  }

  protected markRead(notification: NotificationDto): void {
    this.api.markNotificationRead(notification.id).subscribe(() => {
      this.notifications.update(list =>
        list.map(n => n.id === notification.id ? { ...n, isRead: true } : n));
    });
  }
}
