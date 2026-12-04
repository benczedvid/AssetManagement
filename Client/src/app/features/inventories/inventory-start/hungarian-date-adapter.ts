import { Injectable } from '@angular/core';
import { NativeDateAdapter } from '@angular/material/core';

/**
 * Date adapter for the Hungarian date format (2026.12.31.), so that a date can be
 * typed as well as picked. It also reads 2026-12-31 and 2026. 12. 31.
 */
@Injectable()
export class HungarianDateAdapter extends NativeDateAdapter {
  override parse(value: unknown, parseFormat?: unknown): Date | null {
    if (typeof value === 'string') {
      const trimmed = value.trim();

      if (trimmed.length === 0) {
        return null;
      }

      const match = /^(\d{4})\s*[.\-/]\s*(\d{1,2})\s*[.\-/]\s*(\d{1,2})\s*\.?$/.exec(trimmed);

      if (!match) {
        return this.invalid();
      }

      const year = Number(match[1]);
      const month = Number(match[2]) - 1;
      const day = Number(match[3]);
      const date = new Date(year, month, day);

      // Rejects dates like 2026.02.31.
      return date.getFullYear() === year && date.getMonth() === month && date.getDate() === day
        ? date
        : this.invalid();
    }

    return super.parse(value, parseFormat);
  }

  override format(date: Date, displayFormat: object): string {
    // The input shows the date as 2026.12.31.; the calendar header keeps the localized format.
    if ('day' in displayFormat && 'month' in displayFormat && 'year' in displayFormat) {
      const month = String(date.getMonth() + 1).padStart(2, '0');
      const day = String(date.getDate()).padStart(2, '0');

      return `${date.getFullYear()}.${month}.${day}.`;
    }

    return super.format(date, displayFormat);
  }

  override getFirstDayOfWeek(): number {
    return 1;
  }
}
