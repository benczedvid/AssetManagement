import { TestBed } from '@angular/core/testing';
import { MAT_DATE_LOCALE } from '@angular/material/core';

import { HungarianDateAdapter } from './hungarian-date-adapter';

describe('HungarianDateAdapter', () => {
  let adapter: HungarianDateAdapter;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [HungarianDateAdapter, { provide: MAT_DATE_LOCALE, useValue: 'hu-HU' }],
    });

    adapter = TestBed.inject(HungarianDateAdapter);
  });

  it('reads typed Hungarian and ISO dates', () => {
    for (const text of ['2026.12.31.', '2026.12.31', '2026. 12. 31.', '2026-12-31']) {
      const date = adapter.parse(text, null);
      expect(adapter.isValid(date!)).withContext(text).toBeTrue();
      expect([date!.getFullYear(), date!.getMonth(), date!.getDate()]).withContext(text).toEqual([2026, 11, 31]);
    }
  });

  it('rejects text that is not a real date', () => {
    expect(adapter.isValid(adapter.parse('2026.02.31.', null)!)).toBeFalse();
    expect(adapter.isValid(adapter.parse('holnap', null)!)).toBeFalse();
    expect(adapter.parse('  ', null)).toBeNull();
  });

  it('shows the date as yyyy.MM.dd.', () => {
    expect(adapter.format(new Date(2026, 0, 5), { year: 'numeric', month: 'numeric', day: 'numeric' })).toBe('2026.01.05.');
  });

  it('starts the week on Monday', () => {
    expect(adapter.getFirstDayOfWeek()).toBe(1);
  });
});
