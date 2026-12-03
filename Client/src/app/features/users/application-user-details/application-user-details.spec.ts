import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { of } from 'rxjs';

import { AssetApi } from '../../assets/data-access/asset-api';
import { CurrentUserApi } from '../../auth/current-user-api';
import { ApplicationUsersApi } from '../data-access/application-users-api';
import { ApplicationUserAsset, ApplicationUserDetails } from '../models/application-user-details';
import { ApplicationUserDetailsPage } from './application-user-details';

function asset(overrides: Partial<ApplicationUserAsset>): ApplicationUserAsset {
  return {
    assetId: crypto.randomUUID(),
    inventoryNumber: 1,
    assetName: 'Eszköz',
    assetType: 'Notebook',
    assetStatus: 'In_HQ',
    manufacturer: 'Lenovo',
    model: 'E14',
    serialNumber: 'SN',
    storeNumber: '001',
    storeName: 'Központ',
    ...overrides,
  };
}

describe('ApplicationUserDetailsPage', () => {
  let fixture: ComponentFixture<ApplicationUserDetailsPage>;
  let component: ApplicationUserDetailsPage;

  const user: ApplicationUserDetails = {
    id: 'user-1',
    displayName: 'Kiss Anna',
    firstName: 'Anna',
    lastName: 'Kiss',
    mail: 'anna@example.com',
    role: 'HotlineAgent',
    storeNumber: null,
    storeName: null,
    department: 'IT',
    jobTitle: 'Hotline',
    mobilePhone: null,
    isActive: true,
    lastLoginAtUtc: null,
    assets: [
      asset({ assetName: 'HUHQLAP0287', inventoryNumber: 315 }),
      asset({ assetName: 'HUHQMON0012', inventoryNumber: 316, assetType: 'Monitor' }),
    ],
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ApplicationUserDetailsPage],
      providers: [
        provideRouter([]),
        { provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap({ id: 'user-1' }) } } },
        { provide: ApplicationUsersApi, useValue: { getDetails: () => of(user) } },
        { provide: AssetApi, useValue: { assignUser: () => of(null) } },
        { provide: CurrentUserApi, useValue: { canManageAssets: () => true } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(ApplicationUserDetailsPage);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('shows the user data and the assigned assets', () => {
    const text: string = fixture.nativeElement.textContent;

    expect(text).toContain('Kiss Anna');
    expect(text).toContain('anna@example.com');
    expect(text).toContain('Hotline munkatárs');
    expect(fixture.nativeElement.querySelectorAll('tr.mat-mdc-row').length).toBe(2);
    expect(fixture.nativeElement.querySelector('[data-testid="add-asset"]')).not.toBeNull();
  });

  it('has a checkbox in front of every row and a select-all checkbox', () => {
    expect(fixture.nativeElement.querySelectorAll('tr.mat-mdc-row mat-checkbox').length).toBe(2);

    component.toggleAsset(user.assets[0], true);
    expect(component.someSelected()).toBeTrue();
    expect(component.selectedCount()).toBe(1);

    component.toggleAll(true);
    expect(component.allSelected()).toBeTrue();

    component.toggleAll(false);
    expect(component.selectedCount()).toBe(0);
  });
});
