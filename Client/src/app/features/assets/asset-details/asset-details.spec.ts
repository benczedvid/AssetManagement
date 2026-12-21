import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { MatSnackBar } from '@angular/material/snack-bar';

import { CurrentUserApi } from '../../auth/current-user-api';
import { ApplicationUsersApi } from '../../users/data-access/application-users-api';
import { AssetApi } from '../data-access/asset-api';
import { AssetDetailsModel } from '../models/asset-details-model';
import { AssetDetails } from './asset-details';

describe('AssetDetails', () => {
  let component: AssetDetails;
  let fixture: ComponentFixture<AssetDetails>;
  let ringDevice: jasmine.Spy;
  let snackBarOpen: jasmine.Spy;
  let hasAnyRole: jasmine.Spy;
  let getBattery: jasmine.Spy;

  const asset: AssetDetailsModel = {
    assetId: 'asset-1',
    inventoryNumber: 315,
    assetName: 'HUHQLAP0287',
    assetType: 'Notebook',
    assetStatus: 'In_HQ',
    manufacturer: 'Lenovo',
    model: 'E14',
    serialNumber: 'PF4KVG84',
    macAddress: null,
    wifiMacAddress: null,
    imei: null,
    operatingSystem: null,
    operatingSystemVersion: null,
    assignedStoreId: 'store-1',
    assignedStoreName: 'Budapest M3',
    assignedEmployeeNumber: null,
    assignedEmployeeName: null,
    history: [],
    createdAtUtc: '2026-01-01T00:00:00',
    assignedVendorId: null,
    assignedVendorName: null,
    rfidTagId: null,
    warrantyEndDate: null,
    assignedUserId: null,
    assignedUserName: null,
  };

  beforeEach(async () => {
    ringDevice = jasmine.createSpy('ringDevice').and.returnValue(
      of({
        assetId: asset.assetId,
        provider: 'Intune',
        outcome: 'NotSupported',
        message: 'Ez az eszköz nem csöngethető.',
        deviceName: 'HUHQLAP0287',
        operatingSystem: 'Windows',
        requestedAtUtc: '2026-12-08T08:00:00Z',
      }),
    );
    snackBarOpen = jasmine.createSpy('open');
    hasAnyRole = jasmine.createSpy('hasAnyRole').and.returnValue(false);
    getBattery = jasmine.createSpy('getBattery').and.returnValue(of({ assetId: asset.assetId, latest: null, days: [] }));

    await TestBed.configureTestingModule({
      imports: [AssetDetails],
      providers: [
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: convertToParamMap({ id: asset.assetId }) } },
        },
        {
          provide: AssetApi,
          useValue: { getDetails: () => of(asset), getAssetHistory: () => of([]), ringDevice, getBattery },
        },
        { provide: MatSnackBar, useValue: { open: snackBarOpen } },
        { provide: ApplicationUsersApi, useValue: { getAssignable: () => of([]) } },
        {
          provide: CurrentUserApi,
          useValue: {
            canManageAssets: () => false,
            currentUser: () => null,
            hasAnyPermission: () => false,
            hasPermission: () => false,
            isApplicationAdministrator: () => false,
            hasAnyRole,
          },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(AssetDetails);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should show that the asset has no user, read-only without the manage permission', () => {
    const text: string = fixture.nativeElement.textContent;

    expect(text).toContain('Nincs felhasználóhoz rendelve.');
    expect(fixture.nativeElement.querySelector('[data-testid="assigned-user-input"]')).toBeNull();
  });

  it('should show the inventory number next to the basic asset data in the header', () => {
    const element: HTMLElement | null = fixture.nativeElement.querySelector('[data-testid="asset-inventory-number"]');

    expect(element?.textContent?.trim()).toBe('315');
  });

  it('should show that there is no Intune communication time for a device not seen by Intune', () => {
    const element: HTMLElement | null = fixture.nativeElement.querySelector('[data-testid="last-check-in-time"]');

    expect(element?.textContent?.trim()).toBe('Nincs adat');
  });

  it('should not show the ring button for an asset that is not a PDT', () => {
    expect(fixture.nativeElement.querySelector('[data-testid="ring-device-button"]')).toBeNull();
  });

  it('should ring a PDT and show the backend message as a warning when it cannot be rung', () => {
    component.asset.set({ ...asset, assetType: 'PDT' });
    fixture.detectChanges();

    const button: HTMLButtonElement = fixture.nativeElement.querySelector('[data-testid="ring-device-button"]');

    button.click();

    expect(ringDevice).toHaveBeenCalledWith('asset-1');
    expect(snackBarOpen).toHaveBeenCalledWith(
      'Ez az eszköz nem csöngethető.',
      'Bezárás',
      jasmine.objectContaining({ panelClass: ['asset-management-snackbar', 'asset-management-warning'] }),
    );
    expect(component.isRinging()).toBeFalse();
  });

  it('should show the battery section of a PDT to the central roles', () => {
    hasAnyRole.and.returnValue(true);
    component.asset.set({ ...asset, assetType: 'PDT' });
    fixture.detectChanges();

    expect(hasAnyRole).toHaveBeenCalledWith('ApplicationAdministrator', 'HotlineAgent', 'CentralUser');
    expect(fixture.nativeElement.querySelector('app-asset-battery')).not.toBeNull();
    expect(getBattery).toHaveBeenCalledWith('asset-1', 90);
  });

  it('should not show the battery section to the store roles', () => {
    component.asset.set({ ...asset, assetType: 'PDT' });
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('app-asset-battery')).toBeNull();
    expect(getBattery).not.toHaveBeenCalled();
  });

  it('should not show the battery section for an asset that is not a PDT', () => {
    hasAnyRole.and.returnValue(true);
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('app-asset-battery')).toBeNull();
  });
});
