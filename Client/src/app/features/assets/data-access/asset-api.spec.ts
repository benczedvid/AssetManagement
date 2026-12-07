import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { TestBed } from '@angular/core/testing';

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
});
