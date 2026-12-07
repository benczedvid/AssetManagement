import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { PackageDispatch } from './package-dispatch';
import { createPackageDetails } from '../testing/package-details.fixture';

describe('PackageDispatch', () => {
  let component: PackageDispatch;
  let fixture: ComponentFixture<PackageDispatch>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [PackageDispatch],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    })
    .compileComponents();

    fixture = TestBed.createComponent(PackageDispatch);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('packageDetails', createPackageDetails());
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
