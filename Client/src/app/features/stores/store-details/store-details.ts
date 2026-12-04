import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { StoreApiService } from '../data-access/store-api';
import { GetStoreByIdResponse } from '../data-access/models/get-store-by-id-response';
import { StoreAssetSummaryRow } from '../data-access/models/store-asset-summary';
import { ASSET_TYPE, ASSET_TYPE_LABELS, AssetType } from '../../assets/models/asset-type';
import { COUNTRY_CODE_LABELS, PUBLIC_SPACE_LABELS } from '../../../shared/models/address-model';

/** One editable row of the asset type table. */
interface EditableRow {
  readonly assetType: AssetType;
  readonly activeCount: number;
  readonly inactiveCount: number;
  readonly totalCount: number;
  /** The value in the input: empty string means no target. */
  readonly targetInput: string;
  /** True for a category added on this page and not saved yet. */
  readonly isNew: boolean;
}

/**
 * Store details: the store's data on a card, and below it the assets of the
 * store per asset type with the target counts, which can be set here.
 *
 * Active: In_Store and Used_In_Store. Inactive: every other status except
 * Disposed. Discrepancy = (active + inactive) - target, negative when assets are missing.
 */
@Component({
  selector: 'app-store-details',
  imports: [RouterLink],
  templateUrl: './store-details.html',
})
export class StoreDetails implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly storeApiService = inject(StoreApiService);

  readonly assetTypeLabels = ASSET_TYPE_LABELS;
  readonly countryCodeLabels = COUNTRY_CODE_LABELS;
  readonly publicSpaceLabels = PUBLIC_SPACE_LABELS;

  readonly storeId = signal<string>('');
  readonly store = signal<GetStoreByIdResponse | null>(null);
  readonly rows = signal<readonly EditableRow[]>([]);
  readonly isLoading = signal(true);
  readonly loadError = signal<string | null>(null);
  readonly isSaving = signal(false);
  readonly saveError = signal<string | null>(null);
  readonly saveSuccess = signal(false);

  readonly isAddingCategory = signal(false);
  readonly newCategoryType = signal<AssetType | ''>('');
  readonly newCategoryTarget = signal('');

  /** Known asset types that are not in the table yet. */
  readonly addableAssetTypes = computed(() => {
    const listed = new Set(this.rows().map(row => row.assetType));
    return ASSET_TYPE.filter(type => type !== 'Unknown' && !listed.has(type));
  });

  readonly hasInvalidTarget = computed(() => this.rows().some(row => !this.isValidTarget(row.targetInput)));

  ngOnInit(): void {
    this.storeId.set(this.route.snapshot.paramMap.get('id') ?? '');
    this.load();
  }

  load(): void {
    const id = this.storeId();
    this.isLoading.set(true);
    this.loadError.set(null);

    forkJoin({
      store: this.storeApiService.getById(id),
      summary: this.storeApiService.getAssetSummary(id),
    }).subscribe({
      next: ({ store, summary }) => {
        this.store.set(store);
        this.setRows(summary.rows);
        this.isLoading.set(false);
      },
      error: error => {
        console.error('Az áruház betöltése sikertelen.', error);
        this.loadError.set(error?.status === 404 ? 'Az áruház nem található.' : 'Az áruház adatai jelenleg nem tölthetőek be.');
        this.isLoading.set(false);
      },
    });
  }

  updateTarget(assetType: AssetType, value: string): void {
    this.saveSuccess.set(false);
    this.rows.update(rows => rows.map(row => row.assetType === assetType ? { ...row, targetInput: value.trim() } : row));
  }

  /** The discrepancy shown for the current input, or null when no target is set. */
  discrepancyOf(row: EditableRow): number | null {
    if (row.targetInput === '' || !this.isValidTarget(row.targetInput)) {
      return null;
    }

    return row.totalCount - Number(row.targetInput);
  }

  isValidTarget(value: string): boolean {
    return value === '' || /^\d+$/.test(value);
  }

  formatDiscrepancy(value: number): string {
    return value > 0 ? `+${value}` : value < 0 ? `−${Math.abs(value)}` : '0';
  }

  openAddCategory(): void {
    this.newCategoryType.set('');
    this.newCategoryTarget.set('');
    this.isAddingCategory.set(true);
  }

  cancelAddCategory(): void {
    this.isAddingCategory.set(false);
  }

  addCategory(): void {
    const assetType = this.newCategoryType();
    const target = this.newCategoryTarget().trim();

    if (assetType === '' || !this.isValidTarget(target)) {
      return;
    }

    this.saveSuccess.set(false);
    this.rows.update(rows => this.sortRows([
      ...rows,
      { assetType, activeCount: 0, inactiveCount: 0, totalCount: 0, targetInput: target, isNew: true },
    ]));
    this.isAddingCategory.set(false);
  }

  save(): void {
    if (this.isSaving() || this.hasInvalidTarget()) {
      return;
    }

    this.isSaving.set(true);
    this.saveError.set(null);
    this.saveSuccess.set(false);

    const targets = this.rows().map(row => ({
      assetType: row.assetType,
      targetCount: row.targetInput === '' ? null : Number(row.targetInput),
    }));

    this.storeApiService.setAssetTargets(this.storeId(), { targets }).subscribe({
      next: summary => {
        this.setRows(summary.rows);
        this.isSaving.set(false);
        this.saveSuccess.set(true);
      },
      error: error => {
        console.error('A meghatározott értékek mentése sikertelen.', error);
        this.saveError.set('A meghatározott értékeket nem sikerült menteni.');
        this.isSaving.set(false);
      },
    });
  }

  private setRows(rows: readonly StoreAssetSummaryRow[]): void {
    this.rows.set(this.sortRows(rows.map(row => ({
      assetType: row.assetType,
      activeCount: row.activeCount,
      inactiveCount: row.inactiveCount,
      totalCount: row.totalCount,
      targetInput: row.targetCount === null ? '' : String(row.targetCount),
      isNew: false,
    }))));
  }

  private sortRows(rows: readonly EditableRow[]): readonly EditableRow[] {
    return [...rows].sort((a, b) => ASSET_TYPE.indexOf(a.assetType) - ASSET_TYPE.indexOf(b.assetType));
  }
}
