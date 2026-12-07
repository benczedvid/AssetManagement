import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { TestBed } from '@angular/core/testing';

import { PackagesApi } from './packages-api';

describe('PackagesApi', () => {
  let service: PackagesApi;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    service = TestBed.inject(PackagesApi);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });
});
