import { Component, computed, HostListener, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { MsalService } from '@azure/msal-angular';
import { CurrentUserApi } from '../../../features/auth/current-user-api';
import { APPLICATION_ROLE_LABELS, ApplicationRole } from '../../../features/auth/data-access/models/application-role';
import { APPLICATION_PERMISSIONS } from '../../../features/auth/authorization/application-permission';

@Component({
  selector: 'app-navbar',
  standalone: true,
  imports: [
    RouterLink,
    RouterLinkActive,
  ],
  templateUrl: './navbar.html',
})
export class NavbarComponent {
  private readonly authService = inject(MsalService);
  readonly currentUserApi = inject(CurrentUserApi);
  readonly isLogoutInProgress = signal(false);
  readonly isMenuOpen = signal(false);
  readonly canViewDashboard = computed(() => this.currentUserApi.canViewDashboard());
  readonly canViewAssets = computed(() => this.currentUserApi.canViewAssets());
  readonly canViewEmployees = computed(() => this.currentUserApi.canViewEmployees());

  /** The "Felhasználók" menu holds the employee and the application user list. */
  readonly canViewUsersMenu = computed(() =>
    this.currentUserApi.hasPermission(APPLICATION_PERMISSIONS.employeesReadAll) ||
    this.currentUserApi.canManageUsers()
  );

  readonly canManageAssets = computed(() =>
    this.currentUserApi.canManageAssets()
  );

  readonly canManageStores = computed(() =>
    this.currentUserApi.canManageStores()
  );

  readonly canManageUsers = computed(() =>
    this.currentUserApi.canManageUsers()
  );

  readonly canViewVendors = computed(() =>
    this.currentUserApi.canManageAssets()
  );

  readonly canViewServiceCases = computed(() => {
    const currentUser = this.currentUserApi.currentUser();

    return currentUser?.isActive === true &&
      this.currentUserApi.hasAnyPermission([
        APPLICATION_PERMISSIONS.serviceCasesReadAll,
        APPLICATION_PERMISSIONS.serviceCasesReadOwnStore,
      ]);
  });

  readonly canViewInventories = computed(() =>
    this.currentUserApi.currentUser()?.isActive === true &&
    this.currentUserApi.canViewInventories()
  );

  /**
   * Determines whether the current user can access
   * the application settings module.
   */
  readonly canViewSettings = computed(() => {
    const currentUser = this.currentUserApi.currentUser();

    return currentUser?.isActive === true &&
      this.currentUserApi.hasAnyPermission([
        APPLICATION_PERMISSIONS.serviceCasesManageAll,
      ]);
  });

  toggleMenu(): void {
    this.isMenuOpen.update(open => !open);
  }

  @HostListener('document:keydown.escape')
  closeMenu(): void {
    this.isMenuOpen.set(false);
  }

  logout(): void {
    if (this.isLogoutInProgress()) {
      return;
    }

    this.isLogoutInProgress.set(true);

    const activeAccount =
      this.authService.instance.getActiveAccount();

    this.currentUserApi.clear();

    this.authService.logoutRedirect({
      account: activeAccount ?? undefined,
    }).subscribe({
      error: error => {
        console.error(
          'The user could not be signed out.',
          error
        );

        this.isLogoutInProgress.set(false);
      },
    });
  }

  getRoleLabel(role: ApplicationRole): string {
    return APPLICATION_ROLE_LABELS[role];
  }
}