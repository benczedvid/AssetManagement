import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { CurrentUserApi } from '../../auth/current-user-api';
import { AdministrationLayout } from './administration-layout';

describe('AdministrationLayout', () => {
  let fixture: ComponentFixture<AdministrationLayout>;
  const canViewInventories = signal(true);

  beforeEach(async () => {
    canViewInventories.set(true);

    await TestBed.configureTestingModule({
      imports: [AdministrationLayout],
      providers: [
        provideRouter([]),
        {
          provide: CurrentUserApi,
          useValue: {
            currentUser: () => ({ isActive: true }),
            canViewInventories: () => canViewInventories(),
          },
        },
      ],
    }).compileComponents();
  });

  function links(): string[] {
    fixture = TestBed.createComponent(AdministrationLayout);
    fixture.detectChanges();

    return Array.from(fixture.nativeElement.querySelectorAll('nav a') as NodeListOf<HTMLAnchorElement>)
      .map(link => link.textContent?.trim() ?? '');
  }

  it('lists the inventory next to the other menu items', () => {
    expect(links()).toEqual(['dashboardÁttekintés', 'buildSzerviz', 'inventory_2Csomagfeladás', 'fact_checkLeltár']);
  });

  it('hides the inventory without permission', () => {
    canViewInventories.set(false);

    expect(links()).not.toContain('fact_checkLeltár');
  });
});
