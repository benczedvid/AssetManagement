import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';

import { StoreCreate } from './store-create';

describe('StoreCreate', () => {
  let component: StoreCreate;
  let fixture: ComponentFixture<StoreCreate>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [StoreCreate],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])]
    })
    .compileComponents();

    fixture = TestBed.createComponent(StoreCreate);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
