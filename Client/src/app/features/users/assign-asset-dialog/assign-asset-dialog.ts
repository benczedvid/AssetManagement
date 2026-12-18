import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { finalize, forkJoin } from 'rxjs';

import { getAssignmentErrorMessage } from '../../assets/asset-user-assignment/asset-user-assignment';
import { AssetApi } from '../../assets/data-access/asset-api';
import { ASSET_STATUS_LABELS } from '../../assets/models/asset-status';
import { ASSET_TYPE_LABELS } from '../../assets/models/asset-type';
import { GetAssetsResponse } from '../../assets/models/get-assets-response';
import { ApplicationUsersApi } from '../data-access/application-users-api';

export interface AssignAssetDialogData {
  readonly userId: string;
  readonly userName: string;
}

/** Maximum number of search results shown at once. */
const MAX_RESULTS = 50;

/**
 * Dialog for adding an asset to an application user.
 *
 * The search filters on the asset's data (name, inventory number, serial number,
 * manufacturer, model, type, store, RFID, IMEI, MAC addresses). Selecting a result
 * shows the asset's details. Disposed assets and the user's own assets are not
 * offered. An asset that belongs to another user can be reassigned after an
 * explicit confirmation. The dialog closes with `true` after a successful save.
 */
@Component({
  selector: 'app-assign-asset-dialog',
  standalone: true,
  imports: [
    MatButtonModule,
    MatCheckboxModule,
    MatDialogModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
  ],
  templateUrl: './assign-asset-dialog.html',
  styleUrl: './assign-asset-dialog.css',
})
export class AssignAssetDialog implements OnInit {
  private readonly assetApi = inject(AssetApi);
  private readonly applicationUsersApi = inject(ApplicationUsersApi);
  private readonly dialogRef = inject(MatDialogRef<AssignAssetDialog, boolean>);

  readonly data = inject<AssignAssetDialogData>(MAT_DIALOG_DATA);

  readonly assets = signal<readonly GetAssetsResponse[]>([]);
  readonly userNames = signal<ReadonlyMap<string, string>>(new Map());
  readonly isLoading = signal(false);
  readonly loadError = signal<string | null>(null);

  readonly searchText = signal('');
  readonly selectedAsset = signal<GetAssetsResponse | null>(null);
  readonly reassignConfirmed = signal(false);
  readonly isSaving = signal(false);
  readonly saveError = signal<string | null>(null);

  /** Assets that can be added to this user. */
  private readonly candidates = computed(() =>
    this.assets().filter(asset =>
      asset.assetStatus !== 'Disposed' &&
      asset.assignedUserId !== this.data.userId));

  private readonly matches = computed(() => {
    const terms = normalize(this.searchText()).split(/\s+/).filter(term => term.length > 0);

    if (terms.length === 0) {
      return this.candidates();
    }

    return this.candidates().filter(asset => {
      const haystack = this.searchableText(asset);

      return terms.every(term => haystack.includes(term));
    });
  });

  readonly results = computed(() => this.matches().slice(0, MAX_RESULTS));
  readonly matchCount = computed(() => this.matches().length);

  readonly selectedAssetOwnerName = computed(() => {
    const asset = this.selectedAsset();

    if (asset?.assignedUserId == null) {
      return null;
    }

    return this.userNames().get(asset.assignedUserId) ?? 'Ismeretlen felhasználó';
  });

  readonly canSave = computed(() =>
    this.selectedAsset() !== null &&
    !this.isSaving() &&
    (this.selectedAssetOwnerName() === null || this.reassignConfirmed()));

  readonly statusLabels = ASSET_STATUS_LABELS;
  readonly typeLabels = ASSET_TYPE_LABELS;

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.isLoading.set(true);
    this.loadError.set(null);

    forkJoin({
      assets: this.assetApi.getAll(),
      users: this.applicationUsersApi.getAllIncludingInactive(),
    })
      .pipe(finalize(() => this.isLoading.set(false)))
      .subscribe({
        next: ({ assets, users }) => {
          this.assets.set(
            [...assets].sort((first, second) =>
              first.assetName.localeCompare(second.assetName, 'hu-HU', { numeric: true }) ||
              (first.inventoryNumber ?? 0) - (second.inventoryNumber ?? 0)));
          this.userNames.set(new Map(users.map(user => [user.id, user.displayName])));
        },
        error: (error: HttpErrorResponse) => {
          console.error('Az eszközök betöltése sikertelen.', error);
          this.loadError.set('Az eszközök listája nem tölthető be.');
        },
      });
  }

  updateSearch(value: string): void {
    this.searchText.set(value);
  }

  selectAsset(asset: GetAssetsResponse): void {
    this.selectedAsset.set(asset);
    this.reassignConfirmed.set(false);
    this.saveError.set(null);
  }

  backToResults(): void {
    this.selectedAsset.set(null);
    this.reassignConfirmed.set(false);
    this.saveError.set(null);
  }

  ownerName(asset: GetAssetsResponse): string | null {
    return asset.assignedUserId == null
      ? null
      : this.userNames().get(asset.assignedUserId) ?? 'Ismeretlen felhasználó';
  }

  save(): void {
    const asset = this.selectedAsset();

    if (asset === null || !this.canSave()) {
      return;
    }

    this.isSaving.set(true);
    this.saveError.set(null);

    this.assetApi
      .assignUser(asset.assetId, this.data.userId)
      .pipe(finalize(() => this.isSaving.set(false)))
      .subscribe({
        next: () => this.dialogRef.close(true),
        error: (error: HttpErrorResponse) => {
          console.error('Az eszköz hozzárendelése sikertelen.', error);
          this.saveError.set(getAssignmentErrorMessage(error));
        },
      });
  }

  private searchableText(asset: GetAssetsResponse): string {
    return normalize([
      asset.assetName,
      String(asset.inventoryNumber ?? ''),
      asset.serialNumber,
      asset.manufacturer,
      asset.model,
      this.typeLabels[asset.assetType],
      asset.assetType,
      asset.assignedStoreNumber,
      asset.rfidTagId ?? '',
      asset.imei ?? '',
      asset.macAddress ?? '',
      asset.wifiMacAddress ?? '',
      asset.operatingSystem ?? '',
    ].join(' '));
  }
}

function normalize(value: string): string {
  return value
    .toLocaleLowerCase('hu-HU')
    .normalize('NFD')
    .replace(/[̀-ͯ]/g, '')
    .trim();
}
