import { HttpClient, HttpErrorResponse, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { AssetType } from '../../assets/models/asset-type';
import {
  CatalogManufacturer,
  CatalogModel,
  CreateCatalogModelRequest,
  UpdateCatalogModelRequest,
} from './catalog-models';

/**
 * The asset catalog: manufacturers and their models by asset category.
 * Without includeArchived the lists hold only what can be picked for an asset.
 */
@Injectable({
  providedIn: 'root',
})
export class CatalogApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.api.baseUrl}/catalog`;

  getManufacturers(options: { assetType?: AssetType | null; includeArchived?: boolean } = {}): Observable<CatalogManufacturer[]> {
    let params = new HttpParams();

    if (options.assetType) {
      params = params.set('assetType', options.assetType);
    }

    if (options.includeArchived) {
      params = params.set('includeArchived', true);
    }

    return this.http.get<CatalogManufacturer[]>(`${this.baseUrl}/manufacturers`, { params });
  }

  getModels(options: {
    assetType?: AssetType | null;
    manufacturerId?: string | null;
    includeArchived?: boolean;
  } = {}): Observable<CatalogModel[]> {
    let params = new HttpParams();

    if (options.assetType) {
      params = params.set('assetType', options.assetType);
    }

    if (options.manufacturerId) {
      params = params.set('manufacturerId', options.manufacturerId);
    }

    if (options.includeArchived) {
      params = params.set('includeArchived', true);
    }

    return this.http.get<CatalogModel[]>(`${this.baseUrl}/models`, { params });
  }

  createManufacturer(name: string): Observable<CatalogManufacturer> {
    return this.http.post<CatalogManufacturer>(`${this.baseUrl}/manufacturers`, { name });
  }

  renameManufacturer(id: string, name: string): Observable<CatalogManufacturer> {
    return this.http.put<CatalogManufacturer>(`${this.baseUrl}/manufacturers/${id}`, { name });
  }

  setManufacturerActive(id: string, isActive: boolean): Observable<CatalogManufacturer> {
    return this.http.post<CatalogManufacturer>(
      `${this.baseUrl}/manufacturers/${id}/${isActive ? 'restore' : 'archive'}`,
      null);
  }

  createModel(request: CreateCatalogModelRequest): Observable<CatalogModel> {
    return this.http.post<CatalogModel>(`${this.baseUrl}/models`, request);
  }

  updateModel(id: string, request: UpdateCatalogModelRequest): Observable<CatalogModel> {
    return this.http.put<CatalogModel>(`${this.baseUrl}/models/${id}`, request);
  }

  setModelActive(id: string, isActive: boolean): Observable<CatalogModel> {
    return this.http.post<CatalogModel>(
      `${this.baseUrl}/models/${id}/${isActive ? 'restore' : 'archive'}`,
      null);
  }
}

/**
 * The message to show for a failed catalog call: the server's own explanation
 * for a conflict (for example a duplicate name), otherwise the given fallback.
 */
export function catalogErrorMessage(error: unknown, fallback: string): string {
  if (error instanceof HttpErrorResponse &&
      (error.status === 409 || error.status === 400) &&
      typeof error.error?.detail === 'string' &&
      error.error.detail.length > 0 &&
      !error.error.detail.startsWith('One or more')) {
    return error.error.detail;
  }

  return fallback;
}

/** Sorts by name the way Hungarian users expect. */
export function byName<T extends { readonly name: string }>(first: T, second: T): number {
  return first.name.localeCompare(second.name, 'hu-HU', { numeric: true, sensitivity: 'base' });
}
