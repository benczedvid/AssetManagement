import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { TestBed } from '@angular/core/testing';

import { environment } from '../../../../environments/environment';
import { AssetApi } from './asset-api';

describe('AssetApi', () => {
  let service: AssetApi;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    service = TestBed.inject(AssetApi);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('ringDevice should post to the MDM ring endpoint of the asset', () => {
    const httpTesting = TestBed.inject(HttpTestingController);
    let outcome: string | undefined;

    service.ringDevice('asset-1').subscribe(response => (outcome = response.outcome));

    const request = httpTesting.expectOne(`${environment.api.baseUrl}/assets/asset-1/mdm/ring`);
    expect(request.request.method).toBe('POST');
    request.flush({
      assetId: 'asset-1',
      provider: 'Intune',
      outcome: 'Sent',
      message: 'A csöngetés elküldve.',
      deviceName: 'PDT-01',
      operatingSystem: 'Android',
      requestedAtUtc: '2026-12-08T08:00:00Z',
    });

    expect(outcome).toBe('Sent');
    httpTesting.verify();
  });
});
