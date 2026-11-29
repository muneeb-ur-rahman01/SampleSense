import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../services/auth.service';

/**
 * Requires one of the roles listed in the route's data.roles.
 * This only hides screens; the API enforces the same rules on every request.
 */
export const roleGuard: CanActivateFn = (route) => {
  const roles = (route.data['roles'] as readonly string[] | undefined) ?? [];
  return inject(AuthService).hasAnyRole(roles) ? true : inject(Router).createUrlTree(['/forbidden']);
};
