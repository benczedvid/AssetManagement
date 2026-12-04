import { getProblemMessage, toUtcDate } from './inventory';
import { countInventoryItems } from '../inventory-details/inventory-details';
import { toIsoDate } from '../inventory-start/inventory-start';
import type { InventoryItem } from './inventory';

function item(isExpected: boolean, result: InventoryItem['result']): InventoryItem {
  return { isExpected, result } as InventoryItem;
}

describe('inventory helpers', () => {
  it('treats API times without a zone as UTC', () => {
    expect(toUtcDate('2026-12-04T10:00:00')?.toISOString()).toBe('2026-12-04T10:00:00.000Z');
    expect(toUtcDate('2026-12-04T10:00:00Z')?.toISOString()).toBe('2026-12-04T10:00:00.000Z');
    expect(toUtcDate(null)).toBeNull();
  });

  it('formats a local date as yyyy-MM-dd', () => {
    expect(toIsoDate(new Date(2026, 0, 5))).toBe('2026-01-05');
  });

  it('counts items like the API', () => {
    const counts = countInventoryItems([
      item(true, 'Pending'),
      item(true, 'Found'),
      item(true, 'Found'),
      item(true, 'Missing'),
      item(false, 'Unexpected'),
    ]);

    expect(counts).toEqual({ expectedCount: 4, pendingCount: 1, foundCount: 2, missingCount: 1, unexpectedCount: 1 });
  });

  it('reads the detail of a problem response', () => {
    expect(getProblemMessage({ error: { title: 'Conflict', detail: 'Már van nyitott leltár.' } }, 'x')).toBe('Már van nyitott leltár.');
    expect(getProblemMessage({ error: 'text' }, 'fallback')).toBe('fallback');
  });
});
