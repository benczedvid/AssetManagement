import { signal } from '@angular/core';
import { formatDate } from '@angular/common';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { MatSort } from '@angular/material/sort';
import { of } from 'rxjs';

import { NotificationService } from '../../../core/notifications/notification-service';
import { CurrentUserApi } from '../../auth/current-user-api';
import { AssetApi } from '../data-access/asset-api';
import { GetAssetsResponse } from '../models/get-assets-response';
import { ASSET_TABLE_COLUMN_WIDTHS_STORAGE_KEY, AssetList, MAX_ASSET_COLUMN_WIDTH, MIN_ASSET_COLUMN_WIDTH } from './asset-list';
import { FileDownloader } from '../../../shared/export/csv-export';

const ASSET_TABLE_COLUMNS_STORAGE_KEY = 'asset-management.asset-list.visible-columns';
const ASSET_LIST_VIEW_STATE_STORAGE_KEY = 'asset-management.asset-list.view-state';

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

describe('AssetList', () => {
  let component: AssetList;
  let fixture: ComponentFixture<AssetList>;

  const smallNumberAsset = createAsset({ inventoryNumber: 7, assetName: 'Alpha', serialNumber: 'AAA-111' });
  const largeNumberAsset = createAsset({ inventoryNumber: 1042, assetName: 'Bravo', serialNumber: 'BBB-222' });

  let fileDownloader: jasmine.SpyObj<FileDownloader>;

  beforeEach(() => {
    fileDownloader = jasmine.createSpyObj<FileDownloader>('FileDownloader', ['downloadCsv']);
  });

  async function createComponent(
    initialUrl?: string,
    options: { roles?: readonly string[]; assets?: readonly GetAssetsResponse[] } = {},
  ): Promise<void> {
    // Central user by default: only central users see the inventory number column.
    const roles = options.roles ?? ['CentralUser'];
    const assets = options.assets ?? [largeNumberAsset, smallNumberAsset];

    await TestBed.configureTestingModule({
      imports: [AssetList],
      providers: [
        provideRouter([]),
        { provide: AssetApi, useValue: { getAll: () => of(assets) } },
        {
          provide: CurrentUserApi,
          useValue: {
            isInitialized: signal(true),
            hasAnyRole: (...requested: string[]) => requested.some(role => roles.includes(role)),
            canManageAssets: () => false,
          },
        },
        { provide: NotificationService, useValue: { error: () => undefined, success: () => undefined } },
        { provide: FileDownloader, useValue: fileDownloader },
      ],
    }).compileComponents();

    if (initialUrl) {
      await TestBed.inject(Router).navigateByUrl(initialUrl);
    }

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

  beforeEach(() => {
    sessionStorage.removeItem(ASSET_LIST_VIEW_STATE_STORAGE_KEY);
  });

  afterEach(() => {
    localStorage.removeItem(ASSET_TABLE_COLUMNS_STORAGE_KEY);
    localStorage.removeItem(ASSET_TABLE_COLUMN_WIDTHS_STORAGE_KEY);
    sessionStorage.removeItem(ASSET_LIST_VIEW_STATE_STORAGE_KEY);
  });

  function saveViewState(state: object): void {
    sessionStorage.setItem(ASSET_LIST_VIEW_STATE_STORAGE_KEY, JSON.stringify(state));
  }

  describe('remembering the view across navigation', () => {
    it('should use the default PDT filter when nothing was saved', async () => {
      await createComponent();

      expect(component.selectedTypes()).toEqual(['PDT']);
    });

    it('should restore the last filters when coming back without filters in the URL', async () => {
      saveViewState({ filters: { types: ['Notebook', 'Monitor'], statuses: ['In_Store'], q: 'Alpha' }, sort: null, pageSize: null });

      await createComponent();

      expect(component.selectedTypes()).toEqual(['Notebook', 'Monitor']);
      expect(component.selectedStatuses()).toEqual(['In_Store']);
      expect(component.searchTerm()).toBe('Alpha');
      const url = TestBed.inject(Router).url;
      expect(url).toContain('types=Notebook');
      expect(url).toContain('statuses=In_Store');
    });

    it('should prefer the filters in the URL over the saved ones', async () => {
      saveViewState({ filters: { types: ['Notebook'] }, sort: null, pageSize: null });

      await createComponent('/?types=Printer');

      expect(component.selectedTypes()).toEqual(['Printer']);
    });

    it('should remember a changed type filter for the next visit', async () => {
      await createComponent();
      component.onTypeSelected({ key: 'Notebook', checked: true });
      await fixture.whenStable();
      fixture.destroy();
      TestBed.resetTestingModule();

      await createComponent();

      expect(component.selectedTypes()).toEqual(['Notebook', 'PDT']);
    });

    it('should restore the last sort and page size', async () => {
      saveViewState({ filters: {}, sort: { active: 'inventoryNumber', direction: 'desc' }, pageSize: 50 });

      await createComponent();

      expect(component.dataSource.sort?.active).toBe('inventoryNumber');
      expect(component.dataSource.sort?.direction).toBe('desc');
      expect(component.dataSource.paginator?.pageSize).toBe(50);
    });

    const manyAssets = Array.from({ length: 60 }, (_, index) =>
      createAsset({ inventoryNumber: index + 1, assetName: `Asset ${String(index + 1).padStart(2, '0')}` }));

    it('should reopen the page the user was on', async () => {
      saveViewState({ filters: {}, sort: null, pageSize: 25, pageIndex: 2 });

      await createComponent(undefined, { assets: manyAssets });

      expect(component.dataSource.paginator?.pageIndex).toBe(2);
    });

    it('should remember the page when the user pages', async () => {
      await createComponent(undefined, { assets: manyAssets });
      component.dataSource.paginator!.nextPage();

      const saved = JSON.parse(sessionStorage.getItem(ASSET_LIST_VIEW_STATE_STORAGE_KEY)!);
      expect(saved.pageIndex).toBe(1);
    });

    it('should open the last page when the saved page no longer exists', async () => {
      saveViewState({ filters: {}, sort: null, pageSize: 25, pageIndex: 5 });

      await createComponent(undefined, { assets: manyAssets });
      await fixture.whenStable();

      expect(component.dataSource.paginator?.pageIndex).toBe(2);
    });

    it('should go back to the first page when the search changes after restoring the page', async () => {
      saveViewState({ filters: {}, sort: null, pageSize: 25, pageIndex: 2 });
      await createComponent(undefined, { assets: manyAssets });

      search('Asset');

      expect(component.dataSource.paginator?.pageIndex).toBe(0);
      const saved = JSON.parse(sessionStorage.getItem(ASSET_LIST_VIEW_STATE_STORAGE_KEY)!);
      expect(saved.pageIndex).toBe(0);
    });

    it('should save the sort when the user changes it', async () => {
      await createComponent();
      component.dataSource.sort!.sort({ id: 'serialNumber', start: 'desc', disableClear: true });

      const saved = JSON.parse(sessionStorage.getItem(ASSET_LIST_VIEW_STATE_STORAGE_KEY)!);
      expect(saved.sort).toEqual({ active: 'serialNumber', direction: 'desc' });
    });

    it('should ignore a corrupt saved state', async () => {
      sessionStorage.setItem(ASSET_LIST_VIEW_STATE_STORAGE_KEY, '{not json');

      await createComponent();

      expect(component.selectedTypes()).toEqual(['PDT']);
    });
  });

  it('should create', async () => {
    await createComponent();

    expect(component).toBeTruthy();
  });

  it('should show the inventory number as the first column', async () => {
    await createComponent();

    expect(component.displayedColumns()[0]).toBe('inventoryNumber');
  });

  it('should let central users hide the inventory number column', async () => {
    await createComponent();

    const column = component.availableColumns.find(definition => definition.id === 'inventoryNumber')!;
    expect(column.required).toBeFalse();

    component.toggleColumn(column);

    expect(component.displayedColumns()).not.toContain('inventoryNumber');
    expect(JSON.parse(localStorage.getItem(ASSET_TABLE_COLUMNS_STORAGE_KEY)!)).not.toContain('inventoryNumber');
  });

  for (const role of ['StoreManagement', 'StoreAdministrator']) {
    it(`should not offer or show the inventory number column to ${role}`, async () => {
      localStorage.setItem(ASSET_TABLE_COLUMNS_STORAGE_KEY, JSON.stringify(['inventoryNumber', 'assetName', 'assetStatus', 'rfidTagId']));
      await createComponent(undefined, {
        roles: [role],
        assets: [createAsset({ inventoryNumber: null, assetName: 'Echo', serialNumber: 'EEE-555', rfidTagId: 'E2000017221101441890' })],
      });

      expect(component.selectTableColumns().map(column => column.id)).not.toContain('inventoryNumber');
      expect(component.selectTableColumns().map(column => column.id)).toContain('rfidTagId');
      expect(component.displayedColumns()).toEqual(['assetName', 'assetStatus', 'rfidTagId']);
      expect(fixture.nativeElement.querySelector('.mat-column-inventoryNumber')).toBeNull();
      expect(fixture.nativeElement.querySelector('mat-cell.mat-column-rfidTagId')?.textContent).toContain('E2000017221101441890');
    });
  }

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

  describe('column widths', () => {
    function headerCell(column: string): HTMLElement {
      return fixture.nativeElement.querySelector(`mat-header-cell.mat-column-${column}`);
    }

    it('should render a resize handle in every visible header cell', async () => {
      await createComponent();

      const headers: HTMLElement[] = Array.from(fixture.nativeElement.querySelectorAll('mat-header-cell'));
      expect(headers.length).toBeGreaterThan(0);
      expect(headers.every(header => header.querySelector('.asset-column-resize-handle') !== null)).toBeTrue();
    });

    it('should place the resize handle on the right edge of the header cell, not next to the label', async () => {
      await createComponent();

      const header = headerCell('assetName');
      const handle: HTMLElement = header.querySelector('.asset-column-resize-handle')!;
      const headerRect = header.getBoundingClientRect();
      const handleRect = handle.getBoundingClientRect();

      expect(Math.abs(handleRect.right - headerRect.right)).toBeLessThan(1);
      expect(handleRect.height).toBeGreaterThan(headerRect.height - 2);
    });

    it('should apply and save a column width', async () => {
      await createComponent();

      component.setColumnWidth('assetName', 320);
      fixture.detectChanges();

      expect(headerCell('assetName').getBoundingClientRect().width).toBe(320);
      expect(JSON.parse(localStorage.getItem(ASSET_TABLE_COLUMN_WIDTHS_STORAGE_KEY)!)).toEqual({ assetName: 320 });
    });

    it('should restore the saved widths and ignore unknown columns', async () => {
      localStorage.setItem(ASSET_TABLE_COLUMN_WIDTHS_STORAGE_KEY, JSON.stringify({ assetName: 300, unknown: 500, model: 'wide' }));
      await createComponent();

      expect(component.columnWidths()).toEqual({ assetName: 300 });
      expect(headerCell('assetName').getBoundingClientRect().width).toBe(300);
    });

    it('should keep the width between the minimum and the maximum', async () => {
      await createComponent();

      component.setColumnWidth('assetName', 5);
      expect(component.columnWidths().assetName).toBe(MIN_ASSET_COLUMN_WIDTH);

      component.setColumnWidth('assetName', 99999);
      expect(component.columnWidths().assetName).toBe(MAX_ASSET_COLUMN_WIDTH);
    });

    it('should widen the column with the arrow keys and not sort the table', async () => {
      await createComponent();
      component.setColumnWidth('assetName', 200);
      fixture.detectChanges();
      const sortBefore = component.dataSource.sort?.direction;

      const handle: HTMLElement = headerCell('assetName').querySelector('.asset-column-resize-handle')!;
      handle.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowRight', bubbles: true }));
      handle.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', bubbles: true }));
      fixture.detectChanges();

      expect(component.columnWidths().assetName).toBe(216);
      expect(component.dataSource.sort?.direction).toBe(sortBefore!);
    });

    it('should reset one column on double click and all columns from the menu action', async () => {
      await createComponent();
      component.setColumnWidth('assetName', 300);
      component.setColumnWidth('model', 250);

      component.resetColumnWidth('assetName');
      expect(component.columnWidths()).toEqual({ model: 250 });

      component.resetColumnWidths();
      expect(component.columnWidths()).toEqual({});
      expect(localStorage.getItem(ASSET_TABLE_COLUMN_WIDTHS_STORAGE_KEY)).toBeNull();
    });
  });

  describe('exportCsv', () => {
    function exportRows(): string[] {
      component.exportCsv();

      return fileDownloader.downloadCsv.calls.mostRecent().args[0].replace('\uFEFF', '').split('\r\n').filter(line => line.length > 0);
    }

    it('should export the visible columns with their Hungarian headers', async () => {
      localStorage.setItem(ASSET_TABLE_COLUMNS_STORAGE_KEY, JSON.stringify(['inventoryNumber', 'assetName', 'assetStatus', 'assetType']));
      await createComponent();

      expect(exportRows()[0]).toBe('Leltári szám;Név;Állapot;Típus');
    });

    it('should export labels instead of status and type codes', async () => {
      localStorage.setItem(ASSET_TABLE_COLUMNS_STORAGE_KEY, JSON.stringify(['inventoryNumber', 'assetName', 'assetStatus', 'assetType']));
      await createComponent();

      expect(exportRows()).toContain('7;Alpha;Áruházban;PDT');
    });

    it('should export only the assets that match the search, in the table sort order', async () => {
      await createComponent();
      component.dataSource.sort!.sort({ id: 'inventoryNumber', start: 'desc', disableClear: true });

      expect(exportRows().slice(1).map(line => line.split(';')[0])).toEqual(['1042', '7']);

      search('Alpha');

      expect(exportRows().slice(1).map(line => line.split(';')[0])).toEqual(['7']);
    });

    it('should export every filtered asset, not only the current page', async () => {
      await createComponent();
      component.dataSource.paginator!.pageSize = 1;
      component.dataSource.paginator!.page.emit();

      expect(exportRows().length).toBe(3);
    });

    it('should name the file after the asset list and the current date', async () => {
      await createComponent();
      component.exportCsv();

      expect(fileDownloader.downloadCsv.calls.mostRecent().args[1]).toMatch(/^eszkozlista_\d{4}-\d{2}-\d{2}\.csv$/);
    });
  });

  describe('assigned user (Felhasználó) column', () => {
    const userAsset = createAsset({
      inventoryNumber: 11,
      assetName: 'Charlie',
      serialNumber: 'CCC-333',
      assignedUserId: 'user-1',
      assignedUserDisplayName: 'Kovács Anna',
    });
    const otherAsset = createAsset({ inventoryNumber: 12, assetName: 'Delta', serialNumber: 'DDD-444' });

    function selectableColumnIds(): string[] {
      return component.selectTableColumns().map(column => column.id);
    }

    for (const role of ['ApplicationAdministrator', 'HotlineAgent', 'CentralUser']) {
      it(`should show the column, offer it in the column chooser and allow searching by it for ${role}`, async () => {
        await createComponent(undefined, { roles: [role], assets: [userAsset, otherAsset] });

        expect(selectableColumnIds()).toContain('assignedUserDisplayName');
        expect(component.displayedColumns()).toContain('assignedUserDisplayName');
        expect(component.availableColumns.find(column => column.id === 'assignedUserDisplayName')?.label).toBe('Felhasználó');

        search('kovacs anna');

        expect(component.dataSource.filteredData.map(asset => asset.assetName)).toEqual(['Charlie']);
      });
    }

    for (const role of ['StoreManagement', 'StoreAdministrator']) {
      it(`should hide the column and not search by it for ${role}`, async () => {
        localStorage.setItem(ASSET_TABLE_COLUMNS_STORAGE_KEY, JSON.stringify(['inventoryNumber', 'assetName', 'assetStatus', 'assignedUserDisplayName']));
        await createComponent(undefined, { roles: [role], assets: [userAsset, otherAsset] });

        expect(selectableColumnIds()).not.toContain('assignedUserDisplayName');
        expect(component.displayedColumns()).not.toContain('assignedUserDisplayName');
        expect(fixture.nativeElement.querySelector('.mat-column-assignedUserDisplayName')).toBeNull();

        search('Kovács');

        expect(component.dataSource.filteredData).toEqual([]);
      });
    }

    it('should render the display name in the table for central users', async () => {
      await createComponent(undefined, { roles: ['CentralUser'], assets: [userAsset] });
      const cell: HTMLElement | null = fixture.nativeElement.querySelector('mat-cell.mat-column-assignedUserDisplayName');
      expect(cell?.textContent).toContain('Kovács Anna');
    });

    it('should export the column only for central users', async () => {
      const columns = ['inventoryNumber', 'assetName', 'assetStatus', 'assignedUserDisplayName'];
      localStorage.setItem(ASSET_TABLE_COLUMNS_STORAGE_KEY, JSON.stringify(columns));
      await createComponent(undefined, { roles: ['CentralUser'], assets: [userAsset] });
      component.exportCsv();
      const centralRows = fileDownloader.downloadCsv.calls.mostRecent().args[0].replace('\uFEFF', '').split('\r\n');

      expect(centralRows[0]).toBe('Leltári szám;Név;Állapot;Felhasználó');
      expect(centralRows[1]).toBe('11;Charlie;Áruházban;Kovács Anna');
    });

    it('should not export the column for store users', async () => {
      localStorage.setItem(ASSET_TABLE_COLUMNS_STORAGE_KEY, JSON.stringify(['inventoryNumber', 'assetName', 'assetStatus', 'assignedUserDisplayName']));
      await createComponent(undefined, { roles: ['StoreManagement'], assets: [userAsset] });
      component.exportCsv();
      const storeRows = fileDownloader.downloadCsv.calls.mostRecent().args[0].replace('\uFEFF', '').split('\r\n');

      expect(storeRows[0]).toBe('Név;Állapot');
    });
  });
  describe('last check-in (Intune) column', () => {
    const checkedInAsset = createAsset({
      inventoryNumber: 21,
      assetName: 'Echo',
      serialNumber: 'EEE-555',
      lastCheckInTime: '2026-12-10T07:45:00',
    });
    const neverCheckedInAsset = createAsset({ inventoryNumber: 22, assetName: 'Foxtrot', serialNumber: 'FFF-666' });
    const columns = ['inventoryNumber', 'assetName', 'assetStatus', 'lastCheckInTime'];
    const expectedLocalTime = formatDate('2026-12-10T07:45:00Z', 'yyyy.MM.dd. HH:mm', 'en-US');

    for (const role of ['CentralUser', 'StoreManagement']) {
      it(`should offer the column in the column chooser, hidden by default, for ${role}`, async () => {
        await createComponent(undefined, { roles: [role], assets: [checkedInAsset] });

        const column = component.selectTableColumns().find(item => item.id === 'lastCheckInTime');
        expect(column?.label).toBe('Utolsó kommunikáció');
        expect(column?.defaultVisible).toBeFalse();
        expect(component.displayedColumns()).not.toContain('lastCheckInTime');
      });
    }

    it('should render the time in local time, and a dash when the device never checked in', async () => {
      localStorage.setItem(ASSET_TABLE_COLUMNS_STORAGE_KEY, JSON.stringify(columns));
      await createComponent(undefined, { roles: ['CentralUser'], assets: [checkedInAsset, neverCheckedInAsset] });
      component.dataSource.sort!.sort({ id: 'inventoryNumber', start: 'asc', disableClear: true });
      fixture.detectChanges();

      const cells: HTMLElement[] = Array.from(fixture.nativeElement.querySelectorAll('mat-cell.mat-column-lastCheckInTime'));
      expect(cells.map(cell => cell.textContent?.trim())).toEqual([expectedLocalTime, '-']);
    });

    it('should export the time in local time', async () => {
      localStorage.setItem(ASSET_TABLE_COLUMNS_STORAGE_KEY, JSON.stringify(columns));
      await createComponent(undefined, { roles: ['CentralUser'], assets: [checkedInAsset] });
      component.exportCsv();
      const rows = fileDownloader.downloadCsv.calls.mostRecent().args[0].replace('\uFEFF', '').split('\r\n');

      expect(rows[0]).toBe('Leltári szám;Név;Állapot;Utolsó kommunikáció');
      expect(rows[1]).toBe(`21;Echo;Áruházban;${expectedLocalTime}`);
    });
  });
});
