import { AssetStatus } from "./asset-status";
import { AssetType } from "./asset-type";

export interface CreateAssetRequest {
  readonly assetName: string;
  readonly assetType: AssetType;
  readonly assetStatus: AssetStatus;
  /** The catalog model; the server takes the manufacturer and model names from it. */
  readonly assetModelId: string;
  readonly serialNumber: string;
  readonly macAddress: string | null;
  readonly wifiMacAddress: string | null;
  readonly imei: string | null;
  readonly operatingSystem: string | null;
  readonly operatingSystemVersion: string | null;
  readonly assignedStoreId: string;
  readonly assignedUserId: string | null;
  readonly assignedVendorId: string | null;
  readonly rfidTagId: string | null;
  readonly warrantyEndDate: string | null;
}
