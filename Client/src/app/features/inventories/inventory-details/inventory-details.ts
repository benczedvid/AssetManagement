import { DatePipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  OnInit,
  TemplateRef,
  ViewChild,
  computed,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatChipsModule } from '@angular/material/chips';
import { MatDialog, MatDialogModule } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatSortModule, Sort } from '@angular/material/sort';
import { MatTableModule } from '@angular/material/table';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { Observable, finalize, firstValueFrom } from 'rxjs';

import { ASSET_STATUS_LABELS, AssetStatus } from '../../assets/models/asset-status';
import { ASSET_TYPE_LABELS, AssetType } from '../../assets/models/asset-type';
import { CurrentUserApi } from '../../auth/current-user-api';
import { InventoriesApi } from '../data-access/inventories-api';
import {
  getProblemMessage,
  INVENTORY_ITEM_RESULT_LABELS,
  INVENTORY_STATUS_LABELS,
  INVENTORY_TYPE_LABELS,
  InventoryCounts,
  InventoryDetails as InventoryDetailsModel,
  InventoryInactiveAsset,
  InventoryItem,
  InventoryItemResult,
  ScanInventoryItemResponse,
  toUtcDate,
} from '../models/inventory';

type ItemFilter = 'all' | 'pending' | 'missing' | 'unexpected' | 'inactive' | AssetType;

/**
 * One row of the table: an item of the sheet, or an inactive asset of the store that is only shown.
 */
export interface InventoryRow {
  readonly key: string;
  readonly item: InventoryItem | null;
  readonly inactiveAsset: InventoryInactiveAsset | null;
  readonly inventoryNumber: number | null;
  readonly assetName: string;
  readonly manufacturer: string;
  readonly model: string;
  readonly assetType: AssetType;
  readonly serialNumber: string;
  readonly rfidTagId: string | null;
}

export function buildInventoryRows(
  items: readonly InventoryItem[],
  inactiveAssets: readonly InventoryInactiveAsset[],
): InventoryRow[] {
  return [
    ...items.map(item => ({ ...pickAssetFields(item), key: item.id, item, inactiveAsset: null })),
    ...inactiveAssets.map(asset => ({ ...pickAssetFields(asset), key: `inactive-${asset.assetId}`, item: null, inactiveAsset: asset })),
  ];
}

function pickAssetFields(source: InventoryItem | InventoryInactiveAsset) {
  return {
    inventoryNumber: source.inventoryNumber,
    assetName: source.assetName,
    manufacturer: source.manufacturer,
    model: source.model,
    assetType: source.assetType,
    serialNumber: source.serialNumber,
    rfidTagId: source.rfidTagId,
  };
}

/** Rank of the default order: unknown assets, items of the sheet, then the inactive assets. */
function defaultRank(row: InventoryRow): number {
  if (row.item === null) {
    return 2;
  }

  return row.item.isExpected ? 1 : 0;
}

export function sortInventoryRows(rows: readonly InventoryRow[], sort: Sort): InventoryRow[] {
  const direction = sort.direction === 'desc' ? -1 : 1;

  const compare = (a: InventoryRow, b: InventoryRow): number => {
    switch (sort.direction ? sort.active : '') {
      case 'inventoryNumber':
        return direction * ((a.inventoryNumber ?? 0) - (b.inventoryNumber ?? 0));
      case 'serialNumber':
        return direction * a.serialNumber.localeCompare(b.serialNumber, 'hu-HU', { numeric: true, sensitivity: 'base' });
      case 'assetName':
        return direction * a.assetName.localeCompare(b.assetName, 'hu-HU', { numeric: true, sensitivity: 'base' });
      case 'rfidTagId':
        return direction * (a.rfidTagId ?? '').localeCompare(b.rfidTagId ?? '', 'hu-HU', { numeric: true, sensitivity: 'base' });
      default:
        return defaultRank(a) - defaultRank(b);
    }
  };

  // Tie-break: the inventory number when it is shown, otherwise the serial number.
  return [...rows].sort((a, b) =>
    compare(a, b) ||
    (a.inventoryNumber ?? 0) - (b.inventoryNumber ?? 0) ||
    a.serialNumber.localeCompare(b.serialNumber, 'hu-HU', { numeric: true, sensitivity: 'base' }));
}

/** The short label of an asset in messages: the inventory number when it is shown, otherwise the serial number. */
export function inventoryAssetLabel(asset: { readonly inventoryNumber: number | null; readonly serialNumber: string; readonly assetName: string }): string {
  return asset.inventoryNumber !== null ? `${asset.inventoryNumber} – ${asset.assetName}` : `${asset.assetName} (${asset.serialNumber})`;
}

interface ConfirmationData {
  readonly title: string;
  readonly message: string;
  readonly confirmLabel: string;
}

interface ScanMessage {
  readonly tone: 'green' | 'amber' | 'red' | 'blue';
  readonly text: string;
}

/** Counts the items the same way as the API. */
export function countInventoryItems(items: readonly InventoryItem[]): InventoryCounts {
  const expected = items.filter(item => item.isExpected);

  return {
    expectedCount: expected.length,
    pendingCount: expected.filter(item => item.result === 'Pending').length,
    foundCount: expected.filter(item => item.result === 'Found').length,
    missingCount: expected.filter(item => item.result === 'Missing').length,
    unexpectedCount: items.length - expected.length,
  };
}

@Component({
  selector: 'app-inventory-details',
  standalone: true,
  imports: [
    DatePipe,
    FormsModule,
    RouterLink,
    MatButtonModule,
    MatChipsModule,
    MatDialogModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatSortModule,
    MatTableModule,
    MatProgressBarModule,
    MatProgressSpinnerModule,
    MatSnackBarModule,
  ],
  templateUrl: './inventory-details.html',
  styleUrls: ['../inventories.css', './inventory-details.css'],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class InventoryDetails implements OnInit {
  private readonly api = inject(InventoriesApi);
  private readonly currentUserApi = inject(CurrentUserApi);
  private readonly route = inject(ActivatedRoute);
  private readonly dialog = inject(MatDialog);
  private readonly snackBar = inject(MatSnackBar);
  private readonly destroyRef = inject(DestroyRef);

  @ViewChild('confirmationDialog', { static: true })
  private confirmationDialog!: TemplateRef<{ $implicit: ConfirmationData }>;

  @ViewChild('scanInput')
  private scanInput?: ElementRef<HTMLInputElement>;

  readonly assetTypeLabels = ASSET_TYPE_LABELS;
  readonly assetStatusLabels = ASSET_STATUS_LABELS;
  readonly resultLabels = INVENTORY_ITEM_RESULT_LABELS;
  readonly statusLabels = INVENTORY_STATUS_LABELS;
  readonly typeLabels = INVENTORY_TYPE_LABELS;
  readonly toUtcDate = toUtcDate;

  readonly inventory = signal<InventoryDetailsModel | null>(null);
  readonly items = signal<readonly InventoryItem[]>([]);
  readonly inactiveAssets = signal<readonly InventoryInactiveAsset[]>([]);
  readonly sort = signal<Sort>({ active: '', direction: '' });
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly busyItemIds = signal<ReadonlySet<string>>(new Set());
  readonly actionInProgress = signal(false);

  readonly scanCode = signal('');
  readonly scanning = signal(false);
  readonly scanMessage = signal<ScanMessage | null>(null);
  readonly filter = signal<ItemFilter>('all');
  readonly search = signal('');

  readonly counts = computed(() => countInventoryItems(this.items()));
  readonly checkedCount = computed(() => this.counts().expectedCount - this.counts().pendingCount);
  readonly progress = computed(() => {
    const expected = this.counts().expectedCount;
    return expected === 0 ? 100 : Math.round((this.checkedCount() / expected) * 100);
  });

  readonly isInProgress = computed(() => this.inventory()?.status === 'InProgress');
  readonly canCountNow = computed(() => this.isInProgress() && this.inventory()?.canCount === true);
  readonly canManage = computed(() => this.inventory()?.canManage === true);

  readonly rows = computed(() => buildInventoryRows(this.items(), this.inactiveAssets()));

  /**
   * The inventory number is shown only on IT inventories, and only to central users (IT, headquarters).
   * The API sends it only then as well; store users and store inventories never get it.
   */
  readonly showInventoryNumber = computed(() =>
    this.inventory()?.type === 'It' &&
    this.currentUserApi.hasAnyRole('ApplicationAdministrator', 'HotlineAgent', 'CentralUser'));

  readonly displayedColumns = computed(() => [
    ...(this.showInventoryNumber() ? ['inventoryNumber'] : []),
    'assetName',
    'assetType',
    'serialNumber',
    'rfidTagId',
    'result',
    ...(this.canCountNow() ? ['actions'] : []),
  ]);

  readonly typeFilters = computed(() => {
    const counts = new Map<AssetType, number>();

    for (const row of this.rows()) {
      counts.set(row.assetType, (counts.get(row.assetType) ?? 0) + 1);
    }

    return [...counts.entries()].map(([assetType, count]) => ({ assetType, count }));
  });

  readonly filteredRows = computed(() => {
    const filter = this.filter();
    const term = this.search().trim().toLocaleLowerCase('hu-HU');

    const rows = this.rows()
      .filter(row => {
        switch (filter) {
          case 'all':
            return true;
          case 'pending':
            return row.item?.result === 'Pending';
          case 'missing':
            return row.item?.result === 'Missing';
          case 'unexpected':
            return row.item !== null && !row.item.isExpected;
          case 'inactive':
            return row.inactiveAsset !== null;
          default:
            return row.assetType === filter;
        }
      })
      .filter(row =>
        term.length === 0 ||
        [this.showInventoryNumber() ? row.inventoryNumber : null, row.assetName, row.manufacturer, row.model, row.serialNumber, row.rfidTagId]
          .some(value => String(value ?? '').toLocaleLowerCase('hu-HU').includes(term)));

    return sortInventoryRows(rows, this.sort());
  });

  ngOnInit(): void {
    this.route.paramMap
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(params => {
        const id = params.get('id');
        if (id) {
          this.load(id);
        }
      });
  }

  load(id: string): void {
    this.loading.set(true);
    this.error.set(null);

    this.api.getById(id)
      .pipe(takeUntilDestroyed(this.destroyRef), finalize(() => this.loading.set(false)))
      .subscribe({
        next: inventory => this.setInventory(inventory),
        error: error => this.error.set(getProblemMessage(error, 'A leltár nem tölthető be.')),
      });
  }

  reload(): void {
    const inventory = this.inventory();
    if (inventory) {
      this.load(inventory.id);
    }
  }

  setFilter(value: ItemFilter | null | undefined): void {
    this.filter.set(value ?? 'all');
  }

  readonly trackRow = (_: number, row: InventoryRow): string => row.key;

  typeLabel(assetType: AssetType): string {
    return this.assetTypeLabels[assetType] ?? assetType;
  }

  statusLabel(status: AssetStatus | null): string {
    return status ? this.assetStatusLabels[status] ?? status : '';
  }

  resultLabel(item: InventoryItem): string {
    return this.resultLabels[item.result] ?? item.result;
  }

  setSort(sort: Sort): void {
    this.sort.set(sort);
  }

  submitScan(): void {
    const inventory = this.inventory();
    const code = this.scanCode().trim();

    if (!inventory || !code || this.scanning() || !this.canCountNow()) {
      return;
    }

    this.scanning.set(true);

    this.api.scan(inventory.id, code)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => {
          this.scanning.set(false);
          this.scanCode.set('');
          // Keep the focus for the next scan, also with a barcode reader.
          setTimeout(() => this.scanInput?.nativeElement.focus());
        }))
      .subscribe({
        next: response => {
          this.upsertItem(response.item);
          this.scanMessage.set(this.describeScan(response));
        },
        error: error => this.scanMessage.set({
          tone: 'red',
          text: `${code}: ${getProblemMessage(error, 'A beolvasás nem sikerült.')}`,
        }),
      });
  }

  mark(item: InventoryItem, result: Exclude<InventoryItemResult, 'Unexpected'>): void {
    const inventory = this.inventory();

    if (!inventory || !this.canCountNow()) {
      return;
    }

    this.runItemAction(item.id, this.api.markItem(inventory.id, item.id, { result, note: item.note }), updated => this.upsertItem(updated));
  }

  async remove(item: InventoryItem): Promise<void> {
    const inventory = this.inventory();

    if (!inventory || !this.canCountNow()) {
      return;
    }

    const confirmed = await this.confirm({
      title: 'Ismeretlen eszköz eltávolítása',
      message: `A(z) ${inventoryAssetLabel(item)} tétel lekerül a leltárívről. Az eszköz nem változik.`,
      confirmLabel: 'Eltávolítás',
    });

    if (confirmed) {
      this.runItemAction(item.id, this.api.removeUnexpectedItem(inventory.id, item.id), () =>
        this.items.update(items => items.filter(existing => existing.id !== item.id)));
    }
  }

  async submit(): Promise<void> {
    const inventory = this.inventory();
    if (!inventory) {
      return;
    }

    const pending = this.counts().pendingCount;
    const confirmed = await this.confirm({
      title: 'Számolás beküldése',
      message: pending > 0
        ? `${pending} tétel még nem ellenőrzött. Beküldéskor ezek Hiányzik státuszba kerülnek. Beküldöd a számolást jóváhagyásra?`
        : 'Beküldöd a számolást jóváhagyásra?',
      confirmLabel: 'Beküldés',
    });

    if (confirmed) {
      this.runInventoryAction(this.api.submit(inventory.id), 'A számolás beküldve jóváhagyásra.');
    }
  }

  async approve(): Promise<void> {
    const inventory = this.inventory();
    if (!inventory) {
      return;
    }

    const confirmed = await this.confirm({
      title: 'Leltár jóváhagyása',
      message: 'A jóváhagyás lezárja a leltárt, és e-mailt küld az áruháznak. Az eszközök nem változnak.',
      confirmLabel: 'Jóváhagyás',
    });

    if (confirmed) {
      this.runInventoryAction(this.api.approve(inventory.id), 'A leltár lezárva.');
    }
  }

  async reopen(): Promise<void> {
    const inventory = this.inventory();
    if (!inventory) {
      return;
    }

    const confirmed = await this.confirm({
      title: 'Visszaküldés javításra',
      message: 'A leltár újra számolható lesz. A beküldéskor automatikusan hiányzónak jelölt tételek újra ellenőrizendők lesznek.',
      confirmLabel: 'Visszaküldés',
    });

    if (confirmed) {
      this.runInventoryAction(this.api.reopen(inventory.id), 'A leltár visszaküldve javításra.');
    }
  }

  async cancel(): Promise<void> {
    const inventory = this.inventory();
    if (!inventory) {
      return;
    }

    const confirmed = await this.confirm({
      title: 'Leltár visszavonása',
      message: 'A visszavont leltár nem folytatható, és erről e-mail megy az áruháznak. Biztosan visszavonod?',
      confirmLabel: 'Visszavonás',
    });

    if (confirmed) {
      this.runInventoryAction(this.api.cancel(inventory.id), 'A leltár visszavonva.');
    }
  }

  isBusy(itemId: string): boolean {
    return this.busyItemIds().has(itemId);
  }

  resultTone(item: InventoryItem): string {
    switch (item.result) {
      case 'Found':
        return 'green';
      case 'Missing':
        return 'red';
      case 'Unexpected':
        return 'amber';
      default:
        return 'gray';
    }
  }

  statusTone(): string {
    switch (this.inventory()?.status) {
      case 'InProgress':
        return 'blue';
      case 'Submitted':
        return 'amber';
      case 'Approved':
        return 'green';
      default:
        return 'gray';
    }
  }

  private setInventory(inventory: InventoryDetailsModel): void {
    this.inventory.set(inventory);
    this.items.set(inventory.items);
    this.inactiveAssets.set(inventory.inactiveAssets ?? []);
  }

  private upsertItem(item: InventoryItem): void {
    this.items.update(items => {
      const index = items.findIndex(existing => existing.id === item.id);

      if (index < 0) {
        return [...items, item];
      }

      const next = [...items];
      next[index] = item;
      return next;
    });
  }

  private describeScan(response: ScanInventoryItemResponse): ScanMessage {
    const item = response.item;
    const label = `${inventoryAssetLabel(item)} (${this.assetTypeLabels[item.assetType] ?? item.assetType})`;

    switch (response.outcome) {
      case 'Found':
        return { tone: 'green', text: `${label} megjelölve: Megvan` };
      case 'AlreadyFound':
        return { tone: 'blue', text: `${label} már korábban megvolt.` };
      case 'Unexpected':
        return { tone: 'amber', text: `${label} ismeretlen eszköz (nem erre a leltárra tartozik), felkerült a listára.` };
      default:
        return { tone: 'amber', text: `${label} már szerepel ismeretlen eszközként.` };
    }
  }

  private runItemAction<T>(itemId: string, request: Observable<T>, onSuccess: (value: T) => void): void {
    this.busyItemIds.update(ids => new Set(ids).add(itemId));

    request
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.busyItemIds.update(ids => {
          const next = new Set(ids);
          next.delete(itemId);
          return next;
        })))
      .subscribe({
        next: value => onSuccess(value),
        error: error => {
          this.showMessage(getProblemMessage(error, 'A művelet nem sikerült.'));

          // The inventory may have been submitted or closed in the meantime.
          if (error?.status === 409) {
            this.reload();
          }
        },
      });
  }

  private runInventoryAction(request: Observable<InventoryDetailsModel>, successMessage: string): void {
    this.actionInProgress.set(true);

    request
      .pipe(takeUntilDestroyed(this.destroyRef), finalize(() => this.actionInProgress.set(false)))
      .subscribe({
        next: inventory => {
          this.setInventory(inventory);
          this.showMessage(successMessage);
        },
        error: error => {
          this.showMessage(getProblemMessage(error, 'A művelet nem sikerült.'));

          if (error?.status === 409) {
            this.reload();
          }
        },
      });
  }

  private async confirm(data: ConfirmationData): Promise<boolean> {
    const dialogRef = this.dialog.open<unknown, ConfirmationData, boolean>(this.confirmationDialog, {
      data,
      width: '440px',
      maxWidth: '94vw',
      autoFocus: 'first-tabbable',
      restoreFocus: true,
    });

    const result = await firstValueFrom(dialogRef.afterClosed(), { defaultValue: false });

    return result === true && !this.destroyRef.destroyed;
  }

  private showMessage(message: string): void {
    if (!this.destroyRef.destroyed) {
      this.snackBar.open(message, 'Bezárás', { duration: 5000 });
    }
  }
}
