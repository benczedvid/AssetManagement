import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import {
  RouterLink,
  RouterLinkActive,
  RouterOutlet,
} from '@angular/router';
import { CurrentUserApi } from '../../auth/current-user-api';
import { APPLICATION_PERMISSIONS } from '../../auth/authorization/application-permission';

@Component({
  selector: 'app-settings-layout',
  standalone: true,
  imports: [
    RouterLink,
    RouterLinkActive,
    RouterOutlet,
  ],
  templateUrl: './settings-layout.html',
  styleUrl: './settings-layout.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SettingsLayout {
  private readonly currentUserApi = inject(CurrentUserApi);

  readonly canViewApplicationSettings = computed(() =>
    this.currentUserApi.currentUser() !== null &&
    this.currentUserApi.hasPermission(APPLICATION_PERMISSIONS.settingsRead));

  readonly canViewServiceDesk = computed(() =>
    this.currentUserApi.currentUser() !== null &&
    this.currentUserApi.hasPermission(APPLICATION_PERMISSIONS.serviceCasesManageAll));
}
