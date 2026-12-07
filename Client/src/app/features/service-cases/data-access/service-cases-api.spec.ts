import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { TestBed } from '@angular/core/testing';

import { ServiceCasesApi } from './service-cases-api';

describe('ServiceCasesApi', () => {
  let service: ServiceCasesApi;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    service = TestBed.inject(ServiceCasesApi);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });
});
