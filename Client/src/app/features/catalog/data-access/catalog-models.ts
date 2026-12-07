import { AssetType } from '../../assets/models/asset-type';

/** A manufacturer of the asset catalog. */
export interface CatalogManufacturer {
  readonly id: string;
  readonly name: string;
  readonly isActive: boolean;
  /** Number of models, archived ones included. */
  readonly modelCount: number;
  /** Number of assets that use a model of the manufacturer. */
  readonly assetCount: number;
}

/** A model (type) of the asset catalog. */
export interface CatalogModel {
  readonly id: string;
  readonly manufacturerId: string;
  readonly manufacturerName: string;
  readonly manufacturerIsActive: boolean;
  readonly assetType: AssetType;
  readonly name: string;
  readonly isActive: boolean;
  /** Number of assets that use the model. */
  readonly assetCount: number;
}

export interface CreateCatalogModelRequest {
  readonly manufacturerId: string;
  readonly assetType: AssetType;
  readonly name: string;
}

export interface UpdateCatalogModelRequest {
  readonly assetType: AssetType;
  readonly name: string;
}
