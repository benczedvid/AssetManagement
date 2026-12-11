import { AssetType } from './asset-type';
import { AssetStatus } from './asset-status';
import { AssetMovementItem } from './asset-movement-item';

export interface AssetDetailsModel {
  readonly assetId: string;
  /** Automatically assigned, sequential inventory number (starts at 1). */
  readonly inventoryNumber: number;
  readonly assetName: string;
  readonly assetType: AssetType;
  readonly assetStatus: AssetStatus;
  readonly manufacturer: string;
  readonly model: string;
  /** The catalog model; null for an old asset that could not be matched to the catalog. */
  readonly assetModelId?: string | null;
  /** The catalog manufacturer; null for an old asset that could not be matched to the catalog. */
  readonly manufacturerId?: string | null;
  readonly serialNumber: string;
  readonly macAddress: string | null;
  readonly wifiMacAddress: string | null;
  readonly imei: string | null;
  readonly operatingSystem: string | null;
  readonly operatingSystemVersion: string | null;
  readonly assignedStoreId: string;
  readonly assignedStoreName: string;
  readonly assignedEmployeeNumber: string | null;
  readonly assignedEmployeeName: string | null;
  readonly history: readonly AssetMovementItem[];
  readonly createdAtUtc: string;
  readonly assignedVendorId: string | null;
  readonly assignedVendorName: string | null;
  readonly rfidTagId: string | null;
  readonly warrantyEndDate: string | null;
  /** The application user the asset is assigned to (independent of the employee checkout). */
  readonly assignedUserId: string | null;
  readonly assignedUserName: string | null;
  /** When the device last checked in with Intune (UTC, filled by the MDM synchronization). */
  readonly lastCheckInTime?: string | null;
}