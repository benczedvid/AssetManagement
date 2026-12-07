import { AssetStatus } from "./asset-status";
import { AssetType } from "./asset-type";

export interface UpdateAssetRequest {
  readonly assetName: string | null;
  readonly assetStatus: AssetStatus;
  readonly assetType: AssetType;
  /** The catalog model; the server takes the manufacturer and model names from it. */
  readonly assetModelId: string;
  readonly serialNumber: string;
  readonly macAddress: string | null;
  readonly wifiMacAddress: string | null;
  readonly imei: string | null;
  readonly assignedStoreId: string | null;
  /** Sent back unchanged so that saving the form keeps the user assignment. */
  readonly assignedUserId: string | null;
  readonly operatingSystem: string | null;
  readonly operatingSystemVersion: string | null;
  readonly assignedVendorId: string | null;
  readonly rfidTagId: string | null;
  readonly warrantyEndDate: string | null;
}
