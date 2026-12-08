import { ChangeDetectionStrategy, Component, computed, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  NavigationEnd,
  Router,
  RouterLink,
  RouterLinkActive,
  RouterOutlet,
} from '@angular/router';
import { filter } from 'rxjs';
import { CurrentUserApi } from '../../auth/current-user-api';
import { APPLICATION_PERMISSIONS } from '../../auth/authorization/application-permission';
import { EXTERNAL_APPLICATIONS } from '../external-apps/external-apps';

const EXTERNAL_APPS_URL = '/settings/external-apps';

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
  private readonly router = inject(Router);

  readonly canViewApplicationSettings = computed(() =>
    this.currentUserApi.currentUser() !== null &&
    this.currentUserApi.hasPermission(APPLICATION_PERMISSIONS.settingsRead));

  /** The items of the collapsible "Külső alkalmazások" menu that the user can open. */
  readonly externalApplications = computed(() =>
    this.currentUserApi.currentUser() === null
      ? []
      : EXTERNAL_APPLICATIONS.filter(application => this.currentUserApi.hasPermission(application.permission)));

  readonly externalAppsExpanded = signal(this.isExternalAppsUrl(this.router.url));

  constructor() {
    // Opening an external application (also from the dashboard) opens its menu group.
    this.router.events
      .pipe(
        filter((event): event is NavigationEnd => event instanceof NavigationEnd),
        takeUntilDestroyed(inject(DestroyRef)))
      .subscribe(event => {
        if (this.isExternalAppsUrl(event.urlAfterRedirects)) {
          this.externalAppsExpanded.set(true);
        }
      });
  }

  toggleExternalApps(): void {
    this.externalAppsExpanded.update(expanded => !expanded);
  }

  private isExternalAppsUrl(url: string): boolean {
    return url === EXTERNAL_APPS_URL || url.startsWith(`${EXTERNAL_APPS_URL}/`) || url.startsWith(`${EXTERNAL_APPS_URL}?`);
  }
}
