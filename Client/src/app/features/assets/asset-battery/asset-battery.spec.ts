import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';

import { AssetApi } from '../data-access/asset-api';
import { AssetBatteryReading, AssetBatteryResponse } from '../models/asset-battery';
import { AssetBattery } from './asset-battery';

describe('AssetBattery', () => {
  let fixture: ComponentFixture<AssetBattery>;
  let getBattery: jasmine.Spy;

  const today = new Intl.DateTimeFormat('sv-SE', { timeZone: 'Europe/Budapest' }).format(new Date());

  const reading: AssetBatteryReading = {
    recordedAtUtc: '2026-12-21T10:00:00',
    receivedAtUtc: '2026-12-21T10:00:01',
    levelPercent: 64,
    chargingState: 'Charging',
    powerSource: 'Ac',
    health: 'Good',
    temperatureCelsius: 31.4,
    voltageMillivolts: 4100,
    healthPercent: 87,
    cycleCount: 120,
    cycleCountSource: 'Estimated',
    ratedCapacityMah: 4150,
    presentCapacityMah: 3610,
    presentChargeMah: 2300,
    decommissionStatus: 'Good',
    batterySerialNumber: 'T1234',
    batteryPartNumber: 'BT-000314-01',
    batteryManufactureDate: '2024-03-02',
    deviceManufacturer: 'Zebra Technologies',
    deviceModel: 'TC57',
    agentVersion: '1.0.0',
  };

  const response: AssetBatteryResponse = {
    assetId: 'asset-1',
    latest: reading,
    days: [
      {
        date: today,
        readingCount: 3,
        minimumLevelPercent: 40,
        maximumLevelPercent: 95,
        healthPercent: 87,
        cycleCount: 120,
        maximumTemperatureCelsius: 33,
      },
    ],
  };

  function create(result: ReturnType<AssetApi['getBattery']>): void {
    getBattery = jasmine.createSpy('getBattery').and.returnValue(result);

    TestBed.configureTestingModule({
      imports: [AssetBattery],
      providers: [{ provide: AssetApi, useValue: { getBattery } }],
    });

    fixture = TestBed.createComponent(AssetBattery);
    fixture.componentRef.setInput('assetId', 'asset-1');
    fixture.detectChanges();
  }

  it('loads 90 days by default and shows the latest status', () => {
    create(of(response));

    const text = fixture.nativeElement.textContent as string;

    expect(getBattery).toHaveBeenCalledWith('asset-1', 90);
    expect(text).toContain('64%');
    expect(text).toContain('Töltődik');
    expect(text).toContain('87%');
    expect(text).toContain('120');
    expect(text).toContain('becsült');
    expect(fixture.nativeElement.querySelector('svg[role="img"]')).not.toBeNull();
  });

  it('reloads with the selected period', () => {
    create(of(response));

    const buttons = fixture.nativeElement.querySelectorAll('button[aria-pressed]') as NodeListOf<HTMLButtonElement>;
    buttons[2].click();
    fixture.detectChanges();

    expect(getBattery).toHaveBeenCalledWith('asset-1', 365);
  });

  it('shows an empty state when the device has not reported', () => {
    create(of({ assetId: 'asset-1', latest: null, days: [] }));

    expect(fixture.nativeElement.textContent).toContain('még nem küldött akkumulátor-adatot');
  });

  it('shows the Android health when there is no health percentage', () => {
    create(of({ ...response, latest: { ...reading, healthPercent: null, health: 'Overheat' }, days: [] }));

    expect(fixture.nativeElement.textContent).toContain('Túlmelegedett');
  });

  it('shows an error when loading fails', () => {
    create(throwError(() => new Error('boom')));

    expect(fixture.nativeElement.textContent).toContain('nem sikerült');
  });
});
