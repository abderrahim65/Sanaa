import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthApiService } from '../services/auth-api.service';

export const requireAuth: CanActivateFn = (_route, state) => {
  const auth = inject(AuthApiService);
  if (auth.user()) return true;

  return inject(Router).createUrlTree(['/connexion'], {
    queryParams: { returnUrl: state.url },
  });
};

export const requireClient: CanActivateFn = () => {
  const auth = inject(AuthApiService);
  if (auth.isClient) return true;

  return inject(Router).createUrlTree([auth.user() ? '/catalogue' : '/connexion']);
};

export const requireStaff: CanActivateFn = () => {
  const auth = inject(AuthApiService);
  if (auth.isStaff) return true;

  return inject(Router).createUrlTree([auth.user() ? '/catalogue' : '/connexion']);
};

export const requireAdmin: CanActivateFn = () => {
  const auth = inject(AuthApiService);
  if (auth.isAdmin) return true;

  return inject(Router).createUrlTree([auth.user() ? '/catalogue' : '/connexion']);
};
