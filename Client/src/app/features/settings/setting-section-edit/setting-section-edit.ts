import { ChangeDetectionStrategy, Component, computed, DestroyRef, inject, input, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { DatePipe, NgTemplateOutlet } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { filter, finalize, switchMap } from 'rxjs';
import { COMMA, ENTER } from '@angular/cdk/keycodes';
import { MatButtonModule } from '@angular/material/button';
import { MatButtonToggleModule } from '@angular/material/button-toggle';
import { MatCardModule } from '@angular/material/card';
import { MatDialog, MatDialogModule } from '@angular/material/dialog';
import { MatDividerModule } from '@angular/material/divider';
import { MatTooltipModule } from '@angular/material/tooltip';
import { MatChipInputEvent, MatChipsModule } from '@angular/material/chips';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelectModule } from '@angular/material/select';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';
import { SettingsApi } from '../data-access/settings-api';
import {
  CRON_DAYS,
  CronDay,
  ScheduleValue,
  SettingField,
  SettingSection,
  SettingValue,
  UpdateSettingSectionRequest,
} from '../data-access/settings-models';
import { CurrentUserApi } from '../../auth/current-user-api';
import { APPLICATION_PERMISSIONS } from '../../auth/authorization/application-permission';
import { SettingsNotifications } from '../shared/settings-notifications';
import { RunNowConfirmDialog, RunNowConfirmDialogData } from '../shared/run-now-confirm-dialog';

const ALL_DAYS: CronDay[] = CRON_DAYS.map(day => day.value);
const WEEKDAYS: CronDay[] = ['MON', 'TUE', 'WED', 'THU', 'FRI'];
const TIME_ZONES = ['Europe/Budapest', 'UTC'];

interface FieldGroup {
  name: string;
  fields: SettingField[];
}

/**
 * Shows and edits one settings section (one report, the inventory notifications,
 * the user or the Intune synchronization). Users without Settings.Manage see it read-only.
 *
 * The section comes from the `section` input, the `:section` route parameter or the
 * `section` route data. Content placed inside the element is shown under the page header.
 */
@Component({
  selector: 'app-setting-section-edit',
  standalone: true,
  imports: [
    DatePipe,
    FormsModule,
    NgTemplateOutlet,
    RouterLink,
    MatButtonModule,
    MatButtonToggleModule,
    MatCardModule,
    MatChipsModule,
    MatDialogModule,
    MatDividerModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressSpinnerModule,
    MatSelectModule,
    MatSlideToggleModule,
    MatTooltipModule,
  ],
  templateUrl: './setting-section-edit.html',
  styleUrls: ['../shared/settings-page.css', './setting-section-edit.css'],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SettingSectionEdit implements OnInit {
  private readonly api = inject(SettingsApi);
  private readonly route = inject(ActivatedRoute);
  private readonly notifications = inject(SettingsNotifications);
  private readonly dialog = inject(MatDialog);
  private readonly destroyRef = inject(DestroyRef);
  private readonly currentUserApi = inject(CurrentUserApi);

  /** The section to show, when the page is embedded in another page (for example Intune). */
  readonly sectionInput = input<string | undefined>(undefined, { alias: 'section' });

  readonly separatorKeys = [ENTER, COMMA] as const;
  readonly days = CRON_DAYS;
  readonly timeZones = TIME_ZONES;

  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly running = signal(false);
  readonly loadFailed = signal(false);
  readonly conflict = signal(false);

  readonly section = signal<SettingSection | null>(null);
  readonly values = signal<Record<string, SettingValue>>({});
  readonly errors = signal<Record<string, string[]>>({});

  private readonly originalValues = signal<string>('');

  readonly canManage = computed(() =>
    this.currentUserApi.currentUser() !== null &&
    this.currentUserApi.hasPermission(APPLICATION_PERMISSIONS.settingsManage));

  readonly groups = computed<FieldGroup[]>(() => {
    const groups: FieldGroup[] = [];

    for (const field of this.section()?.fields ?? []) {
      let group = groups.find(item => item.name === field.group);

      if (!group) {
        group = { name: field.group, fields: [] };
        groups.push(group);
      }

      group.fields.push(field);
    }

    return groups;
  });

  readonly isDirty = computed(() => JSON.stringify(this.values()) !== this.originalValues());


  readonly isExternalApplication = computed(() =>
    this.section()?.kind === 'UserSynchronization' || this.section()?.kind === 'MdmSynchronization');

  readonly backLink = computed(() => {
    if (this.section()?.kind === 'ScheduledEmail') {
      return '/settings/scheduled-emails';
    }

    return this.isExternalApplication() ? '/settings/external-apps' : '/settings';
  });

  readonly eyebrow = computed(() => {
    if (this.section()?.kind === 'ScheduledEmail') {
      return 'Ütemezett e-mailek';
    }

    return this.isExternalApplication() ? 'Külső alkalmazások' : 'Beállítások';
  });

  private sectionName = '';

  ngOnInit(): void {
    this.sectionName = this.sectionInput()
      ?? this.route.snapshot.paramMap.get('section')
      ?? this.route.snapshot.data['section'];
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.loadFailed.set(false);
    this.conflict.set(false);
    this.errors.set({});

    this.api.getSection(this.sectionName)
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: section => this.applySection(section),
        error: () => {
          this.loadFailed.set(true);
          this.notifications.error('A beállítások nem tölthetők be.');
        },
      });
  }

  value<T extends SettingValue>(field: SettingField): T {
    return this.values()[field.key] as T;
  }

  scheduleValue(field: SettingField): ScheduleValue {
    return this.value<ScheduleValue>(field);
  }

  listValue(field: SettingField): string[] {
    return this.value<string[]>(field) ?? [];
  }

  setValue(field: SettingField, value: SettingValue): void {
    this.values.update(values => ({ ...values, [field.key]: value }));
    this.clearError(field.key);
  }

  fieldErrors(field: SettingField): string[] {
    return this.errors()[field.key] ?? [];
  }

  // Lists ----------------------------------------------------------------

  addListItem(field: SettingField, event: MatChipInputEvent): void {
    const text = (event.value ?? '').trim();

    if (text) {
      const list = this.value<string[]>(field) ?? [];

      if (!list.some(item => item.toLowerCase() === text.toLowerCase())) {
        this.setValue(field, [...list, text]);
      }
    }

    event.chipInput.clear();
  }

  removeListItem(field: SettingField, item: string): void {
    this.setValue(field, (this.value<string[]>(field) ?? []).filter(value => value !== item));
  }

  // Schedules ------------------------------------------------------------

  isCustomSchedule(field: SettingField): boolean {
    const schedule = this.value<ScheduleValue>(field);

    return !!schedule && schedule.time === null;
  }

  setScheduleDays(field: SettingField, selected: CronDay[]): void {
    const days = ALL_DAYS.filter(day => selected.includes(day));

    this.setValue(field, { ...this.value<ScheduleValue>(field), days });
  }

  setDays(field: SettingField, preset: 'all' | 'weekdays'): void {
    this.setValue(field, { ...this.value<ScheduleValue>(field), days: preset === 'all' ? [...ALL_DAYS] : [...WEEKDAYS] });
  }

  setTime(field: SettingField, time: string): void {
    this.setValue(field, { ...this.value<ScheduleValue>(field), time: time || null });
  }

  /** Replaces a custom (cron) schedule with an editable daily one. */
  convertToSimpleSchedule(field: SettingField): void {
    this.setValue(field, { time: '07:00', days: [...ALL_DAYS], customCron: null, description: '' });
  }

  describeSchedule(field: SettingField): string {
    const schedule = this.value<ScheduleValue>(field);

    if (!schedule || schedule.time === null) {
      return schedule?.description ?? '';
    }

    if (schedule.days.length === 0) {
      return 'Nincs kiválasztott nap – a riport nem fut.';
    }

    const time = schedule.time;

    if (schedule.days.length === 7) {
      return `Naponta ${time}`;
    }

    if (schedule.days.length === 5 && WEEKDAYS.every(day => schedule.days.includes(day))) {
      return `Hétköznap ${time}`;
    }

    const names = CRON_DAYS.filter(day => schedule.days.includes(day.value)).map(day => day.label.toLowerCase());

    return `${names.join(', ')} ${time}`.replace(/^./, letter => letter.toUpperCase());
  }

  timeZoneOptions(field: SettingField): string[] {
    const current = this.value<string>(field);

    return current && !this.timeZones.includes(current) ? [current, ...this.timeZones] : this.timeZones;
  }

  // Save / run -------------------------------------------------------------

  save(): void {
    const section = this.section();

    if (!section || this.saving()) {
      return;
    }

    const request: UpdateSettingSectionRequest = { version: section.version, values: {} };

    for (const field of section.fields) {
      const value = this.values()[field.key];

      if (field.type === 'Schedule') {
        const schedule = value as ScheduleValue;
        request.values[field.key] = schedule.time === null
          ? { customCron: schedule.customCron ?? '' }
          : { time: schedule.time, days: schedule.days };
      } else {
        request.values[field.key] = value;
      }
    }

    this.saving.set(true);
    this.errors.set({});

    this.api.updateSection(section.name, request)
      .pipe(
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: updated => {
          this.applySection(updated);
          this.notifications.success('A beállítások mentve, és már érvényesek.');
        },
        error: (error: HttpErrorResponse) => this.handleSaveError(error),
      });
  }

  runNow(): void {
    const section = this.section();

    if (!section || this.isDirty()) {
      return;
    }

    const testMode = section.fields.some(field => field.key.endsWith(':TestMode') && field.value === true);

    this.dialog
      .open<RunNowConfirmDialog, RunNowConfirmDialogData, boolean>(RunNowConfirmDialog, {
        data: { title: section.title, testMode },
        width: '480px',
        maxWidth: '94vw',
        ariaLabelledBy: 'run-now-confirmation-title',
      })
      .afterClosed()
      .pipe(
        filter(confirmed => confirmed === true),
        switchMap(() => {
          this.running.set(true);
          return this.api.runNow(section.name).pipe(finalize(() => this.running.set(false)));
        }),
        takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => this.notifications.success(`A(z) „${section.title}” futtatása elindult.`),
        error: () => this.notifications.error('A futtatás nem indult el.'),
      });
  }

  private applySection(section: SettingSection): void {
    const values: Record<string, SettingValue> = {};

    for (const field of section.fields) {
      values[field.key] = field.value;
    }

    this.section.set(section);
    this.values.set(values);
    this.originalValues.set(JSON.stringify(values));
  }

  private handleSaveError(error: HttpErrorResponse): void {
    if (error.status === 409) {
      this.conflict.set(true);
      this.notifications.warning('A beállításokat közben más módosította. Töltsd be újra az oldalt, és ismételd meg a módosítást.');
      return;
    }

    if (error.status === 400 && error.error?.errors) {
      const errors = error.error.errors as Record<string, string[]>;
      this.errors.set(errors);

      // Errors that belong to no field (for example a rule that spans several settings) are shown in the snackbar.
      const general = errors[''] ?? [];
      this.notifications.error(general.length > 0
        ? general.join(' ')
        : 'Egy vagy több érték hibás. Javítsd a pirossal jelölt mezőket.');
      return;
    }

    this.notifications.error('A mentés nem sikerült.');
  }

  private clearError(key: string): void {
    if (this.errors()[key] || this.errors()['']) {
      this.errors.update(errors => {
        const copy = { ...errors };
        delete copy[key];
        delete copy[''];
        return copy;
      });
    }
  }
}
