import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { environment } from '../../../../environments/environment';
import { StoreApiService } from './store-api';

describe('StoreApiService', () => {
  let service: StoreApiService;
  let httpTesting: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(StoreApiService);
    httpTesting = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpTesting.verify();
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('should load all stores', () => {
    service.getAll().subscribe();

    const call = httpTesting.expectOne(`${environment.api.baseUrl}/stores`);
    expect(call.request.method).toBe('GET');
    call.flush([]);
  });

  it('should encode the store id in the URL', () => {
    service.getById('a/b').subscribe();

    const call = httpTesting.expectOne(`${environment.api.baseUrl}/stores/a%2Fb`);
    expect(call.request.method).toBe('GET');
    call.flush({});
  });
});
