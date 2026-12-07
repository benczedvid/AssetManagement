import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { PackageReceive } from './package-receive';
import { createPackageDetails } from '../testing/package-details.fixture';

describe('PackageReceive', () => {
  let component: PackageReceive;
  let fixture: ComponentFixture<PackageReceive>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [PackageReceive],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    })
    .compileComponents();

    fixture = TestBed.createComponent(PackageReceive);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('packageDetails', createPackageDetails());
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
