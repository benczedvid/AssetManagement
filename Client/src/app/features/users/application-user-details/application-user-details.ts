import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, OnInit, signal, TemplateRef, ViewChild } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatDialog, MatDialogModule } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { finalize, firstValueFrom, forkJoin } from 'rxjs';

import { getAssignmentErrorMessage } from '../../assets/asset-user-assignment/asset-user-assignment';
import { AssetApi } from '../../assets/data-access/asset-api';
import { ASSET_STATUS_LABELS, AssetStatus } from '../../assets/models/asset-status';
import { ASSET_TYPE_LABELS, AssetType } from '../../assets/models/asset-type';
import { APPLICATION_ROLE_LABELS, ApplicationRole } from '../../auth/data-access/models/application-role';
import { CurrentUserApi } from '../../auth/current-user-api';
import { AssignAssetDialog, AssignAssetDialogData } from '../assign-asset-dialog/assign-asset-dialog';
import { ApplicationUsersApi } from '../data-access/application-users-api';
import { HandoverDocumentPdf } from '../handover-documents/handover-document-pdf';
import {
  HANDOVER_DOCUMENT_TYPE_LABELS,
  HANDOVER_DOCUMENT_TYPES,
  HandoverDocumentType,
} from '../handover-documents/handover-document-text';
import { ApplicationUserAsset, ApplicationUserDetails } from '../models/application-user-details';

/**
 * Details page of an application user: profile data and the assigned assets.
 *
 * Assets can be added through a search dialog and removed from the user.
 * The rows can be selected with checkboxes; an acknowledgement of receipt
 * (handover or recapture document) can be printed for the selected assets.
 */
@Component({
  selector: 'app-application-user-details',
  standalone: true,
  imports: [
    DatePipe,
    RouterLink,
    MatButtonModule,
    MatCheckboxModule,
    MatDialogModule,
    MatFormFieldModule,
    MatIconModule,
    MatSelectModule,
    MatTableModule,
  ],
  templateUrl: './application-user-details.html',
  styleUrl: './application-user-details.css',
})
export class ApplicationUserDetailsPage implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly applicationUsersApi = inject(ApplicationUsersApi);
  private readonly assetApi = inject(AssetApi);
  private readonly currentUserApi = inject(CurrentUserApi);
  private readonly dialog = inject(MatDialog);
  private readonly handoverDocumentPdf = inject(HandoverDocumentPdf);

  @ViewChild('removeConfirmation', { static: true })
  private removeConfirmationTemplate!: TemplateRef<{ $implicit: ApplicationUserAsset }>;

  @ViewChild('recaptureConfirmation', { static: true })
  private recaptureConfirmationTemplate!: TemplateRef<{ $implicit: readonly ApplicationUserAsset[] }>;

  readonly documentTypes = HANDOVER_DOCUMENT_TYPES;
  readonly documentTypeLabels = HANDOVER_DOCUMENT_TYPE_LABELS;

  readonly displayedColumns: readonly string[] = [
    'select',
    'inventoryNumber',
    'assetName',
    'assetType',
    'manufacturerModel',
    'serialNumber',
    'store',
    'assetStatus',
    'actions',
  ];

  readonly user = signal<ApplicationUserDetails | null>(null);
  readonly isLoading = signal(true);
  readonly loadError = signal<string | null>(null);

  readonly removingAssetId = signal<string | null>(null);
  readonly actionError = signal<string | null>(null);
  readonly actionSuccess = signal<string | null>(null);

  readonly canManageAssets = computed(() => this.currentUserApi.canManageAssets());

  readonly assets = computed(() => this.user()?.assets ?? []);

  /** The selected document type for printing. */
  readonly documentType = signal<HandoverDocumentType>('PermanentHandover');
  readonly isPrinting = signal(false);

  /** The selected asset rows: the assets that go into the printed document. */
  readonly selectedAssetIds = signal<ReadonlySet<string>>(new Set());
  readonly selectedCount = computed(() => this.selectedAssetIds().size);
  readonly allSelected = computed(() =>
    this.assets().length > 0 && this.selectedAssetIds().size === this.assets().length);
  readonly someSelected = computed(() =>
    this.selectedAssetIds().size > 0 && !this.allSelected());

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    const userId = this.route.snapshot.paramMap.get('id');

    if (!userId) {
      this.isLoading.set(false);
      this.loadError.set('A felhasználó azonosítója hiányzik az útvonalból.');
      return;
    }

    this.isLoading.set(this.user() === null);
    this.loadError.set(null);

    this.applicationUsersApi
      .getDetails(userId)
      .pipe(finalize(() => this.isLoading.set(false)))
      .subscribe({
        next: user => {
          this.user.set(user);
          // Keep only the selected rows that are still on the list.
          const ids = new Set(user.assets.map(asset => asset.assetId));
          this.selectedAssetIds.update(selected => new Set([...selected].filter(id => ids.has(id))));
        },
        error: (error: HttpErrorResponse) => {
          console.error('A felhasználó betöltése sikertelen.', error);
          this.loadError.set(error.status === 404
            ? 'A felhasználó nem található.'
            : 'A felhasználó adatai nem tölthetők be.');
        },
      });
  }

  isSelected(asset: ApplicationUserAsset): boolean {
    return this.selectedAssetIds().has(asset.assetId);
  }

  toggleAsset(asset: ApplicationUserAsset, checked: boolean): void {
    this.selectedAssetIds.update(selected => {
      const next = new Set(selected);

      if (checked) {
        next.add(asset.assetId);
      } else {
        next.delete(asset.assetId);
      }

      return next;
    });
  }

  toggleAll(checked: boolean): void {
    this.selectedAssetIds.set(checked ? new Set(this.assets().map(asset => asset.assetId)) : new Set());
  }

  /**
   * Prints the selected document type for the selected assets as one PDF.
   *
   * The handover-giver is the logged-in user, the recipient is this user.
   * A recapture document also removes the assets from the user, after a confirmation.
   */
  async printDocument(): Promise<void> {
    const current = this.user();
    const selected = this.assets().filter(asset => this.isSelected(asset));
    const type = this.documentType();

    if (current === null || selected.length === 0 || this.isPrinting()) {
      return;
    }

    if (type === 'Recapture') {
      const confirmed = await firstValueFrom(this.dialog
        .open<unknown, unknown, boolean>(this.recaptureConfirmationTemplate, { data: selected, width: '30rem', maxWidth: '95vw' })
        .afterClosed());

      if (!confirmed) {
        return;
      }
    }

    this.isPrinting.set(true);
    this.actionError.set(null);
    this.actionSuccess.set(null);

    try {
      await this.handoverDocumentPdf.download({
        type,
        assets: selected,
        recipientName: current.displayName,
        handedOverByName: this.currentUserApi.currentUser()?.displayName ?? '',
        printedAt: new Date(),
      });
    } catch (error) {
      console.error('A dokumentum elkészítése sikertelen.', error);
      this.actionError.set('A dokumentum nem készíthető el. Próbáld újra.');
      this.isPrinting.set(false);
      return;
    }

    if (type !== 'Recapture') {
      this.actionSuccess.set('A dokumentum elkészült.');
      this.isPrinting.set(false);
      return;
    }

    forkJoin(selected.map(asset => this.assetApi.assignUser(asset.assetId, null, true)))
      .pipe(finalize(() => this.isPrinting.set(false)))
      .subscribe({
        next: () => {
          this.actionSuccess.set(selected.length === 1
            ? 'A dokumentum elkészült, az eszköz hozzárendelése megszűnt.'
            : `A dokumentum elkészült, ${selected.length} eszköz hozzárendelése megszűnt.`);
          this.load();
        },
        error: (error: HttpErrorResponse) => {
          console.error('A visszavett eszközök eltávolítása sikertelen.', error);
          this.actionError.set(`A dokumentum elkészült, de a hozzárendelés megszüntetése sikertelen: ${getAssignmentErrorMessage(error)}`);
          this.load();
        },
      });
  }

  openAddAssetDialog(): void {
    const current = this.user();

    if (current === null) {
      return;
    }

    this.actionError.set(null);
    this.actionSuccess.set(null);

    this.dialog
      .open<AssignAssetDialog, AssignAssetDialogData, boolean>(AssignAssetDialog, {
        data: { userId: current.id, userName: current.displayName },
        width: '44rem',
        maxWidth: '95vw',
        autoFocus: 'first-tabbable',
      })
      .afterClosed()
      .subscribe(added => {
        if (added) {
          this.actionSuccess.set('Az eszköz hozzáadva a felhasználóhoz.');
          this.load();
        }
      });
  }

  removeAsset(asset: ApplicationUserAsset): void {
    if (this.removingAssetId() !== null) {
      return;
    }

    this.dialog
      .open<unknown, unknown, boolean>(this.removeConfirmationTemplate, { data: asset, width: '28rem', maxWidth: '95vw' })
      .afterClosed()
      .subscribe(confirmed => {
        if (!confirmed) {
          return;
        }

        this.removingAssetId.set(asset.assetId);
        this.actionError.set(null);
        this.actionSuccess.set(null);

        this.assetApi
          .assignUser(asset.assetId, null)
          .pipe(finalize(() => this.removingAssetId.set(null)))
          .subscribe({
            next: () => {
              this.actionSuccess.set(`${asset.assetName} eltávolítva a felhasználótól.`);
              this.load();
            },
            error: (error: HttpErrorResponse) => {
              console.error('Az eszköz eltávolítása sikertelen.', error);
              this.actionError.set(getAssignmentErrorMessage(error));
            },
          });
      });
  }

  roleLabel(role: ApplicationRole): string {
    return APPLICATION_ROLE_LABELS[role] ?? role;
  }

  typeLabel(type: AssetType): string {
    return ASSET_TYPE_LABELS[type] ?? type;
  }

  statusLabel(status: AssetStatus): string {
    return ASSET_STATUS_LABELS[status] ?? status;
  }
}
