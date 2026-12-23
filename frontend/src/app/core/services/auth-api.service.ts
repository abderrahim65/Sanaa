import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { inject, Injectable, signal } from '@angular/core';
import { firstValueFrom, Observable, of, switchMap, tap, catchError, map } from 'rxjs';
import { AuthUser, LoginRequest, RegisterRequest } from '../models/auth';

@Injectable({ providedIn: 'root' })
export class AuthApiService {
  private readonly http = inject(HttpClient);

  readonly user = signal<AuthUser | null>(null);
  readonly sessionError = signal('');

  get isClient(): boolean {
    return this.user()?.roles.includes('Client') ?? false;
  }

  get isStaff(): boolean {
    const roles = this.user()?.roles ?? [];
    return roles.includes('Artisan') || roles.includes('Admin');
  }

  get isAdmin(): boolean {
    return this.user()?.roles.includes('Admin') ?? false;
  }

  loadSession(): Promise<void> {
    return firstValueFrom(this.http.get<AuthUser>('/api/auth/me', { withCredentials: true }).pipe(
      tap((user) => {
        this.user.set(user);
        this.sessionError.set('');
      }),
      catchError((error: unknown) => {
        this.user.set(null);
        if (error instanceof HttpErrorResponse && error.status === 401) {
          this.sessionError.set('');
        } else {
          this.sessionError.set('La session ne peut pas être vérifiée pour le moment.');
        }
        return of(null);
      }),
      map(() => undefined),
    ));
  }

  login(request: LoginRequest): Observable<AuthUser> {
    return this.withCsrf('/api/auth/login', request);
  }

  register(request: RegisterRequest): Observable<AuthUser> {
    return this.withCsrf('/api/auth/register', request);
  }

  logout(): Observable<void> {
    return this.http.post<void>('/api/auth/logout', {}, { withCredentials: true }).pipe(
      tap(() => this.user.set(null)),
    );
  }

  private withCsrf(url: string, request: object): Observable<AuthUser> {
    return this.http.get<void>('/api/auth/csrf', { withCredentials: true }).pipe(
      switchMap(() => this.http.post<AuthUser>(url, request, { withCredentials: true })),
      tap((user) => {
        this.user.set(user);
        this.sessionError.set('');
      }),
    );
  }
}
