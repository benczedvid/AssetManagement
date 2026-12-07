import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { PackageAssetsEditor } from './package-assets-editor';
import { createPackageDetails } from '../testing/package-details.fixture';

describe('PackageAssetsEditor', () => {
  let component: PackageAssetsEditor;
  let fixture: ComponentFixture<PackageAssetsEditor>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [PackageAssetsEditor],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    })
    .compileComponents();

    fixture = TestBed.createComponent(PackageAssetsEditor);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('packageDetails', createPackageDetails());
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
