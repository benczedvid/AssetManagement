import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { ServiceCasesList } from './service-cases-list';

describe('ServiceCasesList', () => {
  let component: ServiceCasesList;
  let fixture: ComponentFixture<ServiceCasesList>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ServiceCasesList],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    })
    .compileComponents();

    fixture = TestBed.createComponent(ServiceCasesList);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
