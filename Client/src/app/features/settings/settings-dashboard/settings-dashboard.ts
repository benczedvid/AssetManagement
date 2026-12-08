import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
} from '@angular/core';

import { RouterLink } from '@angular/router';
import { CurrentUserApi } from '../../auth/current-user-api';
import { APPLICATION_PERMISSIONS } from '../../auth/authorization/application-permission';

@Component({
  selector: 'app-settings-dashboard',
  standalone: true,
  imports: [
    RouterLink,
  ],
  templateUrl: './settings-dashboard.html',
  styleUrl: './settings-dashboard.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SettingsDashboard {
  private readonly currentUserApi = inject(CurrentUserApi);

  readonly canViewApplicationSettings = computed(() =>
    this.currentUserApi.currentUser() !== null &&
    this.currentUserApi.hasPermission(APPLICATION_PERMISSIONS.settingsRead));

  readonly canViewExternalApps = computed(() =>
    this.currentUserApi.currentUser() !== null &&
    (this.currentUserApi.hasPermission(APPLICATION_PERMISSIONS.serviceCasesManageAll) ||
      this.currentUserApi.hasPermission(APPLICATION_PERMISSIONS.settingsRead)));
}
