import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../../environments/environment';
import type {
  CreateInventoryRequest,
  GetInventoriesResponse,
  InventoryDetails,
  InventoryItem,
  InventoryPreview,
  InventoryStatus,
  InventoryStoreOption,
  InventoryType,
  MarkInventoryItemRequest,
  ScanInventoryItemResponse,
} from '../models/inventory';

export interface InventoryListQuery {
  readonly storeId?: string | null;
  readonly status?: InventoryStatus | null;
  readonly type?: InventoryType | null;
}

@Injectable({
  providedIn: 'root',
})
export class InventoriesApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.api.baseUrl}/inventories`;

  getStores(): Observable<readonly InventoryStoreOption[]> {
    return this.http.get<readonly InventoryStoreOption[]>(`${this.baseUrl}/stores`);
  }

  getPreview(storeId: string): Observable<InventoryPreview> {
    const params = new HttpParams().set('storeId', storeId);
    return this.http.get<InventoryPreview>(`${this.baseUrl}/preview`, { params });
  }

  start(request: CreateInventoryRequest): Observable<InventoryDetails> {
    return this.http.post<InventoryDetails>(this.baseUrl, request);
  }

  getList(query: InventoryListQuery = {}): Observable<GetInventoriesResponse> {
    let params = new HttpParams();

    if (query.storeId) {
      params = params.set('storeId', query.storeId);
    }
    if (query.status) {
      params = params.set('status', query.status);
    }
    if (query.type) {
      params = params.set('type', query.type);
    }

    return this.http.get<GetInventoriesResponse>(this.baseUrl, { params });
  }

  getById(id: string): Observable<InventoryDetails> {
    return this.http.get<InventoryDetails>(`${this.baseUrl}/${encodeURIComponent(id)}`);
  }

  markItem(id: string, itemId: string, request: MarkInventoryItemRequest): Observable<InventoryItem> {
    return this.http.put<InventoryItem>(
      `${this.baseUrl}/${encodeURIComponent(id)}/items/${encodeURIComponent(itemId)}`,
      request);
  }

  scan(id: string, code: string): Observable<ScanInventoryItemResponse> {
    return this.http.post<ScanInventoryItemResponse>(`${this.baseUrl}/${encodeURIComponent(id)}/scan`, { code });
  }

  removeUnexpectedItem(id: string, itemId: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${encodeURIComponent(id)}/items/${encodeURIComponent(itemId)}`);
  }

  submit(id: string): Observable<InventoryDetails> {
    return this.http.post<InventoryDetails>(`${this.baseUrl}/${encodeURIComponent(id)}/submit`, null);
  }

  approve(id: string): Observable<InventoryDetails> {
    return this.http.post<InventoryDetails>(`${this.baseUrl}/${encodeURIComponent(id)}/approve`, null);
  }

  reopen(id: string): Observable<InventoryDetails> {
    return this.http.post<InventoryDetails>(`${this.baseUrl}/${encodeURIComponent(id)}/reopen`, null);
  }

  cancel(id: string): Observable<InventoryDetails> {
    return this.http.post<InventoryDetails>(`${this.baseUrl}/${encodeURIComponent(id)}/cancel`, null);
  }
}
