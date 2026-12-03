import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { provideRouter, Router } from '@angular/router';

import { ApplicationUserList } from './application-user-list';
import { ApplicationUsersApi } from '../data-access/application-users-api';
import { ApplicationUserListItem } from '../models/application-user-list-item';

function user(overrides: Partial<ApplicationUserListItem>): ApplicationUserListItem {
  return {
    id: crypto.randomUUID(),
    displayName: 'Teszt Elek',
    mail: null,
    role: 'CentralUser',
    storeNumber: null,
    department: null,
    jobTitle: null,
    mobilePhone: null,
    isActive: true,
    lastLoginAtUtc: null,
    ...overrides,
  };
}

describe('ApplicationUserList', () => {
  let component: ApplicationUserList;
  let fixture: ComponentFixture<ApplicationUserList>;

  const users: ApplicationUserListItem[] = [
    user({ displayName: 'Admin Anna', role: 'ApplicationAdministrator', mail: 'anna@example.com' }),
    user({ displayName: 'Bolt Béla', role: 'StoreAdministrator', storeNumber: '05', department: 'Áruház 05' }),
    user({ displayName: 'Hotline Hanna', role: 'HotlineAgent', lastLoginAtUtc: '2026-12-01T08:30:00' }),
    user({ displayName: 'Szerep Nélküli', role: 'Unknown', isActive: false }),
  ];

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ApplicationUserList],
      providers: [
        provideRouter([]),
        { provide: ApplicationUsersApi, useValue: { getAllIncludingInactive: () => of(users) } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(ApplicationUserList);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  function renderedRows(): number {
    fixture.detectChanges();
    return fixture.nativeElement.querySelectorAll('tr.mat-mdc-row').length;
  }

  it('opens the details page when a row is clicked', () => {
    const router = TestBed.inject(Router);
    spyOn(router, 'navigate').and.resolveTo(true);
    fixture.detectChanges();

    (fixture.nativeElement.querySelector('tr.mat-mdc-row') as HTMLElement).click();

    expect(router.navigate).toHaveBeenCalledWith(['/users/application-users', jasmine.any(String)]);
  });

  it('lists every user, inactive ones too, with the Hungarian role label', () => {
    expect(renderedRows()).toBe(4);
    expect(component.activeCount()).toBe(3);
    expect(fixture.nativeElement.textContent).toContain('Nincs szerepkör');
    expect(fixture.nativeElement.textContent).toContain('Alkalmazásadminisztrátor');
  });

  it('searches by name, e-mail, department and role label', () => {
    component.updateSearchTerm('anna@');
    expect(renderedRows()).toBe(1);

    component.updateSearchTerm('áruház 05');
    expect(renderedRows()).toBe(1);

    component.updateSearchTerm('hotline munkatárs');
    expect(renderedRows()).toBe(1);
  });

  it('filters by role and store', () => {
    component.updateRole('StoreAdministrator');
    expect(component.filteredCount()).toBe(1);

    component.updateRole(null);
    component.updateStore('05');
    expect(component.filteredCount()).toBe(1);

    component.updateStore(null);
    component.updateState('inactive');
    expect(component.filteredCount()).toBe(1);

    component.clearFilters();
    expect(component.filteredCount()).toBe(4);
  });
});
