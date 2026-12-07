import { Component, computed, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatDialog } from '@angular/material/dialog';
import { Router, RouterLink } from '@angular/router';
import { AssetApi } from '../data-access/asset-api';
import { ASSET_TYPE, ASSET_TYPE_LABELS, AssetType } from '../models/asset-type';
import { ASSET_STATUS_LABELS, ASSET_STATUSES, AssetStatus } from '../models/asset-status';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { CreateAssetRequest } from '../models/create-asset-request';
import { GetStoresResponse } from '../../stores/data-access/models/get-stores-response';
import { StoreApiService } from '../../stores/data-access/store-api';
import { NotificationService } from '../../../core/notifications/notification-service';
import { VendorApiService } from '../../vendors/data-access/vendor-api';
import { GetVendorsResponse } from '../../vendors/data-access/models/get-vendors-response';
import { MatAutocompleteModule, MatAutocompleteSelectedEvent } from '@angular/material/autocomplete';
import { ApplicationUsersApi } from '../../users/data-access/application-users-api';
import { ApplicationUserListItem } from '../../users/models/application-user-list-item';
import { CatalogApi } from '../../catalog/data-access/catalog-api';
import { CatalogModel } from '../../catalog/data-access/catalog-models';
import { CatalogCascade } from '../../catalog/asset-model-picker/catalog-cascade';
import { AssetModelDialog, AssetModelDialogData } from '../../catalog/asset-model-dialog/asset-model-dialog';
import { CurrentUserApi } from '../../auth/current-user-api';
import { APPLICATION_PERMISSIONS } from '../../auth/authorization/application-permission';

/** Maximum number of suggestions shown in the user dropdown. */
const MAX_USER_SUGGESTIONS = 50;

const MAC_ADDRESS_PATTERN = /^$|^([0-9A-F]{2}:){5}[0-9A-F]{2}$/;

@Component({
  selector: 'app-asset-create',
  imports: [RouterLink, ReactiveFormsModule, MatAutocompleteModule],
  templateUrl: './asset-create.html',
  styleUrl: './asset-create.css',
})


export class AssetCreate implements OnInit {
  private readonly assetApi = inject(AssetApi);
  private readonly router = inject(Router);
  private readonly notificationService = inject(NotificationService);
  readonly assetTypes = ASSET_TYPE;
  readonly assetStatuses = ASSET_STATUSES;

  readonly typeLabels = ASSET_TYPE_LABELS;
  readonly statusLabels = ASSET_STATUS_LABELS;

  private readonly storeApi = inject(StoreApiService);
  readonly storesLoading = signal(true);
  readonly storesError = signal<string | null>(null);
  readonly stores = signal<readonly GetStoresResponse[]>([]);

  private readonly vendorApi = inject(VendorApiService);
  readonly vendorsLoading = signal(true);
  readonly vendorsError = signal<string | null>(null);
  readonly vendors = signal<readonly GetVendorsResponse[]>([]);

  private readonly applicationUsersApi = inject(ApplicationUsersApi);
  readonly usersLoading = signal(true);
  readonly usersError = signal<string | null>(null);
  readonly users = signal<readonly ApplicationUserListItem[]>([]);
  /** Text typed into the user search field. */
  readonly userSearchText = signal('');
  /** The user picked from the dropdown; its id is stored in assignedUserId. */
  readonly selectedUser = signal<ApplicationUserListItem | null>(null);

  private readonly matchingUsers = computed(() => {
    const term = normalizeSearchText(this.userSearchText());
    const users = this.users();

    return term.length === 0
      ? users
      : users.filter(user =>
          normalizeSearchText(user.displayName).includes(term) ||
          normalizeSearchText(user.mail ?? '').includes(term));
  });

  readonly filteredUsers = computed(() => this.matchingUsers().slice(0, MAX_USER_SUGGESTIONS));
  readonly hasMoreUserMatches = computed(() => this.matchingUsers().length > MAX_USER_SUGGESTIONS);

  /** Text was typed into the user field but no user was picked from the list. */
  readonly userSelectionInvalid = computed(() =>
    this.userSearchText().trim().length > 0 && this.selectedUser() === null);

  readonly isSaving = signal(false);
  readonly saveError = signal<string | null>(null);

  readonly form = new FormGroup({
    assetName: new FormControl('', {
      nonNullable: true,
      validators: [
        Validators.required,
        Validators.maxLength(200)
      ]
    }),
    assetType: new FormControl<AssetType | ''>('',
      {
        nonNullable: true,
        validators: [Validators.required]
      }),
    assetStatus: new FormControl<AssetStatus >('Unknown',
      {
        nonNullable: true,
        validators: [Validators.required]
      }),
    // Picked from the catalog: the manufacturers of the chosen category, then their models.
    manufacturerId: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    assetModelId: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    serialNumber: new FormControl('',
      {
        nonNullable: true,
        validators: [Validators.required, Validators.maxLength(200)]
      }),
    rfidTagId: new FormControl('',
      {
        nonNullable: true,
        validators: [Validators.maxLength(200)]
      }),
    macAddress: new FormControl('',
      {
        nonNullable: true,
        validators: [Validators.pattern(MAC_ADDRESS_PATTERN)]
      }),
    wifiMacAddress: new FormControl('',
      {
        nonNullable: true,
        validators: [Validators.pattern(MAC_ADDRESS_PATTERN)]
      }),
    imei: new FormControl('', { nonNullable: true }),
    operatingSystem: new FormControl('', { nonNullable: true }),
    operatingSystemVersion: new FormControl('', { nonNullable: true }),
    warrantyEndDate: new FormControl('', 
      { nonNullable: true,
        validators: [
          Validators.pattern(/^\d{4}-(0[1-9]|1[0-2])-(0[1-9]|[12]\d|3[01])$/)]
      }),
    assignedStoreId: new FormControl('',
      {
        nonNullable: true,
        validators: [
          Validators.required,
        ]
      }),
    // Filled only by picking a user from the searchable dropdown.
    assignedUserId: new FormControl('', { nonNullable: true }),
      assignedVendorId: new FormControl('',
      {
        nonNullable: true,
        validators: [
          Validators.pattern(
            /^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[1-5][0-9a-fA-F]{3}-[89abAB][0-9a-fA-F]{3}-[0-9a-fA-F]{12}$/
          )
        ]
      }),
  });

  private readonly dialog = inject(MatDialog);
  private readonly currentUserApi = inject(CurrentUserApi);

  readonly catalog = new CatalogCascade(
    inject(CatalogApi),
    this.form.controls.assetType,
    this.form.controls.manufacturerId,
    this.form.controls.assetModelId,
    inject(DestroyRef));

  readonly canManageCatalog = computed(() =>
    this.currentUserApi.currentUser() !== null &&
    this.currentUserApi.hasPermission(APPLICATION_PERMISSIONS.assetCatalogManage));

  private readonly assetTypeValue = toSignal(this.form.controls.assetType.valueChanges, {
    initialValue: this.form.controls.assetType.value,
  });

  readonly manufacturerPlaceholder = computed(() => {
    if (this.catalog.manufacturersLoading()) {
      return 'Betöltés…';
    }

    if (!this.assetTypeValue()) {
      return 'Előbb válassz kategóriát';
    }

    return this.catalog.manufacturers().length === 0 ? 'Ebben a kategóriában még nincs gyártó' : 'Válassz gyártót';
  });

  readonly modelPlaceholder = computed(() => {
    if (this.catalog.modelsLoading()) {
      return 'Betöltés…';
    }

    return this.catalog.manufacturers().length > 0 && this.catalog.models().length > 0
      ? 'Válassz típust'
      : 'Előbb válassz gyártót';
  });

  /** Admin only: adds a missing model to the catalog and selects it. */
  openNewModelDialog(): void {
    const assetType = this.form.controls.assetType.value;

    if (!assetType) {
      return;
    }

    this.dialog
      .open<AssetModelDialog, AssetModelDialogData, CatalogModel>(AssetModelDialog, {
        data: {
          assetType,
          lockAssetType: true,
          manufacturerId: this.form.controls.manufacturerId.value || null,
        },
        autoFocus: 'dialog',
      })
      .afterClosed()
      .subscribe(model => {
        if (model) {
          this.catalog.select(model.manufacturerId, model.id);
          this.notificationService.success(`${model.manufacturerName} ${model.name} felvéve a katalógusba.`);
        }
      });
  }

  ngOnInit(): void {
    this.loadStores();
    this.loadVendors();
    this.loadUsers();
  }

  save(): void {
    if (this.form.invalid || !this.form.controls.assetModelId.value || this.userSelectionInvalid() || this.isSaving()) {
      this.form.markAllAsTouched();
      this.notificationService.error('Az eszköz mentése sikertelen. Kérlek ellenőrizd az adatokat.');
      return;
    }
    const value = this.form.getRawValue();

    if (!value.assetType || !value.assetModelId) {
      return;
    }

    const request: CreateAssetRequest = {
      assetName: value.assetName.trim(),
      assetType: value.assetType,
      assetStatus: value.assetStatus,
      assetModelId: value.assetModelId,
      serialNumber: value.serialNumber,
      macAddress: this.toNullable(value.macAddress),
      wifiMacAddress: this.toNullable(value.wifiMacAddress),
      imei: this.toNullable(value.imei),
      operatingSystem: this.toNullable(value.operatingSystem),
      operatingSystemVersion: this.toNullable(value.operatingSystemVersion),
      assignedStoreId: value.assignedStoreId,
      assignedUserId: this.toNullable(value.assignedUserId),
      assignedVendorId: this.toNullable(value.assignedVendorId),
      rfidTagId: this.toNullable(value.rfidTagId),
      warrantyEndDate: this.toNullable(value.warrantyEndDate)
    };

    this.isSaving.set(true);
    this.saveError.set(null);

    this.assetApi.create(request).subscribe(
      {
        next: () => {
          void this.router.navigate(['/asset-list']);
          this.notificationService.success('Az eszköz sikeresen létrehozva.');
        },
        error: error => {
          console.error("Az eszköz létrehozása sikertelen", error);
          this.notificationService.error('Az eszköz mentése sikertelen. Kérlek ellenőrizd az adatokat.');
          this.saveError.set("Az eszköz mentése sikertelen. Kérlek ellenőrizd az adatokat.");
          this.isSaving.set(false);
        }
      }
    )
  }

  private toNullable(value: string): string | null {
    const trimmedValue = value.trim();
    return trimmedValue.length > 0 ? trimmedValue : null;
  };

  formatMacAddress(controlName: 'macAddress' | 'wifiMacAddress', event: Event): void {
    const input = event.target as HTMLInputElement;
    const hexadecimalCharacters = input.value
      .toUpperCase()
      .replace(/[^0-9A-F]/g, '')
      .slice(0, 12);

    const formattedValue = hexadecimalCharacters
      .match(/.{1,2}/g)
      ?.join(':')
      ?? '';

    input.value = formattedValue;

    this.form.controls[controlName].setValue(formattedValue, { emitEvent: false })
    this.form.controls[controlName].markAsDirty();
  }

  loadStores(): void {
    this.storesLoading.set(true);
    this.storesError.set(null);

    this.storeApi.getAll().subscribe({
      next: stores => {
        const sortedStores = [...stores].sort((a, b) => parseInt(a.storeNumber, 10) - parseInt(b.storeNumber, 10));
        this.stores.set(sortedStores);
        this.storesLoading.set(false);
      },
      error: error => {
        console.error("Az áruházlista betöltése sikertelen.", error);
        this.storesError.set("Az áruházakat jelenleg nem lehet betölteni.");
        this.storesLoading.set(false);
      }
    })
  }
  loadVendors(): void {
    this.vendorsLoading.set(true);
    this.vendorsError.set(null);
    this.vendorApi.getAll().subscribe({
      next: vendors => {
        const sortedVendors = [...vendors].sort();
        this.vendors.set(sortedVendors);
        this.vendorsLoading.set(false);
      },
      error: error => {
        console.error("A beszállítói lista betöltése sikertelen.", error);
        this.vendorsError.set("A beszállítókat jelengleg nem lehet betölteni.");
        this.vendorsLoading.set(false);
      }
    })
  }

  loadUsers(): void {
    this.usersLoading.set(true);
    this.usersError.set(null);

    this.applicationUsersApi.getAssignable().subscribe({
      next: users => {
        this.users.set(
          [...users].sort((first, second) => first.displayName.localeCompare(second.displayName, 'hu-HU')));
        this.usersLoading.set(false);
      },
      error: error => {
        console.error('A felhasználók listájának betöltése sikertelen.', error);
        this.usersError.set('A felhasználókat jelenleg nem lehet betölteni.');
        this.usersLoading.set(false);
      }
    });
  }

  displayUser = (user: ApplicationUserListItem | string | null): string => {
    if (user === null) {
      return '';
    }

    return typeof user === 'string' ? user : user.displayName;
  };

  updateUserSearch(value: string): void {
    this.userSearchText.set(value);

    // Typing after a selection drops the selection until a user is picked again.
    const selected = this.selectedUser();

    if (selected !== null && selected.displayName !== value) {
      this.setSelectedUser(null);
    }
  }

  selectUser(event: MatAutocompleteSelectedEvent): void {
    const user = event.option.value as ApplicationUserListItem;

    this.userSearchText.set(user.displayName);
    this.setSelectedUser(user);
  }

  clearUser(input: HTMLInputElement): void {
    input.value = '';
    this.userSearchText.set('');
    this.setSelectedUser(null);
  }

  private setSelectedUser(user: ApplicationUserListItem | null): void {
    this.selectedUser.set(user);
    this.form.controls.assignedUserId.setValue(user?.id ?? '');
    this.form.controls.assignedUserId.markAsDirty();
  }
}

/** Lower-cases and strips accents so that "arpad" matches "Árpád". */
function normalizeSearchText(value: string): string {
  return value
    .toLocaleLowerCase('hu-HU')
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .trim();
}
