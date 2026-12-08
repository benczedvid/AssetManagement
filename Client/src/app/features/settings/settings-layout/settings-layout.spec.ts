import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { provideRouter, Router } from '@angular/router';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { SettingsLayout } from './settings-layout';
import { CurrentUserApi } from '../../auth/current-user-api';
import { APPLICATION_PERMISSIONS, ApplicationPermission } from '../../auth/authorization/application-permission';

@Component({ template: '' })
class EmptyPage {}

describe('SettingsLayout', () => {
  let fixture: ComponentFixture<SettingsLayout>;
  let permissions: ApplicationPermission[];

  const links = () => Array.from(fixture.nativeElement.querySelectorAll('nav a') as NodeListOf<HTMLAnchorElement>);
  const linkTexts = () => links().map(link => link.querySelector('span:last-child')!.textContent!.trim());
  const toggle = () => fixture.nativeElement.querySelector('.external-apps-toggle') as HTMLButtonElement | null;

  async function create(granted: ApplicationPermission[], url = '/settings'): Promise<void> {
    permissions = granted;

    await TestBed.configureTestingModule({
      imports: [SettingsLayout],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([{ path: '**', component: EmptyPage }]),
        {
          provide: CurrentUserApi,
          useValue: {
            currentUser: () => ({ isActive: true }),
            hasPermission: (permission: ApplicationPermission) => permissions.includes(permission),
          },
        },
      ],
    }).compileComponents();

    await TestBed.inject(Router).navigateByUrl(url);
    fixture = TestBed.createComponent(SettingsLayout);
    fixture.detectChanges();
  }

  it('replaces ServiceDesk and user sync with a collapsible "Külső alkalmazások" item', async () => {
    await create([APPLICATION_PERMISSIONS.settingsRead, APPLICATION_PERMISSIONS.serviceCasesManageAll]);

    expect(linkTexts()).toContain('Külső alkalmazások');
    expect(linkTexts()).not.toContain('ServiceDesk Plus');
    expect(linkTexts()).not.toContain('Felhasználó-szinkron');
    expect(toggle()!.getAttribute('aria-expanded')).toBe('false');

    toggle()!.click();
    fixture.detectChanges();

    expect(toggle()!.getAttribute('aria-expanded')).toBe('true');
    expect(linkTexts()).toEqual(jasmine.arrayContaining(['ServiceDesk Plus', 'Felhasználó-szinkron', 'Microsoft Intune']));

    const externalAppsLink = links()[linkTexts().indexOf('Külső alkalmazások')];
    expect(externalAppsLink.getAttribute('href')).toBe('/settings/external-apps');
  });

  it('is open on an external application page', async () => {
    await create([APPLICATION_PERMISSIONS.settingsRead], '/settings/external-apps/intune');

    expect(toggle()!.getAttribute('aria-expanded')).toBe('true');
    expect(linkTexts()).toContain('Microsoft Intune');
  });

  it('shows only the external applications the user can open', async () => {
    await create([APPLICATION_PERMISSIONS.serviceCasesManageAll], '/settings/external-apps');

    expect(linkTexts()).toContain('ServiceDesk Plus');
    expect(linkTexts()).not.toContain('Microsoft Intune');
    expect(linkTexts()).not.toContain('Felhasználó-szinkron');
    expect(linkTexts()).not.toContain('Ütemezett e-mailek');
  });

  it('hides the group when the user can open no external application', async () => {
    await create([]);

    expect(linkTexts()).not.toContain('Külső alkalmazások');
    expect(toggle()).toBeNull();
  });
});
