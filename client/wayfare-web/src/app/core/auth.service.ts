import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, catchError, finalize, of, shareReplay, tap, throwError } from 'rxjs';

import { environment } from '../../environments/environment';
import { AuthResponse } from './models';
import { NotifyService } from './notify.service';

const STORAGE_KEY = 'wayfare.session';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly notify = inject(NotifyService);
  private readonly api = `${environment.apiUrl}/auth`;

  private readonly _session = signal<AuthResponse | null>(AuthService.load());

  readonly session = this._session.asReadonly();
  readonly isAuthenticated = computed(() => this._session() !== null);
  readonly accessToken = computed(() => this._session()?.accessToken ?? null);
  readonly roles = computed(() => this._session()?.roles ?? []);
  readonly user = computed(() => {
    const s = this._session();
    return s ? { id: s.employeeId, name: s.fullName, email: s.email, roles: s.roles } : null;
  });

  // Several calls can fail with 401 at the same time. They all wait for one shared refresh.
  private refreshInFlight$: Observable<AuthResponse> | null = null;

  hasAnyRole(...roles: readonly string[]): boolean {
    if (roles.length === 0) return true;
    const mine = this.roles();
    return roles.some((r) => mine.includes(r));
  }

  login(email: string, password: string): Observable<AuthResponse> {
    return this.http
      .post<AuthResponse>(`${this.api}/login`, { email, password })
      .pipe(tap((response) => this.store(response)));
  }

  refresh(): Observable<AuthResponse> {
    const refreshToken = this._session()?.refreshToken;
    if (!refreshToken) return throwError(() => new Error('No refresh token'));

    if (!this.refreshInFlight$) {
      this.refreshInFlight$ = this.http
        .post<AuthResponse>(`${this.api}/refresh`, { refreshToken })
        .pipe(
          tap((response) => this.store(response)),
          finalize(() => (this.refreshInFlight$ = null)),
          shareReplay({ bufferSize: 1, refCount: false }),
        );
    }
    return this.refreshInFlight$;
  }

  /** Ends the session: tells the server (best effort) and clears it locally. */
  logout(): void {
    const refreshToken = this._session()?.refreshToken;
    this.clear();
    void this.router.navigate(['/login']);

    if (refreshToken) {
      this.http.post(`${this.api}/logout`, { refreshToken }).pipe(catchError(() => of(null))).subscribe();
    }
  }

  /** Called when the session can no longer be renewed. */
  expireSession(): void {
    if (!this._session()) return;

    const returnUrl = this.router.url;
    this.clear();
    this.notify.info('Your session has expired. Please sign in again.');
    void this.router.navigate(['/login'], {
      queryParams: returnUrl && !returnUrl.startsWith('/login') ? { returnUrl } : {},
    });
  }

  private store(response: AuthResponse): void {
    this._session.set(response);
    try {
      localStorage.setItem(STORAGE_KEY, JSON.stringify(response));
    } catch {
      /* storage can be blocked; the session then lasts until the tab closes */
    }
  }

  private clear(): void {
    this._session.set(null);
    try {
      localStorage.removeItem(STORAGE_KEY);
    } catch {
      /* ignore */
    }
  }

  private static load(): AuthResponse | null {
    try {
      const raw = localStorage.getItem(STORAGE_KEY);
      if (!raw) return null;
      const parsed = JSON.parse(raw) as Partial<AuthResponse>;
      return typeof parsed.accessToken === 'string' && typeof parsed.refreshToken === 'string'
        ? (parsed as AuthResponse)
        : null;
    } catch {
      return null;
    }
  }
}