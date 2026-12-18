import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { MatAutocompleteSelectedEvent } from '@angular/material/autocomplete';
import { of, throwError } from 'rxjs';
import { HttpErrorResponse } from '@angular/common/http';

import { ApplicationUsersApi } from '../../users/data-access/application-users-api';
import { ApplicationUserListItem } from '../../users/models/application-user-list-item';
import { AssetApi } from '../data-access/asset-api';
import { AssetUserAssignment } from './asset-user-assignment';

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

describe('AssetUserAssignment', () => {
  let fixture: ComponentFixture<AssetUserAssignment>;
  let component: AssetUserAssignment;
  let assetApi: jasmine.SpyObj<AssetApi>;

  const users = [
    user({ displayName: 'Kovács Ágnes', mail: 'agnes@example.com' }),
    user({ displayName: 'Nagy Péter', isActive: false }),
    user({ displayName: 'Szabó Éva' }),
  ];

  beforeEach(async () => {
    assetApi = jasmine.createSpyObj<AssetApi>('AssetApi', ['assignUser']);
    assetApi.assignUser.and.returnValue(of({ assetId: 'asset-1', assignedUserId: users[0].id, assignedUserName: users[0].displayName }));

    await TestBed.configureTestingModule({
      imports: [AssetUserAssignment],
      providers: [
        provideRouter([]),
        { provide: AssetApi, useValue: assetApi },
        { provide: ApplicationUsersApi, useValue: { getAssignable: () => of(users) } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(AssetUserAssignment);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('assetId', 'asset-1');
    fixture.componentRef.setInput('assetStatus', 'In_HQ');
    fixture.componentRef.setInput('canEdit', true);
    fixture.detectChanges();
  });

  function select(selected: ApplicationUserListItem): void {
    component.selectUser({ option: { value: selected } } as MatAutocompleteSelectedEvent);
  }

  it('lists every user, inactive ones too', () => {
    expect(component.filteredUsers().length).toBe(3);
  });

  it('filters the list while typing, ignoring accents and case', () => {
    component.updateSearch('agnes');
    expect(component.filteredUsers().map(item => item.displayName)).toEqual(['Kovács Ágnes']);

    component.updateSearch('EVA');
    expect(component.filteredUsers().map(item => item.displayName)).toEqual(['Szabó Éva']);
  });

  it('saves the selected user and notifies the parent', () => {
    const changed = jasmine.createSpy('changed');
    component.assignmentChanged.subscribe(changed);
    const input = document.createElement('input');

    select(users[0]);
    expect(component.canSave()).toBeTrue();
    component.save(input);

    expect(assetApi.assignUser).toHaveBeenCalledWith('asset-1', users[0].id);
    expect(changed).toHaveBeenCalled();
  });

  it('cannot save without a selection or with the current user', () => {
    expect(component.canSave()).toBeFalse();

    fixture.componentRef.setInput('assignedUserId', users[0].id);
    select(users[0]);
    expect(component.canSave()).toBeFalse();
  });

  it('removes the assignment', () => {
    fixture.componentRef.setInput('assignedUserId', users[0].id);
    fixture.componentRef.setInput('assignedUserName', users[0].displayName);
    fixture.detectChanges();

    component.unassign();

    expect(assetApi.assignUser).toHaveBeenCalledWith('asset-1', null);
  });

  it('shows a Hungarian error message when saving fails', () => {
    assetApi.assignUser.and.returnValue(throwError(() => new HttpErrorResponse({ status: 409 })));

    select(users[2]);
    component.save(document.createElement('input'));

    expect(component.saveError()).toContain('a jelenlegi státuszában nem rendelhető felhasználóhoz');
  });

  it('explains when the selected user has no store', () => {
    assetApi.assignUser.and.returnValue(throwError(() => new HttpErrorResponse({ status: 422 })));

    select(users[2]);
    component.save(document.createElement('input'));

    expect(component.saveError()).toBe('A felhasználóhoz nincs áruház rendelve, ezért az eszköz nem rendelhető hozzá.');
  });

  it('does not offer the field for a disposed asset', () => {
    fixture.componentRef.setInput('assetStatus', 'Disposed');
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('[data-testid="assigned-user-input"]')).toBeNull();
  });
});
