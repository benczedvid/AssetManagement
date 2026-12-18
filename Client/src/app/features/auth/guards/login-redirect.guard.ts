import { inject } from '@angular/core';
import { CanActivateFn, Router, UrlTree } from '@angular/router';
import { MsalBroadcastService, MsalService } from '@azure/msal-angular';
import { InteractionStatus } from '@azure/msal-browser';
import { filter, map, Observable, take } from 'rxjs';

/** The page a signed-in user lands on after login. */
export const POST_LOGIN_ROUTE = '/dashboard';

/**
 * Keeps signed-in users off the login page.
 *
 * MSAL returns to the page that started the login redirect, which is /login.
 * Without this guard the user stays on the login screen after a successful
 * sign-in. The guard waits until MSAL has finished processing the redirect
 * response, then sends a user who has an account to the dashboard.
 */
export const loginRedirectGuard: CanActivateFn = (): Observable<boolean | UrlTree> => {
  const authService = inject(MsalService);
  const msalBroadcastService = inject(MsalBroadcastService);
  const router = inject(Router);

  return msalBroadcastService.inProgress$.pipe(
    filter(status => status === InteractionStatus.None),
    take(1),
    map(() =>
      authService.instance.getAllAccounts().length > 0
        ? router.parseUrl(POST_LOGIN_ROUTE)
        : true
    )
  );
};
