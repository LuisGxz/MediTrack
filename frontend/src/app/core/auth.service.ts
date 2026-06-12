import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { API_URL } from './config';
import { AuthResponse, UserDto } from './models';

const REFRESH_KEY = 'meditrack.refreshToken';
const USER_KEY = 'meditrack.user';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);

  private readonly accessTokenSignal = signal<string | null>(null);
  readonly user = signal<UserDto | null>(this.readStoredUser());
  readonly isAuthenticated = computed(() => this.user() !== null);
  readonly role = computed(() => this.user()?.role ?? null);

  get accessToken(): string | null {
    return this.accessTokenSignal();
  }

  async login(email: string, password: string): Promise<UserDto> {
    const auth = await firstValueFrom(
      this.http.post<AuthResponse>(`${API_URL}/auth/login`, { email, password }));
    this.storeSession(auth);
    return auth.user;
  }

  async register(body: { email: string; password: string; fullName: string; dateOfBirth: string; phone?: string }): Promise<void> {
    const auth = await firstValueFrom(
      this.http.post<AuthResponse>(`${API_URL}/auth/register`, body));
    this.storeSession(auth);
  }

  /** Exchanges the stored refresh token for a new session. Returns false when missing/expired. */
  async tryRefresh(): Promise<boolean> {
    const refreshToken = localStorage.getItem(REFRESH_KEY);
    if (!refreshToken) return false;

    try {
      const auth = await firstValueFrom(
        this.http.post<AuthResponse>(`${API_URL}/auth/refresh`, { refreshToken }));
      this.storeSession(auth);
      return true;
    } catch {
      this.clearSession();
      return false;
    }
  }

  async logout(): Promise<void> {
    const refreshToken = localStorage.getItem(REFRESH_KEY);
    if (refreshToken) {
      try {
        await firstValueFrom(this.http.post(`${API_URL}/auth/logout`, { refreshToken }));
      } catch {
        // best effort — the server treats logout as idempotent
      }
    }
    this.clearSession();
    this.router.navigate(['/auth/login']);
  }

  private storeSession(auth: AuthResponse): void {
    this.accessTokenSignal.set(auth.accessToken);
    this.user.set(auth.user);
    localStorage.setItem(REFRESH_KEY, auth.refreshToken);
    localStorage.setItem(USER_KEY, JSON.stringify(auth.user));
  }

  private clearSession(): void {
    this.accessTokenSignal.set(null);
    this.user.set(null);
    localStorage.removeItem(REFRESH_KEY);
    localStorage.removeItem(USER_KEY);
  }

  private readStoredUser(): UserDto | null {
    try {
      const raw = localStorage.getItem(USER_KEY);
      return raw ? (JSON.parse(raw) as UserDto) : null;
    } catch {
      return null;
    }
  }
}
