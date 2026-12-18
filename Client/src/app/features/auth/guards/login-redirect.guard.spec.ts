import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, Router, RouterStateSnapshot, UrlTree } from '@angular/router';
import { MsalBroadcastService, MsalService } from '@azure/msal-angular';
import { AccountInfo, InteractionStatus } from '@azure/msal-browser';
import { BehaviorSubject, firstValueFrom, Observable } from 'rxjs';

import { loginRedirectGuard } from './login-redirect.guard';

describe('loginRedirectGuard', () => {
  let inProgress$: BehaviorSubject<InteractionStatus>;
  let accounts: AccountInfo[];

  beforeEach(() => {
    inProgress$ = new BehaviorSubject<InteractionStatus>(InteractionStatus.None);
    accounts = [];

    TestBed.configureTestingModule({
      providers: [
        { provide: MsalBroadcastService, useValue: { inProgress$ } },
        { provide: MsalService, useValue: { instance: { getAllAccounts: () => accounts } } },
      ],
    });
  });

  function runGuard(): Observable<boolean | UrlTree> {
    return TestBed.runInInjectionContext(
      () => loginRedirectGuard({} as ActivatedRouteSnapshot, {} as RouterStateSnapshot)
    ) as Observable<boolean | UrlTree>;
  }

  it('shows the login page when nobody is signed in', async () => {
    expect(await firstValueFrom(runGuard())).toBeTrue();
  });

  it('sends a signed-in user to the dashboard', async () => {
    accounts = [{ homeAccountId: 'id' } as AccountInfo];

    const result = await firstValueFrom(runGuard());

    expect(TestBed.inject(Router).serializeUrl(result as UrlTree)).toBe('/dashboard');
  });

  it('waits until MSAL has finished handling the redirect', () => {
    inProgress$.next(InteractionStatus.HandleRedirect);
    accounts = [{ homeAccountId: 'id' } as AccountInfo];

    let result: boolean | UrlTree | undefined;
    runGuard().subscribe(value => (result = value));

    expect(result).toBeUndefined();

    inProgress$.next(InteractionStatus.None);

    expect(result instanceof UrlTree).toBeTrue();
  });
});
