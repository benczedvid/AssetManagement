import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { MatButtonModule } from '@angular/material/button';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { SettingsApi } from '../data-access/settings-api';
import { SettingSectionSummary } from '../data-access/settings-models';
import { CurrentUserApi } from '../../auth/current-user-api';
import { APPLICATION_PERMISSIONS } from '../../auth/authorization/application-permission';

/**
 * Lists the scheduled e-mails (reports and reminders) with their state and next run time.
 */
@Component({
  selector: 'app-scheduled-emails',
  standalone: true,
  imports: [DatePipe, RouterLink, MatButtonModule, MatProgressSpinnerModule, MatSnackBarModule],
  templateUrl: './scheduled-emails.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ScheduledEmails implements OnInit {
  private readonly api = inject(SettingsApi);
  private readonly snackBar = inject(MatSnackBar);
  private readonly currentUserApi = inject(CurrentUserApi);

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
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: sections => this.sections.set(sections),
        error: () => this.loadFailed.set(true),
      });
  }

  runNow(section: SettingSectionSummary): void {
    const target = section.testMode ? 'a teszt címzetteknek' : 'az éles címzetteknek';

    if (!confirm(`Biztosan elindítod most: „${section.title}”? A levél ${target} megy ki.`)) {
      return;
    }

    this.runningSection.set(section.name);

    this.api.runNow(section.name)
      .pipe(finalize(() => this.runningSection.set(null)))
      .subscribe({
        next: () => this.snackBar.open('A futtatás elindult. Az eredmény a szerver naplójában látható.', 'Bezárás', { duration: 5000 }),
        error: () => this.snackBar.open('A futtatás nem indult el.', 'Bezárás', { duration: 5000 }),
      });
  }
}
