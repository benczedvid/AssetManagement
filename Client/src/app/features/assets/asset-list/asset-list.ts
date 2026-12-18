import { DatePipe, formatDate } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, DestroyRef, ElementRef, inject, OnInit, signal, ViewChild } from '@angular/core';
import { ActivatedRoute, Params, Router, RouterLink } from '@angular/router';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatMenuModule } from '@angular/material/menu';
import { MatPaginator, MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatSort, MatSortModule, Sort } from '@angular/material/sort';
import { MatTableDataSource, MatTableModule } from '@angular/material/table';
import { NotificationService } from '../../../core/notifications/notification-service';
import { CurrentUserApi } from '../../auth/current-user-api';
import { AssetApi } from '../data-access/asset-api';
import { GetAssetsResponse } from '../models/get-assets-response';
import { ASSET_STATUS_LABELS, AssetStatus } from '../models/asset-status';
import { ASSET_TYPE_LABELS, AssetType } from '../models/asset-type';
import { SideMenuComponent, SideMenuItem } from '../../../shared/side-menu/side-menu';
import { buildCsv, CsvColumn, FileDownloader } from '../../../shared/export/csv-export';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { debounceTime, finalize, Subject } from 'rxjs';
import { ASSET_LIST_FILTER_PARAMS, AssetListState } from './asset-list-state';

type AssetTableColumn =
  | 'inventoryNumber'
  | 'assetName'
  | 'assetStatus'
  | 'assetType'
  | 'assignedStoreNumber'
  | 'manufacturer'
  | 'model'
  | 'serialNumber'
  | 'macAddress'
  | 'wifiMacAddress'
  | 'imei'
  | 'assignedEmployeeName'
  | 'assignedUserDisplayName'
  | 'createdAtUtc'
  | 'assignedVendorName'
  | 'rfidTagId'
  | 'warrantyEndDate'
  | 'lastCheckInTime';

interface AssetTableColumnDefinition {
  readonly id: AssetTableColumn;
  readonly label: string;
  readonly required: boolean;
  readonly defaultVisible: boolean;
}

const ASSET_TABLE_COLUMNS_STORAGE_KEY = 'asset-management.asset-list.visible-columns';
export const ASSET_TABLE_COLUMN_WIDTHS_STORAGE_KEY = 'asset-management.asset-list.column-widths';

/** A kézzel átméretezett oszlopok legkisebb és legnagyobb szélessége pixelben. */
export const MIN_ASSET_COLUMN_WIDTH = 64;
export const MAX_ASSET_COLUMN_WIDTH = 1200;
/** Ennyi pixellel változik a szélesség a nyílbillentyűkkel. */
const ASSET_COLUMN_WIDTH_KEYBOARD_STEP = 16;

type AssetColumnWidths = Partial<Record<AssetTableColumn, number>>;

@Component({
  selector: 'app-asset-list',
  standalone: true,
  imports: [
    RouterLink,
    MatPaginatorModule,
    MatSortModule,
    MatTableModule,
    MatMenuModule,
    MatCheckboxModule,
    DatePipe,
    SideMenuComponent
  ],
  templateUrl: './asset-list.html',
  styleUrl: './asset-list.css',
})
export class AssetList implements OnInit {
  private readonly assetApi = inject(AssetApi);
  private readonly currentUserApi = inject(CurrentUserApi);
  private readonly router = inject(Router);
  private readonly notificationService = inject(NotificationService);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  private readonly fileDownloader = inject(FileDownloader);
  private readonly listState = inject(AssetListState);
  private readonly savedViewState = this.listState.load();

  private readonly searchChanged = new Subject<string>();
  readonly storeMenuItems = signal<SideMenuItem[]>([]);
  readonly selectedStores = signal<string[]>([]);
  readonly isLoading = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly canManageAssets = computed(() => this.currentUserApi.canManageAssets());
  readonly statusLabels = ASSET_STATUS_LABELS;
  readonly typeLabels = ASSET_TYPE_LABELS;
  readonly searchTerm = signal('');
  readonly dataSource = new MatTableDataSource<GetAssetsResponse>([]);
  readonly hasActiveSearch = computed(() => this.searchTerm().trim().length > 0);
  readonly hasActiveFilter = computed(() => {
    const defaultTypes = this.getDefaultSelectedTypes();
    const defaultStatuses = this.getDefaultSelectedStatuses();
    const selectedTypes = this.selectedTypes();
    const selectedStatuses = this.selectedStatuses();
    const typeFilterActive = selectedTypes.length !== defaultTypes.length || !defaultTypes.every(type => selectedTypes.includes(type));
    const statusFilterActive = selectedStatuses.length !== defaultStatuses.length || !defaultStatuses.every(status => selectedStatuses.includes(status));
    const storeFilterActive = this.selectedStores().length > 0;
    return (
      this.searchTerm().trim().length > 0 ||
      typeFilterActive ||
      statusFilterActive ||
      storeFilterActive
    );
  });
  readonly availableColumns: readonly AssetTableColumnDefinition[] = [
      {
        id: 'inventoryNumber',
        label: 'Leltári szám',
        required: false,
        defaultVisible: true,
      },
      {
        id: 'assetName',
        label: 'Név',
        required: true,
        defaultVisible: true,
      },
      {
        id: 'assetStatus',
        label: 'Állapot',
        required: true,
        defaultVisible: true,
      },
            {
        id: 'assignedStoreNumber',
        label: 'Áruház',
        required: false,
        defaultVisible: true,
      },
      {
        id: 'assetType',
        label: 'Típus',
        required: false,
        defaultVisible: true,
      },
      {
        id: 'manufacturer',
        label: 'Gyártó',
        required: false,
        defaultVisible: true,
      },
      {
        id: 'model',
        label: 'Modell',
        required: false,
        defaultVisible: true,
      },
      {
        id: 'serialNumber',
        label: 'Sorozatszám',
        required: false,
        defaultVisible: true,
      },
      {
        id: 'macAddress',
        label: 'MAC-cím',
        required: false,
        defaultVisible: false,
      },
      {
        id: 'wifiMacAddress',
        label: 'Wi-Fi MAC-cím',
        required: false,
        defaultVisible: false,
      },
      {
        id: 'imei',
        label: 'IMEI',
        required: false,
        defaultVisible: false,
      },
      {
        id: 'assignedEmployeeName',
        label: 'Jelenleg használja',
        required: false,
        defaultVisible: true,
      },
      {
        id: 'assignedUserDisplayName',
        label: 'Felhasználó',
        required: false,
        defaultVisible: true,
      },
      {
        id: 'createdAtUtc',
        label: 'Létrehozás dátuma',
        required: false,
        defaultVisible: false,
      },
      {
        id: 'assignedVendorName',
        label: 'Beszállító',
        required: false,
        defaultVisible: false,
      },
      {
        id: 'rfidTagId',
        label: 'RFID címke azonosítója',
        required: false,
        defaultVisible: true,
      },
      {
        id: 'warrantyEndDate',
        label: 'Garancia vége',
        required: false,
        defaultVisible: false
      },
      {
        id: 'lastCheckInTime',
        label: 'Utolsó kommunikáció',
        required: false,
        defaultVisible: false,
      },
    ];
  private readonly storeColumnIds = new Set<AssetTableColumn>([
    'assetName',
    'assetStatus',
    'assetType',
    'manufacturer',
    'model',
    'serialNumber',
    'macAddress',
    'wifiMacAddress',
    'imei',
    'assignedEmployeeName',
    'rfidTagId',
    'lastCheckInTime',
  ])
  /** Columns that only central (all-store) users may see; the API sends their values only to them. */
  private readonly centralOnlyColumnIds = new Set<AssetTableColumn>([
    'inventoryNumber',
    'assignedUserDisplayName',
  ])
  readonly isStoreUser = computed(() => this.currentUserApi.hasAnyRole('StoreManagement', 'StoreAdministrator'))
  readonly canFilterByStore = computed(() => this.currentUserApi.hasAnyRole('ApplicationAdministrator', 'HotlineAgent', 'CentralUser'));
  /** Central users: the roles with all-store access (same as the backend's global scope roles). */
  readonly isCentralAccessUser = this.canFilterByStore;
  readonly selectTableColumns = computed(() => {
    if(!this.currentUserApi.isInitialized()) {
      return [] as readonly AssetTableColumnDefinition[];
    }
    const columns = this.isStoreUser() ? this.availableColumns.filter(column => this.storeColumnIds.has(column.id)) : this.availableColumns
    return this.isCentralAccessUser() ? columns : columns.filter(column => !this.centralOnlyColumnIds.has(column.id))
  })
  readonly visibleColumns = signal<readonly AssetTableColumn[]>(this.getInitialVisibleColumns());
  readonly displayedColumns = computed(() => { 
    const allowedIds = new Set(this.selectTableColumns().map(column => column.id));
    return this.visibleColumns().filter(column => allowedIds.has(column));
   });
  readonly isDefaultColumnSelection = computed(() => {
    const defaultColumns = this.selectTableColumns()
      .filter(column => column.defaultVisible || column.required)
      .map(column => column.id);

    const displayedColumns = this.displayedColumns();

    return (
      defaultColumns.length === displayedColumns.length &&
      defaultColumns.every(
        (column, index) => displayedColumns[index] === column
      )
    );
  });
  /** A felhasználó által beállított oszlopszélességek (px); a hiányzó oszlop az alapszélességet kapja. */
  readonly columnWidths = signal<AssetColumnWidths>(this.getInitialColumnWidths());
  readonly hasCustomColumnWidths = computed(() => Object.keys(this.columnWidths()).length > 0);
  /** CSS változók a táblázaton: a beállított oszlop rögzített szélességet kap, a többi kitölti a maradék helyet. */
  readonly columnWidthStyles = computed(() => {
    const styles: Record<string, string> = {};
    for (const [column, width] of Object.entries(this.columnWidths())) {
      styles[`--asset-col-${column}-flex`] = `0 0 ${width}px`;
      styles[`--asset-col-${column}-width`] = `${width}px`;
    }
    return styles;
  });
  readonly resizingColumn = signal<AssetTableColumn | null>(null);
  private stopColumnResize: (() => void) | null = null;
  private allAssets: GetAssetsResponse[] = [];
  private allAssetsLoaded = false;
  readonly typeMenuItems: SideMenuItem[] = [
    { label: 'Vékonykliens', key: 'ThinClient' },
    { label: 'Notebook', key: 'Notebook' },
    { label: 'Asztali számítógép', key: 'DesktopComputer' },
    { label: 'Monitor', key: 'Monitor' },
    { label: 'PDT', key: 'PDT' },
    { label: 'Nyomtató', key: 'Printer' },
  ];
  readonly statusMenuItems: SideMenuItem[] = [
    { label: 'Központban', key: 'In_HQ' },
    { label: 'Központi használatban', key: 'Used_In_HQ' },
    { label: 'Áruházban', key: 'In_Store' },
    { label: 'Áruházi használatban', key: 'Used_In_Store' },
    { label: 'Szervizben', key: 'In_Service' },
    { label: 'Úton az áruházba', key: 'Route_To_Store' },
    { label: 'Úton a központba', key: 'Route_To_HQ' },
    { label: 'Úton a szervizbe', key: 'Route_To_Service' },
    { label: 'Selejtezve', key: 'Disposed' },
  ];
  readonly canViewDisposed = computed(() => this.currentUserApi.hasAnyRole('ApplicationAdministrator', 'HotlineAgent'));
  readonly visibleStatusMenuItems = computed(() => this.canViewDisposed() ? this.statusMenuItems : this.statusMenuItems.filter(item => item.key !== 'Disposed'));
  readonly selectedTypes = signal<string[]>([]);
  readonly selectedStatuses = signal<string[]>(
    this.statusMenuItems
    .map(item => item.key)
    .filter((key): key is string => key !== null && key !== 'Disposed')
    );
  private paginatorInstance: MatPaginator | null = null;
  readonly sortActive = this.savedViewState.sort?.active ?? 'assetName';
  readonly sortDirection = this.savedViewState.sort?.direction ?? 'asc';
  readonly pageSize = signal(this.savedViewState.pageSize ?? 25);
  /**
   * The page to reopen once the list has loaded (coming back from a detail page, the menu or
   * after saving). While it is pending, applying the restored filters must not jump to the
   * first page; after it is applied, any filter or search change starts from the first page.
   */
  private pendingPageIndex: number | null = this.savedViewState.pageIndex;
  /** On narrow screens the filter sidebar stacks above the list, so it starts collapsed there. */
  readonly sidebarOpen = signal(
    typeof window === 'undefined' || !window.matchMedia?.('(max-width: 900px)').matches
  );
  toggleSidebar(): void {
    this.sidebarOpen.update(open => !open);
  }

  @ViewChild(MatSort)
  set sort(
    sort: MatSort | undefined
  ) {
    if (!sort) {
      return;
    }

    this.dataSource.sort = sort;
  }

  @ViewChild(MatPaginator)
  set paginator(
    paginator: MatPaginator | undefined
  ) {
    if (!paginator) {
      return;
    }

    this.paginatorInstance = paginator;

    if (this.pendingPageIndex !== null && this.allAssetsLoaded) {
      // The data source moves it back to the last page if the list has become shorter.
      paginator.pageIndex = this.pendingPageIndex;
      this.pendingPageIndex = null;
    }

    this.dataSource.paginator = paginator;
  }

  @ViewChild('searchInput')
  private searchInput: ElementRef<HTMLInputElement> | undefined;

  constructor() {
    this.configureSorting();
    this.configureFiltering();
    this.destroyRef.onDestroy(() => this.stopColumnResize?.());
  }

  onSortChange(sort: Sort): void {
    if (sort.direction === 'asc' || sort.direction === 'desc') {
      this.listState.saveSort({ active: sort.active, direction: sort.direction });
    }
  }

  onPageChange(event: PageEvent): void {
    if (!event) {
      return;
    }

    if (event.pageSize !== this.pageSize()) {
      this.pageSize.set(event.pageSize);
      this.listState.savePageSize(event.pageSize);
    }

    this.listState.savePageIndex(event.pageIndex);
  }

  ngOnInit(): void {
    this.configureUrlFiltering();
    this.configureSearchUrlSync();
    this.loadAssets();
  }

  loadAssets(): void {
    if (this.isLoading()) {
      return;
    }

    this.isLoading.set(true);
    this.errorMessage.set(null);

    this.assetApi
      .getAll()
      .pipe(
        finalize(
          () =>
            this.isLoading.set(false)
        )
      )
      .subscribe({
        next: assets => {
          this.allAssets = [...assets];
          this.allAssetsLoaded = true;
          if (this.canFilterByStore()) {
            const stores = [...new Map(assets.filter(asset => asset.assignedStoreId).map(asset => 
              [asset.assignedStoreId,{ key: asset.assignedStoreId, label: asset.assignedStoreNumber }])).values()].sort((a, b) =>
                  a.label.localeCompare(b.label, 'hu', { numeric: true }));
            this.storeMenuItems.set(stores);
          }
          this.applyMenuFilters();
        },

        error: (
          error: HttpErrorResponse
        ) => {
          console.error( 'Failed to load assets.', error);
          const message = this.getErrorMessage(error);
          this.errorMessage.set(message);
          this.notificationService.error(message);
        },
      });
  }

  openAssetDetails(assetId: string): void {
    void this.router.navigate(['/assets', assetId],
      {
        queryParamsHandling: 'preserve'
      }
    );
  }

  getAssetTypeLabel(assetType: AssetType | null | undefined): string {
    if (!assetType) {
      return 'Nincs megadva';
    }
    return this.typeLabels[assetType];
  }

  getAssetStatusLabel(assetStatus: AssetStatus | null | undefined): string {
        if (!assetStatus) {
      return 'Nincs megadva';
    }

    return this.statusLabels[assetStatus];
  }
  getStatusClass(status: AssetStatus): string {
    switch (status) {
      case 'In_HQ':
        return 'bg-lime-50 text-lime-700';
      case 'In_Store':
        return 'bg-emerald-50 text-emerald-700';

      case 'Used_In_HQ':
      case 'Used_In_Store':
        return 'bg-blue-50 text-blue-700';

      case 'Route_To_Store':
      case 'Route_To_HQ':
      case 'Route_To_Service':
        return 'bg-yellow-50 text-yellow-700';

      case 'In_Service':
        return 'bg-violet-50 text-violet-700';

      case 'Disposed':
        return 'bg-slate-100 text-slate-600';

      case 'Unknown':
      default:
        return 'bg-red-50 text-red-700';
    }
  }
  //Filtering and search methods
  applyFilter(event: Event): void {
    const input = event.target as HTMLInputElement;
    const value = input.value;

    this.searchTerm.set(value);
    this.applySearchFilter(value);
    this.searchChanged.next(value);
  }

  clearFilter(): void {
    this.searchTerm.set('');
    this.applySearchFilter('');

    void this.updateQueryParams({ q: null });
    queueMicrotask(() => { this.searchInput?.nativeElement.focus(); });
  }

  private applySearchFilter(value: string): void {
    this.dataSource.filter = this.normalizeFilterValue(value);

    if (this.pendingPageIndex === null) {
      this.paginatorInstance?.firstPage();
    } else if (this.allAssetsLoaded && this.dataSource.filteredData.length === 0) {
      // Nothing to page through, so there is no page to restore.
      this.pendingPageIndex = null;
    }
  }

  get filteredAssetCount(): number {
    return this.dataSource.filteredData.length;
  }

  isColumnVisible(columnId: AssetTableColumn): boolean {
    return this.displayedColumns().includes(columnId);
  }

  toggleColumn(column: AssetTableColumnDefinition): void {
    if (column.required || !this.selectTableColumns().some(allowedColumn => allowedColumn.id === column.id)) {
      return;
    }

    const currentlyVisible = this.visibleColumns();

    const nextVisibleColumns =
      currentlyVisible.includes(column.id)
        ? currentlyVisible.filter(
          visibleColumn =>
            visibleColumn !== column.id
        )
        : [
          ...currentlyVisible,
          column.id,
        ];

    const orderedVisibleColumns =
      this.availableColumns
        .filter(
          availableColumn =>
            nextVisibleColumns.includes(
              availableColumn.id
            )
        )
        .map(availableColumn => availableColumn.id
        );

    this.visibleColumns.set(orderedVisibleColumns);
    this.saveVisibleColumns(orderedVisibleColumns);
  }

  resetVisibleColumns(): void {
    const allowedIds = new Set(
      this.selectTableColumns().map(column => column.id)
    );

    const preservedColumns = this.visibleColumns().filter(
      column => !allowedIds.has(column)
    );

    const defaultColumns = this.selectTableColumns()
      .filter(column => column.defaultVisible || column.required)
      .map(column => column.id);

    const selectedColumns = new Set<AssetTableColumn>([
      ...preservedColumns,
      ...defaultColumns,
    ]);

    const orderedColumns = this.availableColumns
      .filter(column => selectedColumns.has(column.id))
      .map(column => column.id);

    this.visibleColumns.set(orderedColumns);
    this.saveVisibleColumns(orderedColumns);
  }

  /**
   * Downloads the assets currently shown in the table as a CSV file: every row that
   * matches the filters and the search (not only the current page), in the table's
   * sort order, with the visible columns.
   */
  exportCsv(): void {
    const sort = this.dataSource.sort;
    const rows = sort
      ? this.dataSource.sortData([...this.dataSource.filteredData], sort)
      : this.dataSource.filteredData;
    const labels = new Map(this.availableColumns.map(column => [column.id, column.label]));
    const columns: CsvColumn<GetAssetsResponse>[] = this.displayedColumns().map(columnId => ({
      header: labels.get(columnId) ?? columnId,
      value: asset => this.getExportValue(asset, columnId),
    }));
    const fileName = `eszkozlista_${formatDate(new Date(), 'yyyy-MM-dd', 'en-US')}.csv`;

    this.fileDownloader.downloadCsv(buildCsv(rows, columns), fileName);
  }

  private getExportValue(asset: GetAssetsResponse, columnId: AssetTableColumn): string | number | null {
    switch (columnId) {
      case 'assetStatus':
        return this.getAssetStatusLabel(asset.assetStatus);
      case 'assetType':
        return this.getAssetTypeLabel(asset.assetType);
      case 'createdAtUtc':
        return asset.createdAtUtc ? formatDate(this.asUtc(asset.createdAtUtc), 'yyyy.MM.dd. HH:mm', 'en-US') : null;
      case 'lastCheckInTime':
        return asset.lastCheckInTime ? formatDate(this.asUtc(asset.lastCheckInTime), 'yyyy.MM.dd. HH:mm', 'en-US') : null;
      default:
        return asset[columnId];
    }
  }

  /** The API sends UTC times without a zone designator; the table appends 'Z' the same way. */
  private asUtc(value: string): string {
    return /(Z|[+-]\d{2}:\d{2})$/i.test(value) ? value : `${value}Z`;
  }

  private getErrorMessage(error: HttpErrorResponse): string {
    const apiDetail = error.error?.detail;

    if (typeof apiDetail === 'string' && apiDetail.trim() !== '') {
      return apiDetail;
    }

    switch (error.status) {
      case 401:
        return ('Authentication is required to load assets.');
      case 403:
        return ('You do not have permission to view assets.');
      case 0:
         return ('Unable to connect to the server. Please check your network connection.');
      default:
        return ('An unexpected error occurred while loading assets.');
    }
  }

  private configureSorting(): void {
    this.dataSource.sortingDataAccessor = (
      asset: GetAssetsResponse,
      columnName: string
    ): string => {
      switch (
      columnName as AssetTableColumn
      ) {
        case 'inventoryNumber':
          return this.normalizeSortValue(
            asset.inventoryNumber
          );

        case 'assetName':
          return this.normalizeSortValue(
            asset.assetName
          );

        case 'assetStatus':
          return this.normalizeSortValue(
            this.getAssetStatusLabel(
              asset.assetStatus
            )
          );

        case 'assetType':
          return this.normalizeSortValue(
            this.getAssetTypeLabel(
              asset.assetType
            )
          );
          case 'assignedStoreNumber':
            return this.normalizeSortValue(
              asset.assignedStoreNumber
          );

        case 'manufacturer':
          return this.normalizeSortValue(
            asset.manufacturer
          );

        case 'model':
          return this.normalizeSortValue(
            asset.model
          );

        case 'serialNumber':
          return this.normalizeSortValue(
            asset.serialNumber
          );

        case 'macAddress':
          return this.normalizeSortValue(
            asset.macAddress
          );

        case 'wifiMacAddress':
          return this.normalizeSortValue(
            asset.wifiMacAddress
          );

        case 'imei':
          return this.normalizeSortValue(
            asset.imei
          );

        case 'assignedUserDisplayName':
          return this.normalizeSortValue(
            asset.assignedUserDisplayName
          );

        case 'assignedEmployeeName':
          return this.normalizeSortValue(
            asset.assignedEmployeeName
          );

        case 'createdAtUtc':
          return this.normalizeSortValue(
            asset.createdAtUtc
          );

        case 'assignedVendorName':
          return this.normalizeSortValue(
            asset.assignedVendorName
          );

        case 'rfidTagId':
          return this.normalizeSortValue(
            asset.rfidTagId
          );
        case 'warrantyEndDate':
          return this.normalizeSortValue(asset.warrantyEndDate);
        case 'lastCheckInTime':
          return this.normalizeSortValue(asset.lastCheckInTime);

        default:
          return '';
      }
    };

    this.dataSource.sortData = (
      data: GetAssetsResponse[],
      sort: MatSort
    ): GetAssetsResponse[] => {
      if (
        !sort.active ||
        (
          sort.direction !== 'asc' &&
          sort.direction !== 'desc'
        )
      ) {
        return data;
      }

      const direction:
        'asc' | 'desc' =
        sort.direction;

      return [
        ...data,
      ].sort(
        (
          firstAsset,
          secondAsset
        ) => {
          const firstValue =
            this.dataSource
              .sortingDataAccessor(
                firstAsset,
                sort.active
              );

          const secondValue =
            this.dataSource
              .sortingDataAccessor(
                secondAsset,
                sort.active
              );

          return this.compareSortValues(
            firstValue,
            secondValue,
            direction
          );
        }
      );
    };
  }

  private normalizeSortValue(
    value:
      | string
      | number
      | null
      | undefined
  ): string {
    return String(value ?? '').trim();
  }

  private compareSortValues(
    firstValue: string | number,
    secondValue: string | number,
    direction: 'asc' | 'desc'
  ): number {
    const normalizedFirstValue = this.normalizeSortValue(firstValue);

    const normalizedSecondValue =
      this.normalizeSortValue(
        secondValue
      );

    const firstIsEmpty =
      normalizedFirstValue.length === 0;

    const secondIsEmpty =
      normalizedSecondValue.length === 0;

    if (
      firstIsEmpty &&
      secondIsEmpty
    ) {
      return 0;
    }
    if (firstIsEmpty) {
      return 1;
    }

    if (secondIsEmpty) {
      return -1;
    }

    const comparison =
      normalizedFirstValue.localeCompare(
        normalizedSecondValue,
        'hu',
        {
          numeric: true,
          sensitivity: 'base',
        }
      );

    return direction === 'asc' ? comparison : comparison * -1;
  }

  private configureFiltering(): void {
    this.dataSource.filterPredicate = (asset: GetAssetsResponse, filter: string): boolean => {
      const normalizedFilter = this.normalizeFilterValue(filter);

      if (!normalizedFilter) {
        return true;
      }

      const searchableValues = [
        asset.inventoryNumber,
        asset.assetName,
        this.getAssetStatusLabel(asset.assetStatus),
        this.getAssetTypeLabel(asset.assetType),
        asset.manufacturer,
        asset.model,
        asset.serialNumber,
        asset.macAddress,
        asset.wifiMacAddress,
        asset.imei,
        asset.assignedEmployeeName,
        asset.createdAtUtc,
        asset.assignedVendorName,
        asset.rfidTagId,
        asset.warrantyEndDate,
        asset.assignedStoreNumber,
        this.isCentralAccessUser() ? asset.assignedUserDisplayName : null,
      ];

      return searchableValues.some(
        value => this.normalizeFilterValue(value).includes(normalizedFilter)
      );
    };
  }

  private normalizeFilterValue(
    value:
      | string
      | number
      | null
      | undefined
  ): string {
    return String(value ?? '')
      .trim()
      .toLocaleLowerCase('hu')
      .normalize('NFD')
      .replace(
        /[\u0300-\u036f]/g,
        ''
      );
  }

  private getInitialVisibleColumns():
    readonly AssetTableColumn[] {
    const defaultColumns = this.availableColumns
        .filter(column => column.defaultVisible || column.required)
        .map(column => column.id);

    const storedValue = localStorage.getItem(ASSET_TABLE_COLUMNS_STORAGE_KEY);

    if (!storedValue) {
      return defaultColumns;
    }

    try {
      const parsedValue: unknown = JSON.parse(storedValue);

      if (!Array.isArray(parsedValue)) {
        return defaultColumns;
      }

      const validStoredColumns =
        parsedValue.filter(
          (
            value
          ): value is AssetTableColumn =>
            typeof value === 'string' &&
            this.isAssetTableColumn(value)
        );

      const requiredColumns =
        this.availableColumns
          .filter(
            column => column.required
          )
          .map(
            column => column.id
          );

      const selectedColumns =
        new Set<AssetTableColumn>([
          ...validStoredColumns,
          ...requiredColumns,
        ]);

      return this.availableColumns
        .filter(
          column =>
            selectedColumns.has(
              column.id
            )
        )
        .map(
          column => column.id
        );
    } catch (error) {
      console.error(
        'The saved asset table column configuration is invalid.',
        error
      );

      localStorage.removeItem(
        ASSET_TABLE_COLUMNS_STORAGE_KEY
      );

      return defaultColumns;
    }
  }

  // Column resizing

  /** Az oszlopfejléc jobb szélén lévő fogantyú húzásával indul az átméretezés. */
  startColumnResize(column: AssetTableColumn, event: PointerEvent): void {
    if (event.button !== 0) {
      return;
    }

    const headerCell = (event.target as HTMLElement).closest('.mat-mdc-header-cell');
    if (!headerCell) {
      return;
    }

    event.preventDefault();
    event.stopPropagation();
    this.stopColumnResize?.();

    const startX = event.clientX;
    const startWidth = headerCell.getBoundingClientRect().width;
    const ownerDocument = headerCell.ownerDocument;

    const onMove = (moveEvent: PointerEvent) => {
      this.setColumnWidth(column, startWidth + moveEvent.clientX - startX, false);
    };
    // A húzás végén keletkező kattintás ne indítson rendezést a fejlécen.
    // Csak a húzás befejezése utáni rövid ideig nyeli el a fejlécre eső kattintást,
    // így egy elmaradt kattintás miatt sem marad "beragadt" tiltás.
    let suppressUntil = 0;
    const suppressClick = (clickEvent: MouseEvent) => {
      ownerDocument.removeEventListener('click', suppressClick, { capture: true });
      const target = clickEvent.target as Element | null;
      if (performance.now() <= suppressUntil && target?.closest('.mat-mdc-header-row')) {
        clickEvent.stopPropagation();
        clickEvent.preventDefault();
      }
    };
    const onEnd = () => {
      suppressUntil = performance.now() + 100;
      ownerDocument.addEventListener('click', suppressClick, { capture: true });
      setTimeout(() => ownerDocument.removeEventListener('click', suppressClick, { capture: true }), 100);
      ownerDocument.removeEventListener('pointermove', onMove);
      ownerDocument.removeEventListener('pointerup', onEnd);
      ownerDocument.removeEventListener('pointercancel', onEnd);
      ownerDocument.body.classList.remove('asset-column-resizing');
      this.stopColumnResize = null;
      this.resizingColumn.set(null);
      this.saveColumnWidths(this.columnWidths());
    };

    ownerDocument.addEventListener('pointermove', onMove);
    ownerDocument.addEventListener('pointerup', onEnd);
    ownerDocument.addEventListener('pointercancel', onEnd);
    ownerDocument.body.classList.add('asset-column-resizing');
    this.stopColumnResize = onEnd;
    this.resizingColumn.set(column);
  }

  /** Billentyűzetről a bal/jobb nyíllal szűkíthető/szélesíthető az oszlop. */
  onColumnResizeKeydown(column: AssetTableColumn, event: KeyboardEvent): void {
    // A rendezés fejléce ne kapja meg a fogantyún leütött billentyűt (Enter/Szóköz ne rendezzen).
    event.stopPropagation();

    const direction = event.key === 'ArrowRight' ? 1 : event.key === 'ArrowLeft' ? -1 : 0;
    if (direction === 0) {
      return;
    }

    event.preventDefault();

    const headerCell = (event.target as HTMLElement).closest('.mat-mdc-header-cell');
    const currentWidth = this.columnWidths()[column] ?? headerCell?.getBoundingClientRect().width ?? MIN_ASSET_COLUMN_WIDTH;
    this.setColumnWidth(column, currentWidth + direction * ASSET_COLUMN_WIDTH_KEYBOARD_STEP);
  }

  /** Egy oszlop visszaállítása az alapszélességre (dupla kattintás a fogantyún). */
  resetColumnWidth(column: AssetTableColumn): void {
    const { [column]: _removed, ...rest } = this.columnWidths();
    this.columnWidths.set(rest);
    this.saveColumnWidths(rest);
  }

  resetColumnWidths(): void {
    this.columnWidths.set({});
    this.saveColumnWidths({});
  }

  setColumnWidth(column: AssetTableColumn, width: number, persist = true): void {
    const clampedWidth = Math.round(Math.min(MAX_ASSET_COLUMN_WIDTH, Math.max(MIN_ASSET_COLUMN_WIDTH, width)));
    if (this.columnWidths()[column] === clampedWidth) {
      return;
    }

    const nextWidths = { ...this.columnWidths(), [column]: clampedWidth };
    this.columnWidths.set(nextWidths);
    if (persist) {
      this.saveColumnWidths(nextWidths);
    }
  }

  private getInitialColumnWidths(): AssetColumnWidths {
    const storedValue = localStorage.getItem(ASSET_TABLE_COLUMN_WIDTHS_STORAGE_KEY);
    if (!storedValue) {
      return {};
    }

    try {
      const parsedValue: unknown = JSON.parse(storedValue);
      if (!parsedValue || typeof parsedValue !== 'object' || Array.isArray(parsedValue)) {
        return {};
      }

      const widths: AssetColumnWidths = {};
      for (const [column, width] of Object.entries(parsedValue)) {
        if (this.isAssetTableColumn(column) && typeof width === 'number' && Number.isFinite(width)) {
          widths[column] = Math.round(Math.min(MAX_ASSET_COLUMN_WIDTH, Math.max(MIN_ASSET_COLUMN_WIDTH, width)));
        }
      }
      return widths;
    } catch {
      localStorage.removeItem(ASSET_TABLE_COLUMN_WIDTHS_STORAGE_KEY);
      return {};
    }
  }

  private saveColumnWidths(widths: AssetColumnWidths): void {
    if (Object.keys(widths).length === 0) {
      localStorage.removeItem(ASSET_TABLE_COLUMN_WIDTHS_STORAGE_KEY);
      return;
    }

    localStorage.setItem(ASSET_TABLE_COLUMN_WIDTHS_STORAGE_KEY, JSON.stringify(widths));
  }

  private isAssetTableColumn(
    value: string
  ): value is AssetTableColumn {
    return this.availableColumns.some(
      column =>
        column.id === value
    );
  }

  private saveVisibleColumns(
    columns:
      readonly AssetTableColumn[]
  ): void {
    localStorage.setItem(
      ASSET_TABLE_COLUMNS_STORAGE_KEY,
      JSON.stringify(columns)
    );
  }

  //Menu filter methods
  onTypeSelected(event: { key: string | null; checked: boolean;}): void {
    if (event.key === null) {
      return;
    }

    this.selectedTypes.update(current => event.checked
        ? [...new Set([...current, event.key!])] : current.filter(key => key !== event.key)
    );
    this.updateMenuQueryParams();
  }

  onStatusSelected(event: { key: string | null; checked: boolean;}): void {
    if (event.key === null) {
      return;
    }

    if (event.key === 'Disposed' && !this.canViewDisposed() ) {
      return;
    }

    this.selectedStatuses.update(current => event.checked
        ? [...new Set([...current, event.key!])] : current.filter(key => key !== event.key));

    this.updateMenuQueryParams();
  }

  onStoreSelected(event: { key: string | null; checked: boolean }): void {
    const storeId = event.key;
      if (storeId === null) {
            return;
            }
      this.selectedStores.update(current => event.checked ? [...new Set([...current, storeId])] : current.filter(id => id !== storeId));

  this.updateMenuQueryParams();
  }
  
  private updateMenuQueryParams(): void {
    const allTypes = this.typeMenuItems.map(item => item.key).filter((key): key is string => key !== null);
    const allStatuses = this.visibleStatusMenuItems().map(item => item.key).filter((key): key is string => key !== null);
    const selectedTypeSet = new Set(this.selectedTypes());
    const selectedStatusSet = new Set(this.selectedStatuses());
    const selectedTypes = allTypes.filter(type => selectedTypeSet.has(type));
    const selectedStatuses = allStatuses.filter(status => selectedStatusSet.has(status));
    const allTypesSelected = selectedTypes.length === allTypes.length;
    const allStatusesSelected = selectedStatuses.length === allStatuses.length;
    const allStores = this.storeMenuItems().map(item => item.key).filter((key): key is string => key !== null);
    const selectedStoreSet = new Set(this.selectedStores());
    const selectedStores = allStores.filter(store => selectedStoreSet.has(store));

    void this.updateQueryParams({
      types: selectedTypes.length === 0 ? 'none' : selectedTypes,
      statuses: allStatusesSelected ? null : selectedStatuses.length === 0 ? 'none' : selectedStatuses,
      stores: selectedStores.length === 0 ? null : selectedStores
    });
  }

  private applyMenuFilters(): void {
    const types = new Set(this.selectedTypes());
    const statuses = new Set(this.selectedStatuses());
    const canViewDisposed = this.canViewDisposed();
    const stores = new Set(this.selectedStores());

    this.dataSource.data = this.allAssets.filter(asset => {
      const assignedStoreId = asset.assignedStoreId.trim().toLowerCase();

      return (
        asset.assetType != null &&
        types.has(asset.assetType) &&
        asset.assetStatus != null &&
        statuses.has(asset.assetStatus) &&
        (asset.assetStatus !== 'Disposed' || canViewDisposed) &&
        (stores.size === 0 || stores.has(asset.assignedStoreId))
      );
    });

    this.applySearchFilter(this.searchTerm());
  }

  //URL filtering and synchronization
  private configureUrlFiltering(): void {
    this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)
      )
      .subscribe(params => {
        const hasFilterParams = ASSET_LIST_FILTER_PARAMS.some(key => params.has(key));
        const savedFilters = this.listState.load().filters;

        // Coming back without filters in the URL (menu, back link, after saving): restore the
        // filters the user had last, instead of falling back to the default PDT filter.
        if (!hasFilterParams && Object.keys(savedFilters).length > 0) {
          void this.updateQueryParams(savedFilters);
          return;
        }

        this.listState.saveFilters(
          Object.fromEntries(ASSET_LIST_FILTER_PARAMS.map(key => [key, params.getAll(key)]))
        );

        const search = params.get('q')?.trim() ?? '';
        const typeParams = params.getAll('types');
        const statusParams = params.getAll('statuses');
        const storeParams = params.getAll('stores');

        this.searchTerm.set(search);
        this.selectedTypes.set(this.parseSelectedTypes(typeParams));
        this.selectedStatuses.set(this.parseSelectedStatuses(statusParams));
        this.selectedStores.set(this.parseSelectedStores(storeParams));
        this.applyMenuFilters();
      });
  }
  private parseSelectedTypes(values: readonly string[]): string[] {
    if (values.length === 0) {
      return this.getDefaultSelectedTypes();
    }
    if (values.includes('none')) {
      return [];
    }
    const validTypes = new Set(this.typeMenuItems
        .map(item => item.key)
        .filter((key): key is string => key !== null));

    return [...new Set(values.filter(value => validTypes.has(value)))];
  }
  private parseSelectedStatuses(values: readonly string[]): string[] {
    if (values.length === 0) {
      return this.getDefaultSelectedStatuses();
    }
    if (values.includes('none')) {
      return [];
    }
    const validStatuses = new Set(this.getDefaultSelectedStatuses()
    );
    return [...new Set(values.filter(value => validStatuses.has(value)))];
  }
  private parseSelectedStores(values: readonly string[]): string[] {
    return [...new Set(values)];
  }

  private getDefaultSelectedTypes(): string[] {
  return ['PDT'];
  }

  private getDefaultSelectedStatuses(): string[] {
    return this.visibleStatusMenuItems().map(item => item.key).filter((key): key is string => key !== null);
  }

  private configureSearchUrlSync(): void {
  this.searchChanged.pipe(debounceTime(300), takeUntilDestroyed(this.destroyRef))
    .subscribe(search => {
      void this.updateQueryParams({ q: search.trim() || null });
    });
  }
  private updateQueryParams(queryParams: Params): Promise<boolean> {
    return this.router.navigate([], {
      relativeTo: this.route,
      queryParams,
      queryParamsHandling: 'merge',
      replaceUrl: true
    });
  }
}