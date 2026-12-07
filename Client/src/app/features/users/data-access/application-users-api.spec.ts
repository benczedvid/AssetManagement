import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { TestBed } from '@angular/core/testing';

import { ApplicationUsersApi } from './application-users-api';

describe('ApplicationUsersApi', () => {
  let service: ApplicationUsersApi;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    service = TestBed.inject(ApplicationUsersApi);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });
});
