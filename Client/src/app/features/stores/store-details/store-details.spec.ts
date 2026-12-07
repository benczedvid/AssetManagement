import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { StoreDetails } from './store-details';
import { environment } from '../../../../environments/environment';
import { StoreAssetSummaryResponse } from '../data-access/models/store-asset-summary';

describe('StoreDetails', () => {
  const storeId = 'store-1';
  const baseUrl = `${environment.api.baseUrl}/stores/${storeId}`;

  let fixture: ComponentFixture<StoreDetails>;
  let component: StoreDetails;
  let http: HttpTestingController;

  const summary: StoreAssetSummaryResponse = {
    storeId,
    rows: [
      { assetType: 'PDT', activeCount: 38, inactiveCount: 4, totalCount: 42, targetCount: 45, discrepancy: -3 },
      { assetType: 'Notebook', activeCount: 6, inactiveCount: 1, totalCount: 7, targetCount: 6, discrepancy: 1 },
      { assetType: 'Monitor', activeCount: 9, inactiveCount: 2, totalCount: 11, targetCount: null, discrepancy: null },
    ],
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [StoreDetails],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        { provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap({ id: storeId }) } } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(StoreDetails);
    component = fixture.componentInstance;
    http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();

    http.expectOne(baseUrl).flush({
      id: storeId,
      storeNumber: '101',
      name: 'Budaörs',
      address: { countryCode: 'HUN', postalCode: '2040', city: 'Budaörs', street: 'Példa', publicSpace: 'Street', houseNumber: '1' },
    });
    http.expectOne(`${baseUrl}/asset-summary`).flush(summary);
    fixture.detectChanges();
  });

  afterEach(() => http.verify());

  it('shows the store card and one row per asset type in asset type order', () => {
    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('101 – Budaörs');
    expect(component.rows().map(row => row.assetType)).toEqual(['Notebook', 'Monitor', 'PDT']);
    expect(text).toContain('nincs meghatározva');
    // The discrepancy uses a real minus sign (U+2212), not a hyphen.
    expect(text).toContain('−3');
    expect(text).toContain('+1');
  });

  it('recalculates the discrepancy when the target changes', () => {
    component.updateTarget('PDT', '40');
    const pdt = component.rows().find(row => row.assetType === 'PDT')!;
    expect(component.discrepancyOf(pdt)).toBe(2);
  });

  it('rejects negative and fractional targets', () => {
    component.updateTarget('PDT', '-1');
    expect(component.hasInvalidTarget()).toBeTrue();
    component.updateTarget('PDT', '1.5');
    expect(component.hasInvalidTarget()).toBeTrue();
    component.updateTarget('PDT', '');
    expect(component.hasInvalidTarget()).toBeFalse();
  });

  it('offers only known asset types that are not listed yet', () => {
    expect(component.addableAssetTypes()).toEqual(['DesktopComputer', 'ThinClient', 'Printer']);
  });

  it('adds a new category and saves every row, empty target as null', () => {
    component.openAddCategory();
    component.newCategoryType.set('Printer');
    component.newCategoryTarget.set('3');
    component.addCategory();
    component.updateTarget('Monitor', '');

    component.save();

    const request = http.expectOne(`${baseUrl}/asset-targets`);
    expect(request.request.method).toBe('PUT');
    expect(request.request.body.targets).toEqual([
      { assetType: 'Notebook', targetCount: 6 },
      { assetType: 'Monitor', targetCount: null },
      { assetType: 'Printer', targetCount: 3 },
      { assetType: 'PDT', targetCount: 45 },
    ]);

    request.flush({
      storeId,
      rows: [
        ...summary.rows,
        { assetType: 'Printer', activeCount: 0, inactiveCount: 0, totalCount: 0, targetCount: 3, discrepancy: -3 },
      ],
    });

    expect(component.saveSuccess()).toBeTrue();
    expect(component.rows().every(row => !row.isNew)).toBeTrue();
  });

  it('does not save while a target is invalid', () => {
    component.updateTarget('PDT', '-5');
    component.save();
    http.expectNone(`${baseUrl}/asset-targets`);
  });
});
