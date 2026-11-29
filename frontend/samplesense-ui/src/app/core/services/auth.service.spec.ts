import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { AuthService } from './auth.service';

const user = { id: 'u1', email: 'tech@samplesense.test', fullName: 'Lab Tech', roles: ['LabTechnician'] };

function setup(): { auth: AuthService; http: HttpTestingController } {
  TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([{ path: '**', children: [] }])] });
  return { auth: TestBed.inject(AuthService), http: TestBed.inject(HttpTestingController) };
}

describe('AuthService', () => {
  beforeEach(() => sessionStorage.clear());
  afterEach(() => sessionStorage.clear());

  it('stores the session in sessionStorage after login', () => {
    const { auth, http } = setup();
    auth.login({ email: user.email, password: 'x' }).subscribe();
    http.expectOne('/api/auth/login').flush({
      accessToken: 'token-123', expiresAtUtc: new Date(Date.now() + 3_600_000).toISOString(), user,
    });

    expect(auth.isAuthenticated()).toBe(true);
    expect(auth.token).toBe('token-123');
    expect(sessionStorage.getItem('samplesense.session')).toContain('token-123');
  });

  it('checks roles', () => {
    const { auth, http } = setup();
    auth.login({ email: user.email, password: 'x' }).subscribe();
    http.expectOne('/api/auth/login').flush({ accessToken: 't', expiresAtUtc: new Date(Date.now() + 60_000).toISOString(), user });

    expect(auth.hasAnyRole(['LabTechnician', 'Admin'])).toBe(true);
    expect(auth.hasAnyRole(['Admin'])).toBe(false);
  });

  it('does not restore an expired session', () => {
    sessionStorage.setItem('samplesense.session', JSON.stringify({
      accessToken: 'old', expiresAtUtc: new Date(Date.now() - 1000).toISOString(), user,
    }));
    const { auth } = setup();

    expect(auth.isAuthenticated()).toBe(false);
    expect(sessionStorage.getItem('samplesense.session')).toBeNull();
  });

  it('clears the session on logout', () => {
    const { auth, http } = setup();
    auth.login({ email: user.email, password: 'x' }).subscribe();
    http.expectOne('/api/auth/login').flush({ accessToken: 't', expiresAtUtc: new Date(Date.now() + 60_000).toISOString(), user });

    auth.logout();

    expect(auth.isAuthenticated()).toBe(false);
    expect(sessionStorage.getItem('samplesense.session')).toBeNull();
  });
});
