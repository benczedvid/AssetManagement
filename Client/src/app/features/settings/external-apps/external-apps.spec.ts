import { provideRouter } from '@angular/router';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { ExternalApps } from './external-apps';
import { CurrentUserApi } from '../../auth/current-user-api';
import { APPLICATION_PERMISSIONS, ApplicationPermission } from '../../auth/authorization/application-permission';

describe('ExternalApps', () => {
  let fixture: ComponentFixture<ExternalApps>;

  const cards = () => Array.from(fixture.nativeElement.querySelectorAll('a.settings-card') as NodeListOf<HTMLAnchorElement>);

  async function create(permissions: ApplicationPermission[]): Promise<void> {
    await TestBed.configureTestingModule({
      imports: [ExternalApps],
      providers: [
        provideRouter([]),
        {
          provide: CurrentUserApi,
          useValue: {
            currentUser: () => ({ isActive: true }),
            hasPermission: (permission: ApplicationPermission) => permissions.includes(permission),
          },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(ExternalApps);
    fixture.detectChanges();
  }

  it('shows a card for each external application', async () => {
    await create([APPLICATION_PERMISSIONS.settingsRead, APPLICATION_PERMISSIONS.serviceCasesManageAll]);

    expect(cards().map(card => card.querySelector('h2')!.textContent!.trim()))
      .toEqual(['ServiceDesk Plus', 'Felhasználó-szinkron', 'Microsoft Intune']);
    expect(cards().map(card => card.getAttribute('href'))).toEqual([
      '/settings/external-apps/service-desk',
      '/settings/external-apps/user-synchronization',
      '/settings/external-apps/intune',
    ]);
  });

  it('shows only the applications the user can open', async () => {
    await create([APPLICATION_PERMISSIONS.settingsRead]);

    expect(cards().map(card => card.querySelector('h2')!.textContent!.trim()))
      .toEqual(['Felhasználó-szinkron', 'Microsoft Intune']);
  });
});
