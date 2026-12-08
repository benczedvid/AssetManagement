import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CurrentUserApi } from '../../auth/current-user-api';
import { APPLICATION_PERMISSIONS, ApplicationPermission } from '../../auth/authorization/application-permission';

export interface ExternalApplication {
  route: string;
  icon: string;
  title: string;
  description: string;
  action: string;
  permission: ApplicationPermission;
}

/**
 * The external applications (integrations) of the settings menu. The side menu and
 * the dashboard both list these, filtered by the permissions of the current user.
 */
export const EXTERNAL_APPLICATIONS: readonly ExternalApplication[] = [
  {
    route: '/settings/external-apps/service-desk',
    icon: 'sync_alt',
    title: 'ServiceDesk Plus',
    description: 'ServiceDesk-hibajegyek és feladatok szinkronizációjának felügyelete, hibák kezelése és helyreállítási előzmények megtekintése.',
    action: 'Integráció kezelése',
    permission: APPLICATION_PERMISSIONS.serviceCasesManageAll,
  },
  {
    route: '/settings/external-apps/user-synchronization',
    icon: 'sync',
    title: 'Felhasználó-szinkron',
    description: 'Az Entra ID felhasználó-szinkron be- és kikapcsolása, futási ütemezése és a vendégfelhasználók kezelése.',
    action: 'Szinkron beállításai',
    permission: APPLICATION_PERMISSIONS.settingsRead,
  },
  {
    route: '/settings/external-apps/intune',
    icon: 'phonelink_setup',
    title: 'Microsoft Intune',
    description: 'Az eszközök operációs rendszer adatainak automatikus szinkronizálása, kézi szinkronizálás és az utolsó szinkronizáció időpontja.',
    action: 'Integráció kezelése',
    permission: APPLICATION_PERMISSIONS.settingsRead,
  },
];

/**
 * The "Külső alkalmazások" dashboard: one card per external application.
 */
@Component({
  selector: 'app-external-apps',
  standalone: true,
  imports: [RouterLink],
  templateUrl: './external-apps.html',
  styleUrl: '../settings-dashboard/settings-dashboard.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ExternalApps {
  private readonly currentUserApi = inject(CurrentUserApi);

  readonly applications = computed(() =>
    this.currentUserApi.currentUser() === null
      ? []
      : EXTERNAL_APPLICATIONS.filter(application => this.currentUserApi.hasPermission(application.permission)));
}
