import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';

import { NotifyService } from './notify.service';

// Shows a toast for the failures a screen can't do anything about.
// 400 and 404 are left to the screen, which knows the context. 401 is handled by the JWT interceptor.
export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const notify = inject(NotifyService);
  if (req.url.includes('/auth/logout')) return next(req);

  return next(req).pipe(
    catchError((error: HttpErrorResponse) => {
      if (error.status === 0) {
        notify.error('Cannot reach the server. Check your connection and try again.');
      } else if (error.status === 403) {
        notify.error('You do not have permission to do that.');
      } else if (error.status === 409) {
        notify.error('This record was changed by someone else. Reload it and try again.');
      } else if (error.status >= 500) {
        notify.error('Something went wrong on the server. Please try again.');
      }
      return throwError(() => error);
    }),
  );
};