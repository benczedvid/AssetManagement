import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { CatalogApi, catalogErrorMessage } from '../data-access/catalog-api';
import { CatalogManufacturer } from '../data-access/catalog-models';

export interface ManufacturerDialogData {
  /** The manufacturer to rename; a new one is created when missing. */
  readonly manufacturer?: CatalogManufacturer;
}

/**
 * Creates or renames a manufacturer. Closes with the saved manufacturer.
 */
@Component({
  selector: 'app-manufacturer-dialog',
  standalone: true,
  imports: [MatButtonModule, MatDialogModule, MatFormFieldModule, MatInputModule, ReactiveFormsModule],
  template: `
    <h2 mat-dialog-title>{{ data.manufacturer ? 'Gyártó átnevezése' : 'Új gyártó' }}</h2>

    <mat-dialog-content>
      @if (data.manufacturer && data.manufacturer.assetCount > 0) {
        <p class="dialog-hint">Az új név a gyártó {{ data.manufacturer.assetCount }} eszközén is megjelenik.</p>
      }

      <mat-form-field appearance="outline" class="dialog-field">
        <mat-label>Gyártó neve</mat-label>
        <input matInput [formControl]="name" maxlength="200" cdkFocusInitial (keydown.enter)="save()" />
        @if (name.hasError('required')) {
          <mat-error>A név kötelező.</mat-error>
        }
      </mat-form-field>

      @if (error()) {
        <p class="dialog-error" role="alert">{{ error() }}</p>
      }
    </mat-dialog-content>

    <mat-dialog-actions align="end">
      <button mat-button type="button" mat-dialog-close>Mégse</button>
      <button mat-flat-button type="button" [disabled]="saving()" (click)="save()">Mentés</button>
    </mat-dialog-actions>
  `,
  styleUrl: '../catalog-dialog.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ManufacturerDialog {
  readonly data = inject<ManufacturerDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<ManufacturerDialog, CatalogManufacturer>>(MatDialogRef);
  private readonly api = inject(CatalogApi);

  readonly name = new FormControl(this.data.manufacturer?.name ?? '', {
    nonNullable: true,
    validators: [Validators.required, Validators.maxLength(200)],
  });

  readonly saving = signal(false);
  readonly error = signal<string | null>(null);

  save(): void {
    if (this.saving()) {
      return;
    }

    const name = this.name.value.trim();

    if (name.length === 0) {
      this.name.setValue('');
      this.name.markAsTouched();
      return;
    }

    this.saving.set(true);
    this.error.set(null);

    const request = this.data.manufacturer
      ? this.api.renameManufacturer(this.data.manufacturer.id, name)
      : this.api.createManufacturer(name);

    request.subscribe({
      next: manufacturer => this.dialogRef.close(manufacturer),
      error: error => {
        this.error.set(catalogErrorMessage(error, 'A gyártó mentése sikertelen.'));
        this.saving.set(false);
      },
    });
  }
}
