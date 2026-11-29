import { HttpClient } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ChangePasswordRequest, CurrentUser, LoginRequest, LoginResponse, RegisterRequest, RegisterResponse } from '../models/user.model';

const STORAGE_KEY = 'samplesense.session';

interface StoredSession {
  accessToken: string;
  expiresAtUtc: string;
  user: CurrentUser;
}

/**
 * Holds the signed-in session. The token is kept in sessionStorage (cleared when the browser tab closes),
 * and the user is signed out automatically when the token expires.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly session = signal<StoredSession | null>(this.restore());
  private expiryTimer?: ReturnType<typeof setTimeout>;

  readonly user = computed(() => this.session()?.user ?? null);
  readonly isAuthenticated = computed(() => this.session() !== null);

  constructor() {
    this.scheduleExpiry();
  }

  get token(): string | null {
    return this.session()?.accessToken ?? null;
  }

  login(request: LoginRequest): Observable<LoginResponse> {
    return this.http.post<LoginResponse>(`${environment.apiUrl}/auth/login`, request).pipe(
      tap((response) => {
        const stored: StoredSession = {
          accessToken: response.accessToken,
          expiresAtUtc: response.expiresAtUtc,
          user: response.user,
        };
        sessionStorage.setItem(STORAGE_KEY, JSON.stringify(stored));
        this.session.set(stored);
        this.scheduleExpiry();
      }),
    );
  }

  /** Creates an inactive account request; it does not sign the user in. */
  register(request: RegisterRequest): Observable<RegisterResponse> {
    return this.http.post<RegisterResponse>(`${environment.apiUrl}/auth/register`, request);
  }

  changePassword(request: ChangePasswordRequest): Observable<void> {
    return this.http.post<void>(`${environment.apiUrl}/auth/change-password`, request);
  }

  logout(reason?: 'expired' | 'unauthorized'): void {
    clearTimeout(this.expiryTimer);
    sessionStorage.removeItem(STORAGE_KEY);
    this.session.set(null);
    void this.router.navigate(['/login'], reason ? { queryParams: { reason } } : undefined);
  }

  hasAnyRole(roles: readonly string[]): boolean {
    const userRoles = this.user()?.roles ?? [];
    return roles.length === 0 || roles.some((role) => userRoles.includes(role));
  }

  private restore(): StoredSession | null {
    try {
      const raw = sessionStorage.getItem(STORAGE_KEY);
      if (!raw) return null;
      const stored = JSON.parse(raw) as StoredSession;
      if (new Date(stored.expiresAtUtc).getTime() <= Date.now()) {
        sessionStorage.removeItem(STORAGE_KEY);
        return null;
      }
      return stored;
    } catch {
      sessionStorage.removeItem(STORAGE_KEY);
      return null;
    }
  }

  private scheduleExpiry(): void {
    clearTimeout(this.expiryTimer);
    const session = this.session();
    if (!session) return;
    const remaining = new Date(session.expiresAtUtc).getTime() - Date.now();
    this.expiryTimer = setTimeout(() => this.logout('expired'), Math.max(0, remaining));
  }
}
