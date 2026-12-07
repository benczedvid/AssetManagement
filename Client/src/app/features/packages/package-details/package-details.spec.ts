import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { PackageDetails } from './package-details';
import { createPackageDetails } from '../testing/package-details.fixture';

describe('PackageDetails', () => {
  let component: PackageDetails;
  let fixture: ComponentFixture<PackageDetails>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [PackageDetails],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    })
    .compileComponents();

    fixture = TestBed.createComponent(PackageDetails);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('packageDetails', createPackageDetails());
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
