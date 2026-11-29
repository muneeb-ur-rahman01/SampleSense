import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuthService } from '../services/auth.service';
import { NotificationService } from '../services/notification.service';

/**
 * Adds the bearer token to API requests, signs the user out on 401 (expired or revoked session)
 * and reports 403 (insufficient role) and server errors.
 */
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const auth = inject(AuthService);
  const notifications = inject(NotificationService);
  const isApi = request.url.startsWith(environment.apiUrl);
  const isLogin = request.url.endsWith('/auth/login');
  const token = auth.token;

  const authorized = isApi && token && !isLogin
    ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
    : request;

  return next(authorized).pipe(
    catchError((error: unknown) => {
      if (error instanceof HttpErrorResponse && isApi && !isLogin) {
        if (error.status === 401) {
          auth.logout('unauthorized');
        } else if (error.status === 403) {
          notifications.error('You do not have permission to perform this action.');
        } else if (error.status === 0 || error.status >= 500) {
          notifications.apiError(error, 'The server could not complete the request.');
        }
      }
      return throwError(() => error);
    }),
  );
};
