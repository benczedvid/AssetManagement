import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { MatAutocompleteSelectedEvent } from '@angular/material/autocomplete';
import { of } from 'rxjs';

import { ApplicationUsersApi } from '../../users/data-access/application-users-api';
import { ApplicationUserListItem } from '../../users/models/application-user-list-item';
import { StoreApiService } from '../../stores/data-access/store-api';
import { VendorApiService } from '../../vendors/data-access/vendor-api';
import { CurrentUserApi } from '../../auth/current-user-api';
import { CatalogApi } from '../../catalog/data-access/catalog-api';
import { CatalogManufacturer, CatalogModel } from '../../catalog/data-access/catalog-models';
import { AssetApi } from '../data-access/asset-api';
import { AssetCreate } from './asset-create';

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

const manufacturer: CatalogManufacturer = { id: 'm1', name: 'Zebra', isActive: true, modelCount: 1, assetCount: 0 };
const model: CatalogModel = {
  id: 't1',
  manufacturerId: 'm1',
  manufacturerName: 'Zebra',
  manufacturerIsActive: true,
  assetType: 'PDT',
  name: 'TC52',
  isActive: true,
  assetCount: 0,
};

describe('AssetCreate', () => {
  let component: AssetCreate;
  let fixture: ComponentFixture<AssetCreate>;
  let assetApi: jasmine.SpyObj<AssetApi>;

  const storeId = crypto.randomUUID();
  const users = [
    user({ displayName: 'Szabó Éva' }),
    user({ displayName: 'Kovács Ágnes', mail: 'agnes@example.com' }),
    user({ displayName: 'Nagy Péter', isActive: false }),
  ];

  beforeEach(async () => {
    assetApi = jasmine.createSpyObj<AssetApi>('AssetApi', ['create']);
    assetApi.create.and.returnValue(of({} as never));

    await TestBed.configureTestingModule({
      imports: [AssetCreate],
      providers: [
        provideRouter([]),
        { provide: AssetApi, useValue: assetApi },
        { provide: StoreApiService, useValue: { getAll: () => of([{ id: storeId, storeNumber: '1', name: 'Központ' }]) } },
        { provide: VendorApiService, useValue: { getAll: () => of([]) } },
        { provide: ApplicationUsersApi, useValue: { getAssignable: () => of(users) } },
        { provide: CurrentUserApi, useValue: { currentUser: () => null, hasPermission: () => false } },
        { provide: CatalogApi, useValue: { getManufacturers: () => of([manufacturer]), getModels: () => of([model]) } },
      ],
    })
    .compileComponents();

    fixture = TestBed.createComponent(AssetCreate);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  function fillRequiredFields(): void {
    component.form.patchValue({
      assetName: 'PDT 1',
      assetType: 'PDT',
      serialNumber: 'SN-1',
      assignedStoreId: storeId,
    });
  }

  function select(selected: ApplicationUserListItem): void {
    component.selectUser({ option: { value: selected } } as MatAutocompleteSelectedEvent);
  }

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('offers the single manufacturer and model of the category and sends the model id', () => {
    fillRequiredFields();

    expect(component.form.controls.manufacturerId.value).toBe('m1');
    expect(component.form.controls.assetModelId.value).toBe('t1');

    component.save();

    expect(assetApi.create).toHaveBeenCalledWith(jasmine.objectContaining({ assetModelId: 't1' }));
  });

  it('lists every user sorted by name, inactive ones too', () => {
    expect(component.filteredUsers().map(item => item.displayName))
      .toEqual(['Kovács Ágnes', 'Nagy Péter', 'Szabó Éva']);
  });

  it('filters the user list while typing, ignoring accents and case', () => {
    component.updateUserSearch('agnes');
    expect(component.filteredUsers().map(item => item.displayName)).toEqual(['Kovács Ágnes']);

    component.updateUserSearch('EXAMPLE.COM');
    expect(component.filteredUsers().map(item => item.displayName)).toEqual(['Kovács Ágnes']);
  });

  it('sends the id of the selected user', () => {
    fillRequiredFields();
    select(users[1]);

    component.save();

    expect(assetApi.create).toHaveBeenCalledWith(jasmine.objectContaining({ assignedUserId: users[1].id }));
  });

  it('sends no user when none is selected', () => {
    fillRequiredFields();

    component.save();

    expect(assetApi.create).toHaveBeenCalledWith(jasmine.objectContaining({ assignedUserId: null }));
  });

  it('drops the selection when the name is edited', () => {
    select(users[0]);
    component.updateUserSearch('Szabó');

    expect(component.form.controls.assignedUserId.value).toBe('');
    expect(component.userSelectionInvalid()).toBeTrue();
  });

  it('does not save while typed text is not a selected user', () => {
    fillRequiredFields();
    component.updateUserSearch('valaki');

    component.save();

    expect(assetApi.create).not.toHaveBeenCalled();
  });

  it('clears the selected user', () => {
    const input = document.createElement('input');
    input.value = users[0].displayName;
    select(users[0]);

    component.clearUser(input);

    expect(component.form.controls.assignedUserId.value).toBe('');
    expect(component.userSelectionInvalid()).toBeFalse();
  });
});
