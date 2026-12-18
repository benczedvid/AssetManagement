import { ComponentFixture, TestBed } from '@angular/core/testing';

import { MsalService } from '@azure/msal-angular';
import { of } from 'rxjs';

import { Login } from './login';

describe('Login', () => {
  let component: Login;
  let fixture: ComponentFixture<Login>;
  let loginRedirect: jasmine.Spy;

  beforeEach(async () => {
    loginRedirect = jasmine.createSpy('loginRedirect').and.returnValue(of(undefined));

    await TestBed.configureTestingModule({
      imports: [Login],
      providers: [{ provide: MsalService, useValue: { loginRedirect } }],
    })
    .compileComponents();

    fixture = TestBed.createComponent(Login);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('returns to the dashboard after the login redirect', () => {
    component.login();

    expect(loginRedirect).toHaveBeenCalledWith(jasmine.objectContaining({
      redirectStartPage: `${window.location.origin}/dashboard`,
    }));
  });
});
