import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { of } from 'rxjs';

import { InventoriesApi } from '../data-access/inventories-api';
import type { InventoryDetails as InventoryDetailsModel, InventoryInactiveAsset, InventoryItem } from '../models/inventory';
import { buildInventoryRows, InventoryDetails, sortInventoryRows } from './inventory-details';

function item(inventoryNumber: number, assetName: string, serialNumber: string, isExpected = true): InventoryItem {
  return {
    id: `item-${inventoryNumber}`,
    assetId: `asset-${inventoryNumber}`,
    inventoryNumber,
    assetName,
    assetType: 'PDT',
    manufacturer: 'Zebra',
    model: 'TC52',
    serialNumber,
    rfidTagId: null,
    assetStatusAtStart: 'In_Store',
    isExpected,
    result: isExpected ? 'Pending' : 'Unexpected',
    missingBySubmission: false,
    checkedByUserName: null,
    checkedAtUtc: null,
    note: null,
    responsibleStoreNumber: null,
    responsibleStoreName: null,
    currentAssetStatus: 'In_Store',
    currentStoreNumber: null,
    currentStoreName: null,
    changedSinceStart: false,
  };
}

const inactive: InventoryInactiveAsset = {
  assetId: 'asset-500',
  inventoryNumber: 500,
  assetName: 'Aaa szervizes',
  assetType: 'PDT',
  manufacturer: 'Zebra',
  model: 'TC52',
  serialNumber: 'S-500',
  rfidTagId: null,
  assetStatus: 'In_Service',
};

describe('inventory rows', () => {
  const rows = buildInventoryRows([item(30, 'Cc', 'B-2'), item(10, 'Bb', 'A-10'), item(20, 'Dd', 'A-9', false)], [inactive]);

  it('keeps the unknown assets first and the inactive assets last by default', () => {
    expect(sortInventoryRows(rows, { active: '', direction: '' }).map(row => row.inventoryNumber)).toEqual([20, 10, 30, 500]);
  });

  it('sorts by inventory number, serial number and name', () => {
    expect(sortInventoryRows(rows, { active: 'inventoryNumber', direction: 'desc' }).map(row => row.inventoryNumber))
      .toEqual([500, 30, 20, 10]);
    expect(sortInventoryRows(rows, { active: 'serialNumber', direction: 'asc' }).map(row => row.serialNumber))
      .toEqual(['A-9', 'A-10', 'B-2', 'S-500']);
    expect(sortInventoryRows(rows, { active: 'assetName', direction: 'asc' }).map(row => row.assetName))
      .toEqual(['Aaa szervizes', 'Bb', 'Cc', 'Dd']);
  });
});

describe('InventoryDetails', () => {
  let fixture: ComponentFixture<InventoryDetails>;

  const details: InventoryDetailsModel = {
    id: 'i1',
    code: 'LT-2026-000001',
    type: 'Store',
    status: 'InProgress',
    storeId: 's1',
    storeNumber: '101',
    storeName: 'Budaörs',
    assetTypes: ['PDT'],
    dueDate: '2026-12-31',
    note: null,
    createdByUserName: 'IT Elek',
    createdAtUtc: '2026-12-04T09:00:00',
    submittedByUserName: null,
    submittedAtUtc: null,
    closedByUserName: null,
    closedAtUtc: null,
    counts: { expectedCount: 2, pendingCount: 2, foundCount: 0, missingCount: 0, unexpectedCount: 1 },
    items: [item(30, 'Cc', 'B-2'), item(10, 'Bb', 'A-10'), item(20, 'Dd', 'A-9', false)],
    inactiveAssets: [inactive],
    canCount: true,
    canManage: false,
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [InventoryDetails],
      providers: [
        provideRouter([]),
        { provide: ActivatedRoute, useValue: { paramMap: of(convertToParamMap({ id: 'i1' })) } },
        { provide: InventoriesApi, useValue: { getById: () => of(details) } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(InventoryDetails);
    fixture.detectChanges();
  });

  function cellTexts(column: string): string[] {
    return Array.from(fixture.nativeElement.querySelectorAll(`td.mat-column-${column}`) as NodeListOf<HTMLElement>)
      .map(cell => cell.textContent?.trim() ?? '');
  }

  it('shows the inactive asset without actions and the unknown asset label', () => {
    const results = cellTexts('result');

    expect(results[0]).toContain('Ismeretlen eszköz');
    expect(results[3]).toContain('Szervizben');
    expect(results[3]).toContain('nem leltározható');
    expect(cellTexts('actions')[3]).toBe('');
  });

  it('sorts when a sortable header is clicked', () => {
    const header = fixture.nativeElement.querySelector('th.mat-column-inventoryNumber .mat-sort-header-container') as HTMLElement;

    header.click();
    fixture.detectChanges();

    expect(cellTexts('inventoryNumber')).toEqual(['10', '20', '30', '500']);
  });
});
