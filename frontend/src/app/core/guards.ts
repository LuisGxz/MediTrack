import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from './auth.service';
import { UserDto } from './models';

export const authGuard: CanActivateFn = async () => {
  const auth = inject(AuthService);
  const router = inject(Router);

  if (auth.accessToken) return true;
  if (await auth.tryRefresh()) return true;

  return router.createUrlTree(['/auth/login']);
};

/** Restricts a route to specific roles; others land on their own dashboard. */
export function roleGuard(...roles: UserDto['role'][]): CanActivateFn {
  return async () => {
    const auth = inject(AuthService);
    const router = inject(Router);

    if (!auth.accessToken && !(await auth.tryRefresh()))
      return router.createUrlTree(['/auth/login']);

    const role = auth.role();
    return role !== null && roles.includes(role)
      ? true
      : router.createUrlTree(['/dashboard']);
  };
}
