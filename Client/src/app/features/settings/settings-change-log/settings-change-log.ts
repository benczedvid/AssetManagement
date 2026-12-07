import { ChangeDetectionStrategy, Component, computed, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { finalize } from 'rxjs';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDividerModule } from '@angular/material/divider';
import { MatIconModule } from '@angular/material/icon';
import { MatTableModule } from '@angular/material/table';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelectModule } from '@angular/material/select';
import { SettingsApi } from '../data-access/settings-api';
import { SettingChange, SettingSectionSummary } from '../data-access/settings-models';
import { SettingsNotifications } from '../shared/settings-notifications';

/**
 * The append-only log of setting changes: who changed what, when, from what to what.
 */
@Component({
  selector: 'app-settings-change-log',
  standalone: true,
  imports: [
    DatePipe,
    FormsModule,
    MatButtonModule,
    MatCardModule,
    MatDividerModule,
    MatFormFieldModule,
    MatIconModule,
    MatPaginatorModule,
    MatProgressSpinnerModule,
    MatSelectModule,
    MatTableModule,
  ],
  templateUrl: './settings-change-log.html',
  styleUrls: ['../shared/settings-page.css', './settings-change-log.css'],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SettingsChangeLog implements OnInit {
  private readonly api = inject(SettingsApi);
  private readonly notifications = inject(SettingsNotifications);
  private readonly destroyRef = inject(DestroyRef);

  readonly displayedColumns = ['changedAt', 'changedBy', 'setting', 'oldValue', 'newValue'];

  readonly loading = signal(true);
  readonly loadFailed = signal(false);
  readonly sections = signal<SettingSectionSummary[]>([]);
  readonly changes = signal<SettingChange[]>([]);
  readonly totalCount = signal(0);
  readonly page = signal(1);
  readonly pageSize = signal(25);
  readonly sectionFilter = signal<string | null>(null);

  readonly isEmpty = computed(() => !this.loading() && this.changes().length === 0);

  ngOnInit(): void {
    this.api.getSections()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({ next: sections => this.sections.set(sections) });
    this.load();
  }

  setSection(section: string | null): void {
    this.sectionFilter.set(section);
    this.page.set(1);
    this.load();
  }

  onPage(event: PageEvent): void {
    this.page.set(event.pageIndex + 1);
    this.pageSize.set(event.pageSize);
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.loadFailed.set(false);

    this.api.getChanges(this.sectionFilter(), this.page(), this.pageSize())
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: result => {
          this.changes.set(result.items);
          this.totalCount.set(result.totalCount);
        },
        error: () => {
          this.loadFailed.set(true);
          this.notifications.error('A változásnapló nem tölthető be.');
        },
      });
  }
}
