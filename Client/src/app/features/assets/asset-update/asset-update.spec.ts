import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { of } from 'rxjs';

import { NotificationService } from '../../../core/notifications/notification-service';
import { CurrentUserApi } from '../../auth/current-user-api';
import { StoreApiService } from '../../stores/data-access/store-api';
import { VendorApiService } from '../../vendors/data-access/vendor-api';
import { CatalogApi } from '../../catalog/data-access/catalog-api';
import { AssetApi } from '../data-access/asset-api';
import { AssetDetailsModel } from '../models/asset-details-model';
import { AssetUpdate } from './asset-update';

describe('AssetUpdate', () => {
  let component: AssetUpdate;
  let fixture: ComponentFixture<AssetUpdate>;
  let assetApi: jasmine.SpyObj<AssetApi>;

  const asset: AssetDetailsModel = {
    assetId: 'asset-1',
    inventoryNumber: 315,
    assetName: 'HUHQLAP0287',
    assetType: 'Notebook',
    assetStatus: 'In_HQ',
    manufacturer: 'Lenovo',
    model: 'E14',
    manufacturerId: 'm1',
    assetModelId: 't1',
    serialNumber: 'PF4KVG84',
    macAddress: null,
    wifiMacAddress: null,
    imei: null,
    operatingSystem: null,
    operatingSystemVersion: null,
    assignedStoreId: 'store-1',
    assignedStoreName: 'Központ',
    assignedEmployeeNumber: null,
    assignedEmployeeName: null,
    history: [],
    createdAtUtc: '2026-01-01T00:00:00',
    assignedVendorId: null,
    assignedVendorName: null,
    rfidTagId: null,
    warrantyEndDate: null,
    assignedUserId: 'user-1',
    assignedUserName: 'Kiss Anna',
  };

  beforeEach(async () => {
    assetApi = jasmine.createSpyObj<AssetApi>('AssetApi', ['getDetails', 'update']);
    assetApi.getDetails.and.returnValue(of(asset));
    assetApi.update.and.returnValue(of({}));

    await TestBed.configureTestingModule({
      imports: [AssetUpdate],
      providers: [
        provideRouter([]),
        { provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap({ id: asset.assetId }) } } },
        { provide: AssetApi, useValue: assetApi },
        { provide: StoreApiService, useValue: { getAll: () => of([]) } },
        { provide: VendorApiService, useValue: { getAll: () => of([]) } },
        {
          provide: CatalogApi,
          useValue: {
            getManufacturers: () => of([{ id: 'm1', name: 'Lenovo', isActive: true, modelCount: 1, assetCount: 1 }]),
            getModels: () => of([{
              id: 't1', manufacturerId: 'm1', manufacturerName: 'Lenovo', manufacturerIsActive: true,
              assetType: 'Notebook', name: 'E14', isActive: true, assetCount: 1,
            }]),
          },
        },
        { provide: CurrentUserApi, useValue: { canManageAssets: () => true } },
        { provide: NotificationService, useValue: jasmine.createSpyObj('NotificationService', ['success', 'error', 'warning']) },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(AssetUpdate);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('keeps the user assignment when the form is saved', () => {
    component.save();

    expect(assetApi.update).toHaveBeenCalledWith('asset-1', jasmine.objectContaining({ assignedUserId: 'user-1', assetModelId: 't1' }));
  });

  it('does not save an invalid MAC address', () => {
    component.assetForm.controls.macAddress.setValue('74:5D:22:3A:76');

    component.save();

    expect(component.assetForm.controls.macAddress.hasError('pattern')).toBeTrue();
    expect(assetApi.update).not.toHaveBeenCalled();
  });

  it('does not save an IMEI that is not 15 digits', () => {
    component.assetForm.controls.imei.setValue('12345');

    component.save();

    expect(component.assetForm.controls.imei.hasError('pattern')).toBeTrue();
    expect(assetApi.update).not.toHaveBeenCalled();
  });

  it('formats a typed MAC address as AA:BB:CC:DD:EE:FF', () => {
    const input = document.createElement('input');
    input.value = '745d223a76c7';

    component.formatMacAddress('wifiMacAddress', { target: input } as unknown as Event);

    expect(component.assetForm.controls.wifiMacAddress.value).toBe('74:5D:22:3A:76:C7');
    expect(component.assetForm.controls.wifiMacAddress.valid).toBeTrue();
  });
});
