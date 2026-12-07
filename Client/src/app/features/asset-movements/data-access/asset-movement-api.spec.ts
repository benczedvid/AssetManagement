import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { environment } from '../../../../environments/environment';
import { CreateAssetMovementRequest } from '../models/create-asset-movement-request';
import { AssetMovementApiService } from './asset-movement-api';

describe('AssetMovementApiService', () => {
  let service: AssetMovementApiService;
  let httpTesting: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(AssetMovementApiService);
    httpTesting = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpTesting.verify();
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('should post the movement to the asset movement endpoint', () => {
    const request = {} as CreateAssetMovementRequest;

    service.create(request).subscribe();

    const call = httpTesting.expectOne(`${environment.api.baseUrl}/asset-movement`);
    expect(call.request.method).toBe('POST');
    expect(call.request.body).toBe(request);
    call.flush({});
  });
});
