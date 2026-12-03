import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { MatSort } from '@angular/material/sort';
import { of } from 'rxjs';

import { NotificationService } from '../../../core/notifications/notification-service';
import { CurrentUserApi } from '../../auth/current-user-api';
import { AssetApi } from '../data-access/asset-api';
import { GetAssetsResponse } from '../models/get-assets-response';
import { AssetList } from './asset-list';

const ASSET_TABLE_COLUMNS_STORAGE_KEY = 'asset-management.asset-list.visible-columns';

function createAsset(overrides: Partial<GetAssetsResponse>): GetAssetsResponse {
  return {
    assetId: crypto.randomUUID(),
    inventoryNumber: 1,
    assetName: 'HUHQLAP0001',
    // PDT is the asset list's default type filter.
    assetType: 'PDT',
    assetStatus: 'In_Store',
    manufacturer: 'Lenovo',
    model: 'E14',
    serialNumber: 'SERIAL-0001',
    createdAtUtc: '2026-01-01T00:00:00Z',
    macAddress: null,
    wifiMacAddress: null,
    imei: null,
    operatingSystem: null,
    operatingSystemVersion: null,
    assignedStoreId: 'store-1',
    assignedStoreNumber: '001',
    assignedUserId: null,
    assignedEmployeeName: null,
    assignedVendorId: null,
    assignedVendorName: null,
    rfidTagId: null,
    warrantyEndDate: null,
    ...overrides,
  };
}

describe('AssetList', () => {
  let component: AssetList;
  let fixture: ComponentFixture<AssetList>;

  const smallNumberAsset = createAsset({ inventoryNumber: 7, assetName: 'Alpha', serialNumber: 'AAA-111' });
  const largeNumberAsset = createAsset({ inventoryNumber: 1042, assetName: 'Bravo', serialNumber: 'BBB-222' });

  async function createComponent(): Promise<void> {
    await TestBed.configureTestingModule({
      imports: [AssetList],
      providers: [
        provideRouter([]),
        { provide: AssetApi, useValue: { getAll: () => of([largeNumberAsset, smallNumberAsset]) } },
        {
          provide: CurrentUserApi,
          useValue: {
            isInitialized: signal(true),
            hasAnyRole: () => false,
            canManageAssets: () => false,
          },
        },
        { provide: NotificationService, useValue: { error: () => undefined, success: () => undefined } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(AssetList);
    component = fixture.componentInstance;
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  }

  function search(term: string): void {
    const input = document.createElement('input');
    input.value = term;
    component.applyFilter({ target: input } as unknown as Event);
  }

  afterEach(() => {
    localStorage.removeItem(ASSET_TABLE_COLUMNS_STORAGE_KEY);
  });

  it('should create', async () => {
    await createComponent();

    expect(component).toBeTruthy();
  });

  it('should show the inventory number as the first column', async () => {
    await createComponent();

    expect(component.displayedColumns()[0]).toBe('inventoryNumber');
  });

  it('should always show the inventory number column, even with an older saved column selection', async () => {
    localStorage.setItem(ASSET_TABLE_COLUMNS_STORAGE_KEY, JSON.stringify(['assetName', 'serialNumber']));

    await createComponent();

    expect(component.displayedColumns()).toContain('inventoryNumber');
  });

  it('should render the inventory number of each asset in the table', async () => {
    await createComponent();

    const cells: HTMLElement[] = Array.from(
      fixture.nativeElement.querySelectorAll('mat-cell.mat-column-inventoryNumber'),
    );

    expect(cells.map(cell => cell.textContent?.trim())).toEqual(jasmine.arrayWithExactContents(['7', '1042']));
  });

  it('should find an asset by its inventory number', async () => {
    await createComponent();

    search('1042');

    expect(component.dataSource.filteredData.map(asset => asset.assetId)).toEqual([largeNumberAsset.assetId]);
  });

  it('should not match an asset when the inventory number differs', async () => {
    await createComponent();

    search('999');

    expect(component.dataSource.filteredData).toEqual([]);
  });

  it('should sort inventory numbers numerically, not alphabetically', async () => {
    await createComponent();

    const sort = new MatSort();
    sort.active = 'inventoryNumber';
    sort.direction = 'asc';

    const sorted = component.dataSource.sortData([largeNumberAsset, smallNumberAsset], sort);

    expect(sorted.map(asset => asset.inventoryNumber)).toEqual([7, 1042]);
  });
});
