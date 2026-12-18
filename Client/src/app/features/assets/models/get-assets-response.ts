import { AssetStatus } from "./asset-status";
import { AssetType } from "./asset-type";

export interface GetAssetsResponse {
  readonly assetId: string;
  /** Automatically assigned, sequential inventory number (starts at 1); only sent to central users, otherwise null. */
  readonly inventoryNumber: number | null;
  readonly assetName: string;
  readonly assetType: AssetType;
  readonly assetStatus: AssetStatus;
  readonly manufacturer: string;
  readonly model: string;
  readonly serialNumber: string;
  readonly createdAtUtc: string;
  readonly macAddress: string | null;
  readonly wifiMacAddress: string | null;
  readonly imei: string | null;
  readonly operatingSystem: string | null;
  readonly operatingSystemVersion: string | null;
  readonly assignedStoreId: string;
  readonly assignedStoreNumber: string;
  readonly assignedUserId: string | null;
  /** Display name of the assigned application user; only sent to central users, otherwise null. */
  readonly assignedUserDisplayName: string | null;
  readonly assignedEmployeeName: string | null;
  readonly assignedVendorId: string | null;
  readonly assignedVendorName: string | null;
  readonly rfidTagId: string | null;
  readonly warrantyEndDate: string | null;
  /** When the device last checked in with Intune (UTC, filled by the MDM synchronization). */
  readonly lastCheckInTime: string | null;
}
