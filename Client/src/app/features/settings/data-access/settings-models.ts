export type SettingSectionKind = 'ScheduledEmail' | 'UserSynchronization' | 'MdmSynchronization';

export type SettingValueType =
  | 'Boolean'
  | 'Integer'
  | 'Text'
  | 'EmailAddress'
  | 'EmailAddressList'
  | 'TextList'
  | 'Url'
  | 'TimeZone'
  | 'Schedule'
  | 'IntervalMinutes';

export type CronDay = 'MON' | 'TUE' | 'WED' | 'THU' | 'FRI' | 'SAT' | 'SUN';

/** A simplified schedule: a time of day on selected days of the week. */
export interface ScheduleValue {
  /** HH:mm, or null when the stored schedule is a custom cron expression. */
  time: string | null;
  days: CronDay[];
  /** The cron expression, if it cannot be shown as a simplified schedule. */
  customCron: string | null;
  description: string;
}

export type SettingValue = boolean | number | string | string[] | ScheduleValue | null;

export interface SettingSectionSummary {
  name: string;
  kind: SettingSectionKind;
  title: string;
  description: string;
  enabled: boolean;
  scheduleDescription: string;
  testMode: boolean | null;
  nextRunAtUtc: string | null;
  lastModifiedAtUtc: string | null;
  lastModifiedBy: string | null;
}

export interface SettingField {
  key: string;
  label: string;
  description: string | null;
  type: SettingValueType;
  group: string;
  value: SettingValue;
}

export interface SettingSection {
  name: string;
  kind: SettingSectionKind;
  title: string;
  description: string;
  version: string;
  enabled: boolean;
  scheduleDescription: string;
  canRunNow: boolean;
  nextRunAtUtc: string | null;
  lastModifiedAtUtc: string | null;
  lastModifiedBy: string | null;
  fields: SettingField[];
}

export interface UpdateSettingSectionRequest {
  version: string;
  values: Record<string, SettingValue | { time: string; days: CronDay[] } | { customCron: string }>;
}

export interface SettingChange {
  id: string;
  key: string;
  sectionName: string;
  sectionTitle: string;
  fieldLabel: string;
  oldValue: string;
  newValue: string;
  changedAtUtc: string;
  changedBy: string;
}

export interface SettingChangesPage {
  items: SettingChange[];
  totalCount: number;
  page: number;
  pageSize: number;
}

export const CRON_DAYS: readonly { value: CronDay; label: string; shortLabel: string }[] = [
  { value: 'MON', label: 'Hétfő', shortLabel: 'H' },
  { value: 'TUE', label: 'Kedd', shortLabel: 'K' },
  { value: 'WED', label: 'Szerda', shortLabel: 'Sze' },
  { value: 'THU', label: 'Csütörtök', shortLabel: 'Cs' },
  { value: 'FRI', label: 'Péntek', shortLabel: 'P' },
  { value: 'SAT', label: 'Szombat', shortLabel: 'Szo' },
  { value: 'SUN', label: 'Vasárnap', shortLabel: 'V' },
];

export const USER_SYNCHRONIZATION_SECTION = 'EntraUserSynchronization';

export const MDM_SYNCHRONIZATION_SECTION = 'Mdm:Synchronization';

/** The state of the MDM (Intune) integration and of its last device synchronization. */
export interface MdmSynchronizationStatus {
  /** Intune, or None when the integration is turned off in the server configuration. */
  provider: string;
  integrationEnabled: boolean;
  scheduledSynchronizationEnabled: boolean;
  intervalMinutes: number;
  isRunning: boolean;
  /** When the last run finished, with a UTC offset (shown in local time). */
  lastRunAtUtc: string | null;
  lastRunSucceeded: boolean | null;
  /** Who started the last run, or null for the automatic run. */
  lastRunStartedBy: string | null;
  lastErrorMessage: string | null;
  lastSuccessfulRunAtUtc: string | null;
  deviceCount: number;
  linkedAssetCount: number;
  unlinkedAssetCount: number;
  updatedAssetCount: number;
}
