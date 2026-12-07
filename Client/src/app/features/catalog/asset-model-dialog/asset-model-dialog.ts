import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { Observable, switchMap } from 'rxjs';
import { ASSET_TYPE, ASSET_TYPE_LABELS, AssetType } from '../../assets/models/asset-type';
import { byName, CatalogApi, catalogErrorMessage } from '../data-access/catalog-api';
import { CatalogManufacturer, CatalogModel } from '../data-access/catalog-models';

/** The manufacturer select value that asks for a new manufacturer. */
export const NEW_MANUFACTURER = '__new__';

export interface AssetModelDialogData {
  /** The model to edit; a new one is created when missing. */
  readonly model?: CatalogModel;
  /** Pre-selected category of a new model. */
  readonly assetType?: AssetType | null;
  /** The category cannot be changed (used from the asset form). */
  readonly lockAssetType?: boolean;
  /** Pre-selected manufacturer of a new model. */
  readonly manufacturerId?: string | null;
}

/**
 * Creates or edits a model of the asset catalog. A new model can also bring a new manufacturer.
 * Closes with the saved model.
 */
@Component({
  selector: 'app-asset-model-dialog',
  standalone: true,
  imports: [MatButtonModule, MatDialogModule, MatFormFieldModule, MatInputModule, MatSelectModule, ReactiveFormsModule],
  template: `
    <h2 mat-dialog-title>{{ data.model ? 'Típus szerkesztése' : 'Új típus felvétele' }}</h2>

    <mat-dialog-content>
      <p class="dialog-hint">
        @if (data.model) {
          @if (data.model.assetCount > 0) {
            A típust {{ data.model.assetCount }} eszköz használja: az új név rajtuk is megjelenik, a kategória nem módosítható.
          } @else {
            A típust még egy eszköz sem használja.
          }
        } @else {
          A típus a mentés után azonnal választható az eszköz felvételekor.
        }
      </p>

      <form [formGroup]="form" (ngSubmit)="save()">
        <mat-form-field appearance="outline" class="dialog-field">
          <mat-label>Gyártó</mat-label>
          <mat-select formControlName="manufacturerId">
            @for (manufacturer of manufacturers(); track manufacturer.id) {
              <mat-option [value]="manufacturer.id">{{ manufacturer.name }}</mat-option>
            }
            @if (!data.model) {
              <mat-option [value]="newManufacturer">+ Új gyártó</mat-option>
            }
          </mat-select>
          @if (form.controls.manufacturerId.hasError('required')) {
            <mat-error>Válassz gyártót.</mat-error>
          }
        </mat-form-field>

        @if (isNewManufacturer()) {
          <mat-form-field appearance="outline" class="dialog-field">
            <mat-label>Új gyártó neve</mat-label>
            <input matInput formControlName="newManufacturerName" maxlength="200" />
            @if (form.controls.newManufacturerName.hasError('required')) {
              <mat-error>Add meg a gyártó nevét.</mat-error>
            }
          </mat-form-field>
        }

        <mat-form-field appearance="outline" class="dialog-field">
          <mat-label>Kategória</mat-label>
          <mat-select formControlName="assetType">
            @for (type of assetTypes; track type) {
              <mat-option [value]="type">{{ typeLabels[type] }}</mat-option>
            }
          </mat-select>
          @if (form.controls.assetType.hasError('required')) {
            <mat-error>Válassz kategóriát.</mat-error>
          }
        </mat-form-field>

        <mat-form-field appearance="outline" class="dialog-field">
          <mat-label>Típus neve</mat-label>
          <input matInput formControlName="name" maxlength="200" />
          @if (form.controls.name.hasError('required')) {
            <mat-error>A típus neve kötelező.</mat-error>
          }
        </mat-form-field>

        @if (error()) {
          <p class="dialog-error" role="alert">{{ error() }}</p>
        }
      </form>
    </mat-dialog-content>

    <mat-dialog-actions align="end">
      <button mat-button type="button" mat-dialog-close>Mégse</button>
      <button mat-flat-button type="button" [disabled]="saving()" (click)="save()">Mentés</button>
    </mat-dialog-actions>
  `,
  styleUrl: '../catalog-dialog.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AssetModelDialog implements OnInit {
  readonly data = inject<AssetModelDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<AssetModelDialog, CatalogModel>>(MatDialogRef);
  private readonly api = inject(CatalogApi);

  readonly newManufacturer = NEW_MANUFACTURER;
  readonly assetTypes = ASSET_TYPE.filter(type => type !== 'Unknown');
  readonly typeLabels = ASSET_TYPE_LABELS;

  readonly manufacturers = signal<CatalogManufacturer[]>([]);
  readonly saving = signal(false);
  readonly error = signal<string | null>(null);

  readonly form = new FormGroup({
    manufacturerId: new FormControl(this.data.model?.manufacturerId ?? this.data.manufacturerId ?? '', {
      nonNullable: true,
      validators: [Validators.required],
    }),
    newManufacturerName: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(200)] }),
    assetType: new FormControl<AssetType | ''>(this.data.model?.assetType ?? this.data.assetType ?? '', {
      nonNullable: true,
      validators: [Validators.required],
    }),
    name: new FormControl(this.data.model?.name ?? '', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(200)],
    }),
  });

  private readonly manufacturerValue = toSignal(this.form.controls.manufacturerId.valueChanges, {
    initialValue: this.form.controls.manufacturerId.value,
  });

  readonly isNewManufacturer = computed(() => this.manufacturerValue() === NEW_MANUFACTURER);

  ngOnInit(): void {
    if (this.data.model) {
      this.form.controls.manufacturerId.disable();

      if (this.data.model.assetCount > 0) {
        this.form.controls.assetType.disable();
      }
    }

    if (this.data.lockAssetType) {
      this.form.controls.assetType.disable();
    }

    this.form.controls.manufacturerId.valueChanges.subscribe(value => {
      const nameControl = this.form.controls.newManufacturerName;
      nameControl.setValidators(value === NEW_MANUFACTURER
        ? [Validators.required, Validators.maxLength(200)]
        : [Validators.maxLength(200)]);
      nameControl.updateValueAndValidity();
    });

    this.api.getManufacturers({ includeArchived: true }).subscribe({
      next: manufacturers => this.manufacturers.set(
        manufacturers
          .filter(manufacturer => manufacturer.isActive || manufacturer.id === this.data.model?.manufacturerId)
          .sort(byName)),
      error: () => this.error.set('A gyártók nem tölthetők be.'),
    });
  }

  save(): void {
    if (this.saving()) {
      return;
    }

    const value = this.form.getRawValue();
    this.form.controls.name.setValue(value.name.trim());
    this.form.controls.newManufacturerName.setValue(value.newManufacturerName.trim());

    if (this.form.invalid || !value.assetType) {
      this.form.markAllAsTouched();
      return;
    }

    const assetType = value.assetType;
    const name = value.name.trim();

    this.saving.set(true);
    this.error.set(null);

    let request: Observable<CatalogModel>;

    if (this.data.model) {
      request = this.api.updateModel(this.data.model.id, { assetType, name });
    } else if (value.manufacturerId === NEW_MANUFACTURER) {
      request = this.api.createManufacturer(value.newManufacturerName.trim()).pipe(
        switchMap(manufacturer => {
          // Keep the new manufacturer if the model fails, so a retry does not create it twice.
          this.manufacturers.update(list => [...list, manufacturer].sort(byName));
          this.form.controls.manufacturerId.setValue(manufacturer.id);
          return this.api.createModel({ manufacturerId: manufacturer.id, assetType, name });
        }));
    } else {
      request = this.api.createModel({ manufacturerId: value.manufacturerId, assetType, name });
    }

    request.subscribe({
      next: model => this.dialogRef.close(model),
      error: error => {
        this.error.set(catalogErrorMessage(error, 'A típus mentése sikertelen.'));
        this.saving.set(false);
      },
    });
  }
}
