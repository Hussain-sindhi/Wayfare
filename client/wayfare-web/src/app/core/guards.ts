import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';

import { AuthService } from './auth.service';
import { NotifyService } from './notify.service';

/** Must be signed in. */
export const authGuard: CanActivateFn = (_route, state) => {
  const auth = inject(AuthService);
  const router = inject(Router);

  return auth.isAuthenticated()
    ? true
    : router.createUrlTree(['/login'], { queryParams: { returnUrl: state.url } });
};

/** For the login page: signed-in people go to the dashboard instead. */
export const guestGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  const router = inject(Router);

  return auth.isAuthenticated() ? router.createUrlTree(['/dashboard']) : true;
};

/** The route's data.roles lists who may enter (any one of them is enough). */
export const roleGuard: CanActivateFn = (route) => {
  const auth = inject(AuthService);
  const router = inject(Router);
  const notify = inject(NotifyService);

  const allowed = (route.data['roles'] as readonly string[] | undefined) ?? [];
  if (auth.hasAnyRole(...allowed)) return true;

  notify.error('You do not have access to that page.');
  return router.createUrlTree(['/dashboard']);
};