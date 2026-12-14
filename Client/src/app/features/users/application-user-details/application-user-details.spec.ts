import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { MatDialog } from '@angular/material/dialog';
import { of } from 'rxjs';

import { AssetApi } from '../../assets/data-access/asset-api';
import { CurrentUserApi } from '../../auth/current-user-api';
import { ApplicationUsersApi } from '../data-access/application-users-api';
import { HandoverDocumentPdf } from '../handover-documents/handover-document-pdf';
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
    macAddress: null,
    wiFiMacAddress: null,
    ...overrides,
  };
}

describe('ApplicationUserDetailsPage', () => {
  let fixture: ComponentFixture<ApplicationUserDetailsPage>;
  let component: ApplicationUserDetailsPage;
  let documentPdf: jasmine.SpyObj<HandoverDocumentPdf>;
  let assetApi: { assignUser: jasmine.Spy };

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
    documentPdf = jasmine.createSpyObj<HandoverDocumentPdf>('HandoverDocumentPdf', ['download']);
    documentPdf.download.and.resolveTo('document.pdf');
    assetApi = { assignUser: jasmine.createSpy('assignUser').and.returnValue(of(null)) };

    await TestBed.configureTestingModule({
      imports: [ApplicationUserDetailsPage],
      providers: [
        provideRouter([]),
        { provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap({ id: 'user-1' }) } } },
        { provide: ApplicationUsersApi, useValue: { getDetails: () => of(user) } },
        { provide: AssetApi, useValue: assetApi },
        { provide: CurrentUserApi, useValue: { canManageAssets: () => true, currentUser: () => ({ displayName: 'Bencze Dávid' }) } },
        { provide: HandoverDocumentPdf, useValue: documentPdf },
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

  function printButton(): HTMLButtonElement {
    return fixture.nativeElement.querySelector('[data-testid="print-document"]');
  }

  it('enables printing only when an asset is selected', () => {
    expect(fixture.nativeElement.querySelector('[data-testid="document-type"]')).not.toBeNull();
    expect(printButton().disabled).toBeTrue();

    component.toggleAsset(user.assets[0], true);
    fixture.detectChanges();

    expect(printButton().disabled).toBeFalse();
  });

  it('prints one document with the selected assets, from the logged-in user to this user', async () => {
    component.toggleAll(true);
    component.documentType.set('TemporaryHandover');

    await component.printDocument();

    expect(documentPdf.download).toHaveBeenCalledTimes(1);
    const data = documentPdf.download.calls.mostRecent().args[0];
    expect(data.type).toBe('TemporaryHandover');
    expect(data.assets.map(a => a.inventoryNumber)).toEqual([315, 316]);
    expect(data.recipientName).toBe('Kiss Anna');
    expect(data.handedOverByName).toBe('Bencze Dávid');
    expect(assetApi.assignUser).not.toHaveBeenCalled();
    expect(component.actionSuccess()).toBe('A dokumentum elkészült.');
  });

  it('removes the assets from the user after a confirmed recapture', async () => {
    const dialog = (component as unknown as { dialog: MatDialog }).dialog;
    spyOn(dialog, 'open').and.returnValue({ afterClosed: () => of(true) } as never);
    component.toggleAsset(user.assets[1], true);
    component.documentType.set('Recapture');

    await component.printDocument();

    expect(documentPdf.download).toHaveBeenCalledTimes(1);
    expect(assetApi.assignUser).toHaveBeenCalledOnceWith(user.assets[1].assetId, null, true);
  });

  it('does nothing when the recapture is cancelled', async () => {
    const dialog = (component as unknown as { dialog: MatDialog }).dialog;
    spyOn(dialog, 'open').and.returnValue({ afterClosed: () => of(false) } as never);
    component.toggleAsset(user.assets[0], true);
    component.documentType.set('Recapture');

    await component.printDocument();

    expect(documentPdf.download).not.toHaveBeenCalled();
    expect(assetApi.assignUser).not.toHaveBeenCalled();
  });
});
