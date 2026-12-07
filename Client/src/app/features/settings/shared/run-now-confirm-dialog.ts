import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogModule } from '@angular/material/dialog';
import { MatButtonModule } from '@angular/material/button';

export interface RunNowConfirmDialogData {
  title: string;
  testMode: boolean;
}

/**
 * Asks for confirmation before a scheduled e-mail is sent manually.
 * Closes with true when confirmed.
 */
@Component({
  selector: 'app-run-now-confirm-dialog',
  standalone: true,
  imports: [MatDialogModule, MatButtonModule],
  template: `
    <h2 mat-dialog-title id="run-now-confirmation-title">Futtatás most</h2>

    <mat-dialog-content>
      <p>Biztosan elindítod most: <strong>{{ data.title }}</strong>?</p>
      <p>
        @if (data.testMode) {
          Teszt mód be van kapcsolva, a levél <strong>csak a teszt címzetteknek</strong> megy ki.
        } @else {
          A levél <strong>az éles címzetteknek</strong> megy ki.
        }
      </p>
    </mat-dialog-content>

    <mat-dialog-actions align="end">
      <button mat-button type="button" [mat-dialog-close]="false" cdkFocusInitial>Mégse</button>
      <button mat-flat-button type="button" [mat-dialog-close]="true">Indítás</button>
    </mat-dialog-actions>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RunNowConfirmDialog {
  readonly data = inject<RunNowConfirmDialogData>(MAT_DIALOG_DATA);
}
