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
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { Observable, finalize, firstValueFrom } from 'rxjs';

import { ASSET_STATUS_LABELS } from '../../assets/models/asset-status';
import { ASSET_TYPE_LABELS, AssetType } from '../../assets/models/asset-type';
import { InventoriesApi } from '../data-access/inventories-api';
import {
  getProblemMessage,
  INVENTORY_ITEM_RESULT_LABELS,
  INVENTORY_STATUS_LABELS,
  INVENTORY_TYPE_LABELS,
  InventoryCounts,
  InventoryDetails as InventoryDetailsModel,
  InventoryItem,
  InventoryItemResult,
  ScanInventoryItemResponse,
  toUtcDate,
} from '../models/inventory';

type ItemFilter = 'all' | 'pending' | 'missing' | 'unexpected' | AssetType;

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

  readonly typeFilters = computed(() => {
    const counts = new Map<AssetType, number>();

    for (const item of this.items()) {
      counts.set(item.assetType, (counts.get(item.assetType) ?? 0) + 1);
    }

    return [...counts.entries()].map(([assetType, count]) => ({ assetType, count }));
  });

  readonly filteredItems = computed(() => {
    const filter = this.filter();
    const term = this.search().trim().toLocaleLowerCase('hu-HU');

    return this.items()
      .filter(item => {
        switch (filter) {
          case 'all':
            return true;
          case 'pending':
            return item.result === 'Pending';
          case 'missing':
            return item.result === 'Missing';
          case 'unexpected':
            return !item.isExpected;
          default:
            return item.assetType === filter;
        }
      })
      .filter(item =>
        term.length === 0 ||
        [item.inventoryNumber, item.assetName, item.manufacturer, item.model, item.serialNumber, item.rfidTagId]
          .some(value => String(value ?? '').toLocaleLowerCase('hu-HU').includes(term)))
      // Unexpected items first, then by inventory number.
      .sort((a, b) => Number(a.isExpected) - Number(b.isExpected) || a.inventoryNumber - b.inventoryNumber);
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
      title: 'Nem várt tétel eltávolítása',
      message: `A(z) ${item.inventoryNumber} – ${item.assetName} tétel lekerül a leltárívről. Az eszköz nem változik.`,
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
    const label = `${item.inventoryNumber} – ${item.assetName} (${this.assetTypeLabels[item.assetType] ?? item.assetType})`;

    switch (response.outcome) {
      case 'Found':
        return { tone: 'green', text: `${label} megjelölve: Megvan` };
      case 'AlreadyFound':
        return { tone: 'blue', text: `${label} már korábban megvolt.` };
      case 'Unexpected':
        return { tone: 'amber', text: `${label} nem várt eszköz, felkerült a listára.` };
      default:
        return { tone: 'amber', text: `${label} már szerepel nem várt eszközként.` };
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
