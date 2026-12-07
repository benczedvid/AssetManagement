import { inject, Injectable } from '@angular/core';
import { MatSnackBar } from '@angular/material/snack-bar';

/**
 * The usual application snackbar feedback for the settings pages.
 */
@Injectable({
  providedIn: 'root',
})
export class SettingsNotifications {
  private readonly snackBar = inject(MatSnackBar);

  success(message: string): void {
    this.open(message, 'asset-management-success', 4000);
  }

  warning(message: string): void {
    this.open(message, 'asset-management-warning', 7000);
  }

  error(message: string): void {
    this.open(message, 'asset-management-error', 7000);
  }

  private open(message: string, panelClass: string, duration: number): void {
    this.snackBar.open(message, 'Bezárás', {
      duration,
      horizontalPosition: 'end',
      verticalPosition: 'bottom',
      politeness: panelClass === 'asset-management-success' ? 'polite' : 'assertive',
      panelClass: ['asset-management-snackbar', panelClass],
    });
  }
}
