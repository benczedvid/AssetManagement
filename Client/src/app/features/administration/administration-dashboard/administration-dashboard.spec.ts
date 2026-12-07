import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { AdministrationDashboard } from './administration-dashboard';

describe('AdministrationDashboard', () => {
  let component: AdministrationDashboard;
  let fixture: ComponentFixture<AdministrationDashboard>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AdministrationDashboard],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    })
    .compileComponents();

    fixture = TestBed.createComponent(AdministrationDashboard);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
