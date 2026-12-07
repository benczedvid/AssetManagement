import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { PackageCreate } from './package-create';

describe('PackageCreate', () => {
  let component: PackageCreate;
  let fixture: ComponentFixture<PackageCreate>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [PackageCreate],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    })
    .compileComponents();

    fixture = TestBed.createComponent(PackageCreate);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
