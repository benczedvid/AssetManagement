import { DestroyRef, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { Observable, Subscription } from 'rxjs';
import { AssetType } from '../../assets/models/asset-type';
import { byName, CatalogApi } from '../data-access/catalog-api';

/** An entry of the manufacturer or model dropdown. */
export interface CatalogOption {
  readonly id: string;
  readonly name: string;
}

/**
 * The value an asset keeps even though it can no longer be picked (archived since).
 */
export interface KeptCatalogValue {
  readonly manufacturerId: string;
  readonly manufacturerName: string;
  readonly modelId: string;
  readonly modelName: string;
}

/**
 * Drives the category → manufacturer → model dropdowns of the asset forms.
 *
 * Picking a category loads the manufacturers that have an active model in it; picking a
 * manufacturer loads its active models in that category. Changing the category clears the
 * manufacturer and the model; changing the manufacturer clears the model. A list with a single
 * entry is picked automatically. The manufacturer and model controls are disabled until their
 * list is loaded.
 */
export class CatalogCascade {
  readonly manufacturers = signal<CatalogOption[]>([]);
  readonly models = signal<CatalogOption[]>([]);
  readonly manufacturersLoading = signal(false);
  readonly modelsLoading = signal(false);
  readonly error = signal<string | null>(null);

  private kept: KeptCatalogValue | null = null;
  private manufacturerRequest?: Subscription;
  private modelRequest?: Subscription;

  constructor(
    private readonly api: CatalogApi,
    private readonly assetType: { readonly value: AssetType | ''; readonly valueChanges: Observable<unknown> },
    private readonly manufacturerId: FormControl<string>,
    private readonly modelId: FormControl<string>,
    destroyRef: DestroyRef,
  ) {
    manufacturerId.disable({ emitEvent: false });
    modelId.disable({ emitEvent: false });

    assetType.valueChanges
      .pipe(takeUntilDestroyed(destroyRef))
      .subscribe(() => {
        this.kept = null;
        this.loadManufacturers(null, null);
      });

    manufacturerId.valueChanges
      .pipe(takeUntilDestroyed(destroyRef))
      .subscribe(value => this.loadModels(value, null));
  }

  /**
   * Fills the dropdowns for an existing asset. The current manufacturer and model stay
   * selectable even if they have been archived since.
   */
  start(value: KeptCatalogValue | null): void {
    this.kept = value;
    this.loadManufacturers(value?.manufacturerId ?? null, value?.modelId ?? null);
  }

  /** Reloads the lists and selects the given model, for example after it was just created. */
  select(manufacturerId: string, modelId: string): void {
    this.loadManufacturers(manufacturerId, modelId);
  }

  private currentAssetType(): AssetType | null {
    const value = this.assetType.value;
    return value && value !== 'Unknown' ? value : null;
  }

  private loadManufacturers(selectManufacturerId: string | null, selectModelId: string | null): void {
    this.manufacturerRequest?.unsubscribe();
    this.modelRequest?.unsubscribe();

    this.manufacturerId.setValue('', { emitEvent: false });
    this.modelId.setValue('', { emitEvent: false });
    this.manufacturerId.disable({ emitEvent: false });
    this.modelId.disable({ emitEvent: false });
    this.manufacturers.set([]);
    this.models.set([]);
    this.error.set(null);

    const assetType = this.currentAssetType();

    if (!assetType) {
      return;
    }

    this.manufacturersLoading.set(true);

    this.manufacturerRequest = this.api.getManufacturers({ assetType }).subscribe({
      next: manufacturers => {
        const options: CatalogOption[] = manufacturers.map(item => ({ id: item.id, name: item.name }));

        if (this.kept && !options.some(item => item.id === this.kept!.manufacturerId)) {
          options.push({ id: this.kept.manufacturerId, name: `${this.kept.manufacturerName} (archivált)` });
        }

        options.sort(byName);
        this.manufacturers.set(options);
        this.manufacturersLoading.set(false);
        this.manufacturerId.enable({ emitEvent: false });

        const selected = selectManufacturerId ?? (options.length === 1 ? options[0].id : null);

        if (selected) {
          this.manufacturerId.setValue(selected, { emitEvent: false });
          this.loadModels(selected, selectModelId);
        }
      },
      error: () => {
        this.manufacturersLoading.set(false);
        this.error.set('A gyártók listáját nem sikerült betölteni.');
      },
    });
  }

  private loadModels(manufacturerId: string, selectModelId: string | null): void {
    this.modelRequest?.unsubscribe();
    this.modelId.setValue('', { emitEvent: false });
    this.modelId.disable({ emitEvent: false });
    this.models.set([]);

    const assetType = this.currentAssetType();

    if (!assetType || !manufacturerId) {
      return;
    }

    this.modelsLoading.set(true);

    this.modelRequest = this.api.getModels({ assetType, manufacturerId }).subscribe({
      next: models => {
        const options: CatalogOption[] = models.map(item => ({ id: item.id, name: item.name }));

        if (this.kept &&
            this.kept.manufacturerId === manufacturerId &&
            !options.some(item => item.id === this.kept!.modelId)) {
          options.push({ id: this.kept.modelId, name: `${this.kept.modelName} (archivált)` });
        }

        options.sort(byName);
        this.models.set(options);
        this.modelsLoading.set(false);
        this.modelId.enable({ emitEvent: false });

        const selected = selectModelId ?? (options.length === 1 ? options[0].id : null);

        if (selected) {
          this.modelId.setValue(selected, { emitEvent: false });
        }
      },
      error: () => {
        this.modelsLoading.set(false);
        this.error.set('A típusok listáját nem sikerült betölteni.');
      },
    });
  }
}
