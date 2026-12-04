import { AssetType } from "../../../assets/models/asset-type";

/** One asset type of a store, compared with its target count. */
export interface StoreAssetSummaryRow {
  readonly assetType: AssetType;
  /** Assets in the In_Store or Used_In_Store status. */
  readonly activeCount: number;
  /** Assets in any other status, except Disposed. */
  readonly inactiveCount: number;
  readonly totalCount: number;
  /** Null when no target is set. */
  readonly targetCount: number | null;
  /** totalCount - targetCount (negative: assets are missing), null when no target is set. */
  readonly discrepancy: number | null;
}

export interface StoreAssetSummaryResponse {
  readonly storeId: string;
  readonly rows: readonly StoreAssetSummaryRow[];
}

export interface StoreAssetTargetItem {
  readonly assetType: AssetType;
  /** Null removes the target. */
  readonly targetCount: number | null;
}

export interface SetStoreAssetTargetsRequest {
  readonly targets: readonly StoreAssetTargetItem[];
}
