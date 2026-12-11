import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { of } from 'rxjs';

import { AssetApi } from '../../assets/data-access/asset-api';
import { GetAssetsResponse } from '../../assets/models/get-assets-response';
import { ApplicationUsersApi } from '../data-access/application-users-api';
import { AssignAssetDialog } from './assign-asset-dialog';

function asset(overrides: Partial<GetAssetsResponse>): GetAssetsResponse {
  return {
    assetId: crypto.randomUUID(),
    inventoryNumber: 1,
    assetName: 'Eszköz',
    assetType: 'Notebook',
    assetStatus: 'In_HQ',
    manufacturer: 'Lenovo',
    model: 'E14',
    serialNumber: 'SN',
    createdAtUtc: '2026-01-01T00:00:00',
    macAddress: null,
    wifiMacAddress: null,
    imei: null,
    operatingSystem: null,
    operatingSystemVersion: null,
    assignedStoreId: 'store-1',
    assignedStoreNumber: '001',
    assignedUserId: null,
    assignedUserDisplayName: null,
    assignedEmployeeName: null,
    assignedVendorId: null,
    assignedVendorName: null,
    rfidTagId: null,
    warrantyEndDate: null,
    lastCheckInTime: null,
    ...overrides,
  };
}

describe('AssignAssetDialog', () => {
  let fixture: ComponentFixture<AssignAssetDialog>;
  let component: AssignAssetDialog;
  let assetApi: jasmine.SpyObj<AssetApi>;
  let dialogRef: jasmine.SpyObj<MatDialogRef<AssignAssetDialog, boolean>>;

  const laptop = asset({ assetName: 'HUHQLAP0287', inventoryNumber: 315, serialNumber: 'PF4KVG84' });
  const owned = asset({ assetName: 'HUHQLAP0300', inventoryNumber: 316, manufacturer: 'Dell', assignedUserId: 'other-user' });
  const mine = asset({ assetName: 'HUHQLAP0400', assignedUserId: 'user-1' });
  const disposed = asset({ assetName: 'HUHQLAP0500', assetStatus: 'Disposed' });

  beforeEach(async () => {
    assetApi = jasmine.createSpyObj<AssetApi>('AssetApi', ['getAll', 'assignUser']);
    assetApi.getAll.and.returnValue(of([laptop, owned, mine, disposed]));
    assetApi.assignUser.and.returnValue(of({ assetId: laptop.assetId, assignedUserId: 'user-1', assignedUserName: 'Kiss Anna' }));
    dialogRef = jasmine.createSpyObj('MatDialogRef', ['close']);

    await TestBed.configureTestingModule({
      imports: [AssignAssetDialog],
      providers: [
        { provide: AssetApi, useValue: assetApi },
        {
          provide: ApplicationUsersApi,
          useValue: { getAllIncludingInactive: () => of([{ id: 'other-user', displayName: 'Másik Márta' }]) },
        },
        { provide: MatDialogRef, useValue: dialogRef },
        { provide: MAT_DIALOG_DATA, useValue: { userId: 'user-1', userName: 'Kiss Anna' } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(AssignAssetDialog);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('offers neither disposed assets nor the user\'s own assets', () => {
    const names = component.results().map(item => item.assetName);

    expect(names).toEqual(['HUHQLAP0287', 'HUHQLAP0300']);
  });

  it('filters on the asset data', () => {
    component.updateSearch('pf4kvg');
    expect(component.results().map(item => item.assetName)).toEqual(['HUHQLAP0287']);

    component.updateSearch('dell 316');
    expect(component.results().map(item => item.assetName)).toEqual(['HUHQLAP0300']);
  });

  it('shows the details of the selected asset and assigns it', () => {
    component.selectAsset(laptop);
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('[data-testid="selected-asset"]').textContent).toContain('PF4KVG84');

    component.save();

    expect(assetApi.assignUser).toHaveBeenCalledWith(laptop.assetId, 'user-1');
    expect(dialogRef.close).toHaveBeenCalledWith(true);
  });

  it('asks for confirmation before reassigning an asset of another user', () => {
    component.selectAsset(owned);
    fixture.detectChanges();

    expect(component.selectedAssetOwnerName()).toBe('Másik Márta');
    expect(component.canSave()).toBeFalse();

    component.reassignConfirmed.set(true);
    expect(component.canSave()).toBeTrue();
  });
});
