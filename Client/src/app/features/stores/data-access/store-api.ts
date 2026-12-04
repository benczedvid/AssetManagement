import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from '../../../../environments/environment';
import { Observable } from 'rxjs';
import { GetStoresResponse } from './models/get-stores-response';
import { CreateStoreRequest } from './models/create-store-request';
import { GetStoreByIdResponse } from './models/get-store-by-id-response';
import { UpdateStoreRequest } from './models/update-store-request';
import { SetStoreAssetTargetsRequest, StoreAssetSummaryResponse } from './models/store-asset-summary';

@Injectable({
  providedIn: 'root',
})
export class StoreApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.api.baseUrl}/stores`;

  getAll(): Observable<readonly GetStoresResponse[]> {
    return this.http.get<readonly GetStoresResponse[]>(`${this.baseUrl}`);
  }

  getById(id: string): Observable<GetStoreByIdResponse> {
    return this.http.get<GetStoreByIdResponse>(`${this.baseUrl}/${encodeURIComponent(id)}`);
  }

  create(request: CreateStoreRequest): Observable<unknown> {
    return this.http.post<unknown>(`${this.baseUrl}`, request);
  }

  update(id: string, request: UpdateStoreRequest): Observable<GetStoreByIdResponse> {
    return this.http.put<GetStoreByIdResponse>(`${this.baseUrl}/${encodeURIComponent(id)}`, request);
  }

  getAssetSummary(id: string): Observable<StoreAssetSummaryResponse> {
    return this.http.get<StoreAssetSummaryResponse>(`${this.baseUrl}/${encodeURIComponent(id)}/asset-summary`);
  }

  setAssetTargets(id: string, request: SetStoreAssetTargetsRequest): Observable<StoreAssetSummaryResponse> {
    return this.http.put<StoreAssetSummaryResponse>(`${this.baseUrl}/${encodeURIComponent(id)}/asset-targets`, request);
  }
}
