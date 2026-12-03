import { ApplicationRole } from '../../auth/data-access/models/application-role';
import { AssetStatus } from '../../assets/models/asset-status';
import { AssetType } from '../../assets/models/asset-type';

export interface ApplicationUserAsset {
  readonly assetId: string;
  readonly inventoryNumber: number;
  readonly assetName: string;
  readonly assetType: AssetType;
  readonly assetStatus: AssetStatus;
  readonly manufacturer: string;
  readonly model: string;
  readonly serialNumber: string;
  readonly storeNumber: string | null;
  readonly storeName: string | null;
  readonly macAddress: string | null;
  readonly wiFiMacAddress: string | null;
}

export interface ApplicationUserDetails {
  readonly id: string;
  readonly displayName: string;
  readonly firstName: string | null;
  readonly lastName: string | null;
  readonly mail: string | null;
  readonly role: ApplicationRole;
  readonly storeNumber: string | null;
  readonly storeName: string | null;
  readonly department: string | null;
  readonly jobTitle: string | null;
  readonly mobilePhone: string | null;
  readonly isActive: boolean;
  readonly lastLoginAtUtc: string | null;
  readonly assets: readonly ApplicationUserAsset[];
}
