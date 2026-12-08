import { Component, input } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { of, Subject, throwError } from 'rxjs';

import { IntuneSettings } from './intune-settings';
import { SettingsApi } from '../data-access/settings-api';
import { MdmSynchronizationStatus } from '../data-access/settings-models';
import { SettingSectionEdit } from '../setting-section-edit/setting-section-edit';
import { SettingsNotifications } from '../shared/settings-notifications';
import { CurrentUserApi } from '../../auth/current-user-api';
import { APPLICATION_PERMISSIONS, ApplicationPermission } from '../../auth/authorization/application-permission';

@Component({
  selector: 'app-setting-section-edit',
  template: '<ng-content />',
})
class SettingSectionEditStub {
  readonly section = input<string>();
}

function status(overrides: Partial<MdmSynchronizationStatus> = {}): MdmSynchronizationStatus {
  return {
    provider: 'Intune',
    integrationEnabled: true,
    scheduledSynchronizationEnabled: true,
    intervalMinutes: 1440,
    isRunning: false,
    lastRunAtUtc: null,
    lastRunSucceeded: null,
    lastRunStartedBy: null,
    lastErrorMessage: null,
    lastSuccessfulRunAtUtc: null,
    deviceCount: 0,
    linkedAssetCount: 0,
    unlinkedAssetCount: 0,
    updatedAssetCount: 0,
    ...overrides,
  };
}

describe('IntuneSettings', () => {
  let fixture: ComponentFixture<IntuneSettings>;
  let api: jasmine.SpyObj<SettingsApi>;
  let notifications: jasmine.SpyObj<SettingsNotifications>;
  let permissions: ApplicationPermission[];

  const text = () => (fixture.nativeElement as HTMLElement).textContent!.replace(/\s+/g, ' ');
  const syncButton = () => fixture.nativeElement.querySelector('.sync-now-button') as HTMLButtonElement | null;

  async function create(initial: MdmSynchronizationStatus, granted = [APPLICATION_PERMISSIONS.settingsRead, APPLICATION_PERMISSIONS.settingsManage]): Promise<void> {
    permissions = granted;
    api = jasmine.createSpyObj<SettingsApi>('SettingsApi', ['getMdmSynchronizationStatus', 'runMdmSynchronization']);
    api.getMdmSynchronizationStatus.and.returnValue(of(initial));
    notifications = jasmine.createSpyObj<SettingsNotifications>('SettingsNotifications', ['success', 'warning', 'error']);

    TestBed.configureTestingModule({
      imports: [IntuneSettings],
      providers: [
        { provide: SettingsApi, useValue: api },
        { provide: SettingsNotifications, useValue: notifications },
        {
          provide: CurrentUserApi,
          useValue: {
            currentUser: () => ({ isActive: true }),
            hasPermission: (permission: ApplicationPermission) => permissions.includes(permission),
          },
        },
      ],
    });
    TestBed.overrideComponent(IntuneSettings, {
      remove: { imports: [SettingSectionEdit] },
      add: { imports: [SettingSectionEditStub] },
    });
    await TestBed.compileComponents();

    fixture = TestBed.createComponent(IntuneSettings);
    fixture.detectChanges();
  }

  it('embeds the settings of the Mdm:Synchronization section', async () => {
    await create(status());

    const edit = fixture.debugElement.children[0].componentInstance as SettingSectionEditStub;
    expect(edit.section()).toBe('Mdm:Synchronization');
  });

  it('shows that the synchronization has not run yet', async () => {
    await create(status());

    expect(text()).toContain('Még nem futott');
    expect(text()).toContain('Bekapcsolva, naponta');
  });

  it('shows the last synchronization time in local time', async () => {
    const lastRun = '2026-12-08T09:30:00+00:00';
    await create(status({
      lastRunAtUtc: lastRun,
      lastRunSucceeded: true,
      lastSuccessfulRunAtUtc: lastRun,
      deviceCount: 12,
      linkedAssetCount: 10,
      updatedAssetCount: 3,
    }));

    const local = new Date(lastRun);
    const pad = (value: number) => String(value).padStart(2, '0');
    const expected = `${local.getFullYear()}.${pad(local.getMonth() + 1)}.${pad(local.getDate())}. ${pad(local.getHours())}:${pad(local.getMinutes())}`;

    expect(fixture.nativeElement.querySelector('.last-sync strong').textContent.trim()).toBe(expected);
    expect(text()).toContain('Sikeres');
    expect(text()).toContain('Automatikus szinkron');
    const counts = Array.from(fixture.nativeElement.querySelectorAll('.count') as NodeListOf<HTMLElement>)
      .map(count => Array.from(count.children).map(child => child.textContent!.trim()).join(' '));
    expect(counts).toEqual(['12 Intune eszköz', '10 párosított eszköz', '3 frissített OS adat', '0 leválasztott eszköz']);
  });

  it('shows the error of a failed run and the last successful run', async () => {
    await create(status({
      lastRunAtUtc: '2026-12-08T09:30:00+00:00',
      lastRunSucceeded: false,
      lastRunStartedBy: 'Teszt Elek',
      lastErrorMessage: 'A(z) Intune elutasította a kérést (HTTP 403).',
      lastSuccessfulRunAtUtc: '2026-12-07T02:00:00+00:00',
    }));

    expect(text()).toContain('Sikertelen');
    expect(text()).toContain('HTTP 403');
    expect(text()).toContain('Utolsó sikeres szinkronizáció');
    expect(text()).toContain('Teszt Elek');
  });

  it('runs the synchronization now and shows the new time', async () => {
    await create(status());
    const response = new Subject<MdmSynchronizationStatus>();
    api.runMdmSynchronization.and.returnValue(response);

    syncButton()!.click();
    fixture.detectChanges();

    expect(api.runMdmSynchronization).toHaveBeenCalledTimes(1);
    expect(syncButton()!.disabled).toBeTrue();
    expect(syncButton()!.textContent).toContain('Szinkronizálás…');

    response.next(status({
      lastRunAtUtc: '2026-12-08T10:00:00+00:00',
      lastRunSucceeded: true,
      lastRunStartedBy: 'Teszt Elek',
      lastSuccessfulRunAtUtc: '2026-12-08T10:00:00+00:00',
      linkedAssetCount: 5,
      updatedAssetCount: 2,
    }));
    response.complete();
    fixture.detectChanges();

    expect(syncButton()!.disabled).toBeFalse();
    expect(text()).toContain('Teszt Elek');
    expect(notifications.success).toHaveBeenCalledWith('A szinkronizálás kész: 5 eszköz párosítva, 2 frissítve.');
  });

  it('shows the error when the run fails', async () => {
    await create(status());
    api.runMdmSynchronization.and.returnValue(of(status({
      lastRunAtUtc: '2026-12-08T10:00:00+00:00',
      lastRunSucceeded: false,
      lastErrorMessage: 'A(z) Intune nem érhető el.',
    })));

    syncButton()!.click();
    fixture.detectChanges();

    expect(notifications.error).toHaveBeenCalledWith('A(z) Intune nem érhető el.');
  });

  it('reports a run that is already in progress', async () => {
    await create(status());
    api.runMdmSynchronization.and.returnValue(throwError(() => new HttpErrorResponse({
      status: 409,
      error: { title: 'A szinkronizáció már fut.' },
    })));

    syncButton()!.click();
    fixture.detectChanges();

    expect(notifications.error).toHaveBeenCalledWith('A szinkronizáció már fut.');
    expect(api.getMdmSynchronizationStatus).toHaveBeenCalledTimes(2);
  });

  it('hides the button from users who can only view the settings', async () => {
    await create(status(), [APPLICATION_PERMISSIONS.settingsRead]);

    expect(syncButton()).toBeNull();
  });

  it('disables the button when the integration is turned off', async () => {
    await create(status({ provider: 'None', integrationEnabled: false, scheduledSynchronizationEnabled: false }));

    expect(syncButton()!.disabled).toBeTrue();
    expect(text()).toContain('ki van kapcsolva');
  });
});
