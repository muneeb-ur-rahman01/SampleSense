import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, provideRouter, RouterStateSnapshot, UrlTree } from '@angular/router';
import { AuthService } from '../services/auth.service';
import { roleGuard } from './role.guard';

function run(roles: string[] | undefined): boolean | UrlTree {
  const route = { data: roles ? { roles } : {} } as unknown as ActivatedRouteSnapshot;
  return TestBed.runInInjectionContext(() => roleGuard(route, {} as RouterStateSnapshot)) as boolean | UrlTree;
}

describe('roleGuard', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: AuthService, useValue: { hasAnyRole: (r: string[]) => r.length === 0 || r.includes('Viewer') } }],
    });
  });

  it('allows routes without role requirements', () => expect(run(undefined)).toBe(true));
  it('allows a user with a permitted role', () => expect(run(['Viewer', 'Admin'])).toBe(true));
  it('redirects other users to /forbidden', () => {
    const result = run(['Admin']);
    expect(result instanceof UrlTree).toBe(true);
    expect((result as UrlTree).toString()).toBe('/forbidden');
  });
});
