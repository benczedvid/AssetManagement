import { Injectable } from '@angular/core';
import { Params } from '@angular/router';

/** The query parameters that hold the asset list's filters. */
export const ASSET_LIST_FILTER_PARAMS = ['q', 'types', 'statuses', 'stores'] as const;

export interface AssetListSortState {
  readonly active: string;
  readonly direction: 'asc' | 'desc';
}

export interface AssetListViewState {
  /** The filter query parameters as they were last in the URL. */
  readonly filters: Params;
  readonly sort: AssetListSortState | null;
  readonly pageSize: number | null;
  /** The page (0-based) the user was on, so that coming back opens the same page. */
  readonly pageIndex: number | null;
}

const ASSET_LIST_VIEW_STATE_STORAGE_KEY = 'asset-management.asset-list.view-state';

const EMPTY_STATE: AssetListViewState = { filters: {}, sort: null, pageSize: null, pageIndex: null };

/**
 * Remembers the asset list's filters, sort, page size and current page for the browser tab, so that the
 * list shows the same view when the user navigates away and comes back (from the menu, a
 * detail page or after saving an asset), not the default PDT filter.
 */
@Injectable({ providedIn: 'root' })
export class AssetListState {
  load(): AssetListViewState {
    const storedValue = this.storage()?.getItem(ASSET_LIST_VIEW_STATE_STORAGE_KEY);

    if (!storedValue) {
      return EMPTY_STATE;
    }

    try {
      const parsed: unknown = JSON.parse(storedValue);

      if (!parsed || typeof parsed !== 'object') {
        return EMPTY_STATE;
      }

      const value = parsed as Partial<AssetListViewState>;

      return {
        filters: this.sanitizeFilters(value.filters),
        sort: this.sanitizeSort(value.sort),
        pageSize: typeof value.pageSize === 'number' && value.pageSize > 0 ? value.pageSize : null,
        pageIndex:
          typeof value.pageIndex === 'number' && Number.isInteger(value.pageIndex) && value.pageIndex >= 0
            ? value.pageIndex
            : null,
      };
    } catch {
      this.storage()?.removeItem(ASSET_LIST_VIEW_STATE_STORAGE_KEY);
      return EMPTY_STATE;
    }
  }

  saveFilters(filters: Params): void {
    this.save({ ...this.load(), filters: this.sanitizeFilters(filters) });
  }

  saveSort(sort: AssetListSortState): void {
    this.save({ ...this.load(), sort: this.sanitizeSort(sort) });
  }

  savePageSize(pageSize: number): void {
    this.save({ ...this.load(), pageSize });
  }

  savePageIndex(pageIndex: number): void {
    this.save({ ...this.load(), pageIndex });
  }

  private save(state: AssetListViewState): void {
    this.storage()?.setItem(ASSET_LIST_VIEW_STATE_STORAGE_KEY, JSON.stringify(state));
  }

  private sanitizeFilters(filters: unknown): Params {
    if (!filters || typeof filters !== 'object') {
      return {};
    }

    const source = filters as Record<string, unknown>;
    const result: Params = {};

    for (const key of ASSET_LIST_FILTER_PARAMS) {
      const value = source[key];

      if (typeof value === 'string' && value.length > 0) {
        result[key] = value;
      } else if (Array.isArray(value)) {
        const values = value.filter((item): item is string => typeof item === 'string');
        if (values.length > 0) {
          result[key] = values;
        }
      }
    }

    return result;
  }

  private sanitizeSort(sort: unknown): AssetListSortState | null {
    if (!sort || typeof sort !== 'object') {
      return null;
    }

    const { active, direction } = sort as Partial<AssetListSortState>;

    if (typeof active !== 'string' || active.length === 0 || (direction !== 'asc' && direction !== 'desc')) {
      return null;
    }

    return { active, direction };
  }

  private storage(): Storage | null {
    return typeof sessionStorage === 'undefined' ? null : sessionStorage;
  }
}
