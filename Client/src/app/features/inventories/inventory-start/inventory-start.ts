import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { DateAdapter, MAT_DATE_LOCALE, provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelectModule } from '@angular/material/select';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { finalize } from 'rxjs';
import { ASSET_TYPE_LABELS, AssetType } from '../../assets/models/asset-type';
import { InventoriesApi } from '../data-access/inventories-api';
import { HungarianDateAdapter } from './hungarian-date-adapter';
import {
  getProblemMessage,
  INVENTORY_STATUS_LABELS,
  INVENTORY_TYPE_LABELS,
  InventoryPreview,
  InventoryStoreOption,
  InventoryType,
  toUtcDate,
} from '../models/inventory';

export const INVENTORY_NOTE_MAX_LENGTH = 1000;

/** Formats a date as yyyy-MM-dd in local time. */
export function toIsoDate(date: Date): string {
  const month = String(date.getMonth() + 1).padStart(2, '0');
  const day = String(date.getDate()).padStart(2, '0');

  return `${date.getFullYear()}-${month}-${day}`;
}

@Component({
  selector: 'app-inventory-start',
  standalone: true,
  imports: [
    DatePipe,
    FormsModule,
    RouterLink,
    MatButtonModule,
    MatCheckboxModule,
    MatDatepickerModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressSpinnerModule,
    MatSelectModule,
    MatSnackBarModule,
  ],
  providers: [
    provideNativeDateAdapter(),
    { provide: MAT_DATE_LOCALE, useValue: 'hu-HU' },
    { provide: DateAdapter, useClass: HungarianDateAdapter },
  ],
  templateUrl: './inventory-start.html',
  styleUrls: ['../inventories.css', './inventory-start.css'],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class InventoryStart implements OnInit {
  private readonly api = inject(InventoriesApi);
  private readonly router = inject(Router);
  private readonly snackBar = inject(MatSnackBar);
  private readonly destroyRef = inject(DestroyRef);

  readonly assetTypeLabels = ASSET_TYPE_LABELS;
  readonly typeLabels = INVENTORY_TYPE_LABELS;
  readonly statusLabels = INVENTORY_STATUS_LABELS;
  readonly noteMaxLength = INVENTORY_NOTE_MAX_LENGTH;
  readonly toUtcDate = toUtcDate;
  readonly today = toIsoDate(new Date());
  readonly minDueDate = new Date(new Date().setHours(0, 0, 0, 0));

  readonly stores = signal<readonly InventoryStoreOption[]>([]);
  readonly storesLoading = signal(false);
  readonly preview = signal<InventoryPreview | null>(null);
  readonly previewLoading = signal(false);
  readonly error = signal<string | null>(null);
  readonly saving = signal(false);

  /** No inventory type is selected until the user picks one. */
  readonly type = signal<InventoryType | null>(null);
  readonly storeId = signal<string | null>(null);
  readonly dueDate = signal('');
  readonly note = signal('');
  readonly selectedTypes = signal<ReadonlySet<AssetType>>(new Set());

  private previewSequence = 0;

  readonly effectiveTypes = computed<readonly AssetType[]>(() => {
    const rows = this.preview()?.rows ?? [];

    if (this.type() === null) {
      return [];
    }

    if (this.type() === 'It') {
      return rows.map(row => row.assetType);
    }

    const selected = this.selectedTypes();
    return rows.filter(row => selected.has(row.assetType)).map(row => row.assetType);
  });

  readonly expectedTotal = computed(() => {
    const selected = new Set(this.effectiveTypes());

    return (this.preview()?.rows ?? [])
      .filter(row => selected.has(row.assetType))
      .reduce((sum, row) => sum + row.expectedCount, 0);
  });

  readonly dueDateValid = computed(() => /^\d{4}-\d{2}-\d{2}$/.test(this.dueDate()) && this.dueDate() >= this.today);

  readonly canStart = computed(() =>
    !this.saving() &&
    this.type() !== null &&
    this.preview() !== null &&
    this.preview()?.openInventory === null &&
    this.effectiveTypes().length > 0 &&
    this.dueDateValid() &&
    this.note().length <= this.noteMaxLength);

  ngOnInit(): void {
    this.storesLoading.set(true);

    this.api.getStores()
      .pipe(takeUntilDestroyed(this.destroyRef), finalize(() => this.storesLoading.set(false)))
      .subscribe({
        next: stores => this.stores.set(stores),
        error: error => this.error.set(getProblemMessage(error, 'A telephelyek nem tölthetők be.')),
      });
  }

  /** The date picker gives a date, or null while the typed text is not a valid date. */
  setDueDate(value: Date | null): void {
    this.dueDate.set(value && !Number.isNaN(value.getTime()) ? toIsoDate(value) : '');
  }

  selectType(type: InventoryType): void {
    this.type.set(type);
  }

  selectStore(storeId: string | null): void {
    this.storeId.set(storeId);
    this.preview.set(null);
    this.selectedTypes.set(new Set());

    if (!storeId) {
      return;
    }

    const sequence = ++this.previewSequence;
    this.previewLoading.set(true);
    this.error.set(null);

    this.api.getPreview(storeId)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => {
          if (sequence === this.previewSequence) {
            this.previewLoading.set(false);
          }
        }))
      .subscribe({
        next: preview => {
          if (sequence !== this.previewSequence) {
            return;
          }

          this.preview.set(preview);
          // Categories with active assets are selected by default.
          this.selectedTypes.set(new Set(preview.rows.filter(row => row.expectedCount > 0).map(row => row.assetType)));
        },
        error: error => {
          if (sequence === this.previewSequence) {
            this.error.set(getProblemMessage(error, 'A telephely adatai nem tölthetők be.'));
          }
        },
      });
  }

  isSelected(assetType: AssetType): boolean {
    const type = this.type();

    return type === 'It' || (type === 'Store' && this.selectedTypes().has(assetType));
  }

  toggleAssetType(assetType: AssetType, checked: boolean): void {
    const next = new Set(this.selectedTypes());

    if (checked) {
      next.add(assetType);
    } else {
      next.delete(assetType);
    }

    this.selectedTypes.set(next);
  }

  selectAll(): void {
    this.selectedTypes.set(new Set((this.preview()?.rows ?? []).map(row => row.assetType)));
  }

  start(): void {
    const storeId = this.storeId();
    const type = this.type();

    if (!this.canStart() || !storeId || !type) {
      return;
    }

    this.saving.set(true);

    const note = this.note().trim();

    this.api.start({
      storeId,
      type,
      assetTypes: type === 'It' ? null : this.effectiveTypes(),
      dueDate: this.dueDate(),
      note: note.length > 0 ? note : null,
    })
      .pipe(takeUntilDestroyed(this.destroyRef), finalize(() => this.saving.set(false)))
      .subscribe({
        next: inventory => {
          this.snackBar.open(`A(z) ${inventory.code} leltár elindult.`, 'Bezárás', { duration: 4000 });
          void this.router.navigate(['/administration/inventories', inventory.id]);
        },
        error: error => {
          const message = getProblemMessage(error, 'A leltár nem indítható el.');
          this.snackBar.open(message, 'Bezárás', { duration: 7000 });

          // Another user may have started an inventory in the meantime.
          if (error?.status === 409) {
            this.selectStore(storeId);
          }
        },
      });
  }
}
