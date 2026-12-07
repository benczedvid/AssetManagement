import { ChangeDetectionStrategy, Component, computed, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatDialog } from '@angular/material/dialog';
import { MatDividerModule } from '@angular/material/divider';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { MatTabsModule } from '@angular/material/tabs';
import { finalize, forkJoin } from 'rxjs';
import { APPLICATION_PERMISSIONS } from '../../auth/authorization/application-permission';
import { CurrentUserApi } from '../../auth/current-user-api';
import { ASSET_TYPE, ASSET_TYPE_LABELS, AssetType } from '../../assets/models/asset-type';
import { AssetModelDialog, AssetModelDialogData } from '../../catalog/asset-model-dialog/asset-model-dialog';
import { byName, CatalogApi, catalogErrorMessage } from '../../catalog/data-access/catalog-api';
import { CatalogManufacturer, CatalogModel } from '../../catalog/data-access/catalog-models';
import { ManufacturerDialog, ManufacturerDialogData } from '../../catalog/manufacturer-dialog/manufacturer-dialog';
import { SettingsNotifications } from '../shared/settings-notifications';

/**
 * The asset catalog admin page: the manufacturers and the models (types) that can be picked
 * for an asset, by category. Only the administrator can change it; others see it read-only.
 */
@Component({
  selector: 'app-asset-catalog',
  standalone: true,
  imports: [
    FormsModule,
    MatButtonModule,
    MatCardModule,
    MatCheckboxModule,
    MatDividerModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressSpinnerModule,
    MatSelectModule,
    MatTableModule,
    MatTabsModule,
  ],
  templateUrl: './asset-catalog.html',
  styleUrls: ['../shared/settings-page.css', './asset-catalog.css'],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AssetCatalog implements OnInit {
  private readonly api = inject(CatalogApi);
  private readonly dialog = inject(MatDialog);
  private readonly notifications = inject(SettingsNotifications);
  private readonly currentUserApi = inject(CurrentUserApi);
  private readonly destroyRef = inject(DestroyRef);

  readonly assetTypes = ASSET_TYPE.filter(type => type !== 'Unknown');
  readonly typeLabels = ASSET_TYPE_LABELS;

  readonly manufacturerColumns = ['name', 'modelCount', 'assetCount', 'status', 'actions'];
  readonly modelColumns = ['manufacturer', 'assetType', 'name', 'assetCount', 'status', 'actions'];

  readonly canManage = computed(() =>
    this.currentUserApi.currentUser() !== null &&
    this.currentUserApi.hasPermission(APPLICATION_PERMISSIONS.assetCatalogManage));

  readonly loading = signal(true);
  readonly loadFailed = signal(false);
  readonly busyId = signal<string | null>(null);
  readonly manufacturers = signal<CatalogManufacturer[]>([]);
  readonly models = signal<CatalogModel[]>([]);

  readonly showArchived = signal(false);
  readonly manufacturerFilter = signal<string | null>(null);
  readonly assetTypeFilter = signal<AssetType | null>(null);
  readonly search = signal('');

  readonly visibleManufacturers = computed(() =>
    this.manufacturers().filter(manufacturer => this.showArchived() || manufacturer.isActive));

  readonly visibleModels = computed(() => {
    const term = this.search().trim().toLocaleLowerCase('hu-HU');
    const manufacturerId = this.manufacturerFilter();
    const assetType = this.assetTypeFilter();

    return this.models().filter(model =>
      (this.showArchived() || (model.isActive && model.manufacturerIsActive)) &&
      (manufacturerId === null || model.manufacturerId === manufacturerId) &&
      (assetType === null || model.assetType === assetType) &&
      (term.length === 0 || model.name.toLocaleLowerCase('hu-HU').includes(term)));
  });

  readonly activeManufacturerCount = computed(() => this.manufacturers().filter(item => item.isActive).length);
  readonly activeModelCount = computed(() => this.models().filter(item => item.isActive).length);

  typeLabel(model: CatalogModel): string {
    return this.typeLabels[model.assetType];
  }

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.loadFailed.set(false);

    forkJoin({
      manufacturers: this.api.getManufacturers({ includeArchived: true }),
      models: this.api.getModels({ includeArchived: true }),
    })
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: result => {
          this.manufacturers.set([...result.manufacturers].sort(byName));
          this.models.set(result.models);
        },
        error: () => {
          this.loadFailed.set(true);
          this.notifications.error('Az eszközkatalógus nem tölthető be.');
        },
      });
  }

  openManufacturerDialog(manufacturer?: CatalogManufacturer): void {
    this.dialog
      .open<ManufacturerDialog, ManufacturerDialogData, CatalogManufacturer>(ManufacturerDialog, {
        data: { manufacturer },
        autoFocus: 'dialog',
      })
      .afterClosed()
      .subscribe(saved => {
        if (saved) {
          this.notifications.success(manufacturer ? 'A gyártó átnevezve.' : 'A gyártó felvéve.');
          this.load();
        }
      });
  }

  openModelDialog(model?: CatalogModel): void {
    this.dialog
      .open<AssetModelDialog, AssetModelDialogData, CatalogModel>(AssetModelDialog, {
        data: {
          model,
          manufacturerId: this.manufacturerFilter(),
          assetType: this.assetTypeFilter(),
        },
        autoFocus: 'dialog',
      })
      .afterClosed()
      .subscribe(saved => {
        if (saved) {
          this.notifications.success(model ? 'A típus mentve.' : 'A típus felvéve.');
          this.load();
        }
      });
  }

  setManufacturerActive(manufacturer: CatalogManufacturer, isActive: boolean): void {
    this.busyId.set(manufacturer.id);

    this.api.setManufacturerActive(manufacturer.id, isActive)
      .pipe(finalize(() => this.busyId.set(null)))
      .subscribe({
        next: () => {
          this.notifications.success(isActive
            ? `${manufacturer.name} visszaállítva.`
            : `${manufacturer.name} archiválva, a típusai nem választhatók új eszközhöz.`);
          this.load();
        },
        error: error => this.notifications.error(catalogErrorMessage(error, 'A gyártó módosítása sikertelen.')),
      });
  }

  setModelActive(model: CatalogModel, isActive: boolean): void {
    this.busyId.set(model.id);

    this.api.setModelActive(model.id, isActive)
      .pipe(finalize(() => this.busyId.set(null)))
      .subscribe({
        next: () => {
          this.notifications.success(isActive ? `${model.name} visszaállítva.` : `${model.name} archiválva.`);
          this.load();
        },
        error: error => this.notifications.error(catalogErrorMessage(error, 'A típus módosítása sikertelen.')),
      });
  }

  showModelsOf(manufacturer: CatalogManufacturer, tabs: { selectedIndex: number | null }): void {
    this.manufacturerFilter.set(manufacturer.id);
    tabs.selectedIndex = 1;
  }
}
