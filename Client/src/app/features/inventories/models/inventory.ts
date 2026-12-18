import type { AssetStatus } from '../../assets/models/asset-status';
import type { AssetType } from '../../assets/models/asset-type';

export type InventoryType = 'It' | 'Store';

export type InventoryStatus = 'InProgress' | 'Submitted' | 'Approved' | 'Cancelled';

export type InventoryItemResult = 'Pending' | 'Found' | 'Missing' | 'Unexpected';

export type InventoryScanOutcome = 'Found' | 'AlreadyFound' | 'Unexpected' | 'AlreadyUnexpected';

export const INVENTORY_TYPE_LABELS: Readonly<Record<InventoryType, string>> = {
  It: 'IT leltár',
  Store: 'Áruházi leltár',
};

export const INVENTORY_STATUS_LABELS: Readonly<Record<InventoryStatus, string>> = {
  InProgress: 'Folyamatban',
  Submitted: 'Jóváhagyásra vár',
  Approved: 'Lezárva',
  Cancelled: 'Visszavonva',
};

export const INVENTORY_ITEM_RESULT_LABELS: Readonly<Record<InventoryItemResult, string>> = {
  Pending: 'Ellenőrizendő',
  Found: 'Megvan',
  Missing: 'Hiányzik',
  Unexpected: 'Ismeretlen eszköz',
};

export interface InventoryCounts {
  readonly expectedCount: number;
  readonly pendingCount: number;
  readonly foundCount: number;
  readonly missingCount: number;
  readonly unexpectedCount: number;
}

export interface InventoryListItem {
  readonly id: string;
  readonly code: string;
  readonly type: InventoryType;
  readonly status: InventoryStatus;
  readonly storeId: string;
  readonly storeNumber: string;
  readonly storeName: string;
  readonly assetTypes: readonly AssetType[];
  /** yyyy-MM-dd */
  readonly dueDate: string;
  readonly createdAtUtc: string;
  readonly createdByUserName: string;
  readonly submittedAtUtc: string | null;
  readonly closedAtUtc: string | null;
  readonly counts: InventoryCounts;
}

export interface GetInventoriesResponse {
  readonly items: readonly InventoryListItem[];
}

export interface InventoryItem {
  readonly id: string;
  readonly assetId: string;
  /** Only sent on IT inventories to central users (IT, headquarters); otherwise null. */
  readonly inventoryNumber: number | null;
  readonly assetName: string;
  readonly assetType: AssetType;
  readonly manufacturer: string;
  readonly model: string;
  readonly serialNumber: string;
  readonly rfidTagId: string | null;
  readonly assetStatusAtStart: AssetStatus;
  readonly isExpected: boolean;
  readonly result: InventoryItemResult;
  readonly missingBySubmission: boolean;
  readonly checkedByUserName: string | null;
  readonly checkedAtUtc: string | null;
  readonly note: string | null;
  readonly responsibleStoreNumber: string | null;
  readonly responsibleStoreName: string | null;
  readonly currentAssetStatus: AssetStatus | null;
  readonly currentStoreNumber: string | null;
  readonly currentStoreName: string | null;
  readonly changedSinceStart: boolean;
}

export interface InventoryDetails {
  readonly id: string;
  readonly code: string;
  readonly type: InventoryType;
  readonly status: InventoryStatus;
  readonly storeId: string;
  readonly storeNumber: string;
  readonly storeName: string;
  readonly assetTypes: readonly AssetType[];
  readonly dueDate: string;
  readonly note: string | null;
  readonly createdByUserName: string;
  readonly createdAtUtc: string;
  readonly submittedByUserName: string | null;
  readonly submittedAtUtc: string | null;
  readonly closedByUserName: string | null;
  readonly closedAtUtc: string | null;
  readonly counts: InventoryCounts;
  readonly items: readonly InventoryItem[];
  /** Assets of the store in service, on the way or at the headquarters; shown only, while the inventory is open. */
  readonly inactiveAssets: readonly InventoryInactiveAsset[];
  readonly canCount: boolean;
  readonly canManage: boolean;
}

export interface InventoryInactiveAsset {
  readonly assetId: string;
  /** Only sent on IT inventories to central users (IT, headquarters); otherwise null. */
  readonly inventoryNumber: number | null;
  readonly assetName: string;
  readonly assetType: AssetType;
  readonly manufacturer: string;
  readonly model: string;
  readonly serialNumber: string;
  readonly rfidTagId: string | null;
  readonly assetStatus: AssetStatus;
}

export interface ScanInventoryItemResponse {
  readonly outcome: InventoryScanOutcome;
  readonly item: InventoryItem;
  readonly counts: InventoryCounts;
}

export interface InventoryStoreOption {
  readonly id: string;
  readonly storeNumber: string;
  readonly name: string;
}

export interface InventoryPreviewRow {
  readonly assetType: AssetType;
  readonly expectedCount: number;
  readonly otherCount: number;
  readonly lastInventoryAtUtc: string | null;
  readonly lastInventoryType: InventoryType | null;
}

export interface InventoryPreview {
  readonly storeId: string;
  readonly storeNumber: string;
  readonly storeName: string;
  readonly rows: readonly InventoryPreviewRow[];
  readonly openInventory: InventoryListItem | null;
}

export interface CreateInventoryRequest {
  readonly storeId: string;
  readonly type: InventoryType;
  readonly assetTypes: readonly AssetType[] | null;
  /** yyyy-MM-dd */
  readonly dueDate: string;
  readonly note: string | null;
}

export interface MarkInventoryItemRequest {
  readonly result: Exclude<InventoryItemResult, 'Unexpected'>;
  readonly note: string | null;
}

/** The UTC times of the API come without a zone designator. */
export function toUtcDate(value: string | null | undefined): Date | null {
  if (!value) {
    return null;
  }

  return new Date(/[zZ]|[+-]\d\d:\d\d$/.test(value) ? value : `${value}Z`);
}

/** Reads the message of a ProblemDetails error response. */
export function getProblemMessage(error: unknown, fallback: string): string {
  const body = (error as { error?: unknown } | null)?.error;

  if (body && typeof body === 'object') {
    const detail = (body as { detail?: unknown }).detail;
    if (typeof detail === 'string' && detail.trim()) {
      return detail.trim();
    }

    const title = (body as { title?: unknown }).title;
    if (typeof title === 'string' && title.trim()) {
      return title.trim();
    }
  }

  return fallback;
}
