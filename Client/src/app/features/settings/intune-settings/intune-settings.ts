import { ChangeDetectionStrategy, Component, computed, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { finalize } from 'rxjs';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDividerModule } from '@angular/material/divider';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatTooltipModule } from '@angular/material/tooltip';
import { SettingsApi } from '../data-access/settings-api';
import { MDM_SYNCHRONIZATION_SECTION, MdmSynchronizationStatus } from '../data-access/settings-models';
import { SettingSectionEdit } from '../setting-section-edit/setting-section-edit';
import { SettingsNotifications } from '../shared/settings-notifications';
import { CurrentUserApi } from '../../auth/current-user-api';
import { APPLICATION_PERMISSIONS } from '../../auth/authorization/application-permission';

/**
 * The Intune integration under "Külső alkalmazások": the state and time of the last device
 * synchronization, the "Szinkronizálás most" button and the synchronization settings.
 */
@Component({
  selector: 'app-intune-settings',
  standalone: true,
  imports: [
    DatePipe,
    MatButtonModule,
    MatCardModule,
    MatDividerModule,
    MatIconModule,
    MatProgressSpinnerModule,
    MatTooltipModule,
    SettingSectionEdit,
  ],
  templateUrl: './intune-settings.html',
  styleUrls: ['../shared/settings-page.css', './intune-settings.css'],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class IntuneSettings implements OnInit {
  private readonly api = inject(SettingsApi);
  private readonly notifications = inject(SettingsNotifications);
  private readonly destroyRef = inject(DestroyRef);
  private readonly currentUserApi = inject(CurrentUserApi);

  readonly sectionName = MDM_SYNCHRONIZATION_SECTION;

  readonly status = signal<MdmSynchronizationStatus | null>(null);
  readonly loading = signal(true);
  readonly loadFailed = signal(false);
  readonly synchronizing = signal(false);

  readonly canManage = computed(() =>
    this.currentUserApi.currentUser() !== null &&
    this.currentUserApi.hasPermission(APPLICATION_PERMISSIONS.settingsManage));

  readonly busy = computed(() => this.synchronizing() || this.status()?.isRunning === true);

  readonly canSynchronize = computed(() => {
    const status = this.status();

    return this.canManage() && !!status && status.integrationEnabled && !status.isRunning && !this.synchronizing();
  });

  ngOnInit(): void {
    this.loadStatus();
  }

  loadStatus(): void {
    this.loading.set(true);
    this.loadFailed.set(false);

    this.api.getMdmSynchronizationStatus()
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: status => this.status.set(status),
        error: () => this.loadFailed.set(true),
      });
  }

  synchronizeNow(): void {
    if (!this.canSynchronize()) {
      return;
    }

    this.synchronizing.set(true);

    this.api.runMdmSynchronization()
      .pipe(
        finalize(() => this.synchronizing.set(false)),
        takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: status => {
          this.status.set(status);

          if (status.lastRunSucceeded) {
            this.notifications.success(
              `A szinkronizálás kész: ${status.linkedAssetCount} eszköz párosítva, ${status.updatedAssetCount} frissítve.`);
          } else {
            this.notifications.error(status.lastErrorMessage ?? 'A szinkronizálás nem sikerült.');
          }
        },
        error: (error: HttpErrorResponse) => {
          this.notifications.error(error.status === 409 && error.error?.title
            ? error.error.title
            : 'A szinkronizálás nem indult el.');
          this.loadStatus();
        },
      });
  }

  describeInterval(minutes: number): string {
    if (minutes === 24 * 60) {
      return 'naponta';
    }

    if (minutes % 60 === 0) {
      return `${minutes / 60} óránként`;
    }

    return `${minutes} percenként`;
  }
}
