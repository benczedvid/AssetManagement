import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { MatIconModule } from '@angular/material/icon';
import { MatListModule } from '@angular/material/list';
import { CurrentUserApi } from '../../auth/current-user-api';
import { APPLICATION_PERMISSIONS } from '../../auth/authorization/application-permission';

/**
 * Layout of the "Felhasználók" menu: a side menu to choose between the
 * employee list (HR master data) and the application user list.
 */
@Component({
  selector: 'app-users-layout',
  imports: [
    MatIconModule,
    MatListModule,
    RouterLink,
    RouterLinkActive,
    RouterOutlet,
  ],
  templateUrl: './users-layout.html',
  styleUrl: './users-layout.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class UsersLayout {
  private readonly currentUserApi = inject(CurrentUserApi);

  readonly canViewEmployees = computed(() =>
    this.currentUserApi.hasPermission(APPLICATION_PERMISSIONS.employeesReadAll)
  );

  readonly canViewApplicationUsers = computed(() =>
    this.currentUserApi.canManageUsers()
  );
}
