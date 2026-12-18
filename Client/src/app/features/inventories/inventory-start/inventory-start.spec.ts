import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';

import { InventoriesApi } from '../data-access/inventories-api';
import type { InventoryPreview } from '../models/inventory';
import { InventoryStart, toIsoDate } from './inventory-start';

const preview: InventoryPreview = {
  storeId: 'store-1',
  storeNumber: '101',
  storeName: 'Teszt áruház',
  openInventory: null,
  rows: [
    { assetType: 'PDT', expectedCount: 3, otherCount: 0, lastInventoryAtUtc: null, lastInventoryType: null },
    { assetType: 'Notebook', expectedCount: 0, otherCount: 1, lastInventoryAtUtc: null, lastInventoryType: null },
  ],
};

describe('InventoryStart', () => {
  let fixture: ComponentFixture<InventoryStart>;
  let component: InventoryStart;

  beforeEach(async () => {
    const api = jasmine.createSpyObj<InventoriesApi>('InventoriesApi', ['getStores', 'getPreview', 'start']);
    api.getStores.and.returnValue(of([]));
    api.getPreview.and.returnValue(of(preview));

    await TestBed.configureTestingModule({
      imports: [InventoryStart],
      providers: [provideRouter([]), { provide: InventoriesApi, useValue: api }],
    }).compileComponents();

    fixture = TestBed.createComponent(InventoryStart);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  function fillStoreAndDueDate(): void {
    component.selectStore('store-1');
    component.dueDate.set(toIsoDate(new Date()));
  }

  it('selects no inventory type by default', () => {
    const cards: HTMLElement[] = Array.from(fixture.nativeElement.querySelectorAll('.type-card'));

    expect(component.type()).toBeNull();
    expect(cards.map(card => card.getAttribute('aria-checked'))).toEqual(['false', 'false']);
  });

  it('cannot start and selects no category until a type is chosen', () => {
    fillStoreAndDueDate();

    expect(component.effectiveTypes()).toEqual([]);
    expect(component.isSelected('PDT')).toBeFalse();
    expect(component.canStart()).toBeFalse();
  });

  it('includes every category for an IT inventory', () => {
    fillStoreAndDueDate();
    component.selectType('It');

    expect(component.effectiveTypes()).toEqual(['PDT', 'Notebook']);
    expect(component.canStart()).toBeTrue();
  });

  it('uses the chosen categories for a store inventory', () => {
    fillStoreAndDueDate();
    component.selectType('Store');

    expect(component.effectiveTypes()).toEqual(['PDT']);
    expect(component.canStart()).toBeTrue();
  });
});
