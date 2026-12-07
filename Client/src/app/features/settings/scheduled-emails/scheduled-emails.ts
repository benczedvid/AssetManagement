import { ChangeDetectionStrategy, Component, computed, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { filter, finalize, switchMap } from 'rxjs';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog, MatDialogModule } from '@angular/material/dialog';
import { MatDividerModule } from '@angular/material/divider';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatTableModule } from '@angular/material/table';
import { MatTooltipModule } from '@angular/material/tooltip';
import { SettingsApi } from '../data-access/settings-api';
import { SettingSectionSummary } from '../data-access/settings-models';
import { CurrentUserApi } from '../../auth/current-user-api';
import { APPLICATION_PERMISSIONS } from '../../auth/authorization/application-permission';
import { SettingsNotifications } from '../shared/settings-notifications';
import { RunNowConfirmDialog, RunNowConfirmDialogData } from '../shared/run-now-confirm-dialog';

/**
 * Lists the scheduled e-mails (reports and reminders) with their state and next run time.
 */
@Component({
  selector: 'app-scheduled-emails',
  standalone: true,
  imports: [
    DatePipe,
    RouterLink,
    MatButtonModule,
    MatCardModule,
    MatDialogModule,
    MatDividerModule,
    MatIconModule,
    MatProgressSpinnerModule,
    MatTableModule,
    MatTooltipModule,
  ],
  templateUrl: './scheduled-emails.html',
  styleUrls: ['../shared/settings-page.css', './scheduled-emails.css'],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ScheduledEmails implements OnInit {
  private readonly api = inject(SettingsApi);
  private readonly notifications = inject(SettingsNotifications);
  private readonly dialog = inject(MatDialog);
  private readonly destroyRef = inject(DestroyRef);
  private readonly currentUserApi = inject(CurrentUserApi);

  readonly displayedColumns = ['title', 'state', 'schedule', 'nextRun', 'modified', 'actions'];

  readonly loading = signal(true);
  readonly loadFailed = signal(false);
  readonly runningSection = signal<string | null>(null);
  readonly sections = signal<SettingSectionSummary[]>([]);

  readonly scheduledEmails = computed(() => this.sections().filter(section => section.kind === 'ScheduledEmail'));

  readonly canManage = computed(() =>
    this.currentUserApi.currentUser() !== null &&
    this.currentUserApi.hasPermission(APPLICATION_PERMISSIONS.settingsManage));

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.loadFailed.set(false);

    this.api.getSections()
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: sections => this.sections.set(sections),
        error: () => {
          this.loadFailed.set(true);
          this.notifications.error('Az ütemezések nem tölthetők be.');
        },
      });
  }

  runNow(section: SettingSectionSummary): void {
    this.dialog
      .open<RunNowConfirmDialog, RunNowConfirmDialogData, boolean>(RunNowConfirmDialog, {
        data: { title: section.title, testMode: section.testMode === true },
        width: '480px',
        maxWidth: '94vw',
        ariaLabelledBy: 'run-now-confirmation-title',
      })
      .afterClosed()
      .pipe(
        filter(confirmed => confirmed === true),
        switchMap(() => {
          this.runningSection.set(section.name);
          return this.api.runNow(section.name).pipe(finalize(() => this.runningSection.set(null)));
        }),
        takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => this.notifications.success(`A(z) „${section.title}” futtatása elindult.`),
        error: () => this.notifications.error('A futtatás nem indult el.'),
      });
  }
}
