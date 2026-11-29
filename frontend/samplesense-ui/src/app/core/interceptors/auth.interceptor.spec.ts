import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { AuthService } from '../services/auth.service';
import { authInterceptor } from './auth.interceptor';

describe('authInterceptor', () => {
  let http: HttpClient;
  let backend: HttpTestingController;
  let auth: AuthService;

  beforeEach(() => {
    sessionStorage.setItem('samplesense.session', JSON.stringify({
      accessToken: 'abc', expiresAtUtc: new Date(Date.now() + 60_000).toISOString(),
      user: { id: '1', email: 'a@b.c', fullName: 'A', roles: ['Viewer'] },
    }));
    TestBed.configureTestingModule({
      providers: [provideHttpClient(withInterceptors([authInterceptor])), provideHttpClientTesting(), provideRouter([{ path: '**', children: [] }])],
    });
    http = TestBed.inject(HttpClient);
    backend = TestBed.inject(HttpTestingController);
    auth = TestBed.inject(AuthService);
  });

  afterEach(() => sessionStorage.clear());

  it('adds the bearer token to API calls', () => {
    http.get('/api/specimens').subscribe();
    expect(backend.expectOne('/api/specimens').request.headers.get('Authorization')).toBe('Bearer abc');
  });

  it('does not send the token to the login endpoint or to other hosts', () => {
    http.post('/api/auth/login', {}).subscribe();
    http.get('https://example.org/data').subscribe();
    expect(backend.expectOne('/api/auth/login').request.headers.has('Authorization')).toBe(false);
    expect(backend.expectOne('https://example.org/data').request.headers.has('Authorization')).toBe(false);
  });

  it('signs the user out when the API returns 401', () => {
    http.get('/api/dashboard').subscribe({ error: () => undefined });
    backend.expectOne('/api/dashboard').flush(null, { status: 401, statusText: 'Unauthorized' });
    expect(auth.isAuthenticated()).toBe(false);
  });
});
