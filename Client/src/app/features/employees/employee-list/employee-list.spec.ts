import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';

import { EmployeeList } from './employee-list';
import { EmployeeApiService } from '../data-access/employee-api';
import { GetEmployeesResponse } from '../data-access/models/get-employees-response';

function employee(overrides: Partial<GetEmployeesResponse>): GetEmployeesResponse {
  return {
    employeeNumber: '1000',
    fullName: 'Teszt Elek',
    employmentStartDate: '2020-01-01T00:00:00',
    employmentEndDate: null,
    storeNumber: '01',
    organizationType: 'Áruház',
    positionCode: 'P1',
    position: 'Eladó',
    phoneNumber: null,
    email: null,
    ...overrides,
  };
}

describe('EmployeeList', () => {
  let component: EmployeeList;
  let fixture: ComponentFixture<EmployeeList>;

  const employees: GetEmployeesResponse[] = [
    employee({ employeeNumber: '1001', fullName: 'Kovács Anna', storeNumber: '01' }),
    employee({ employeeNumber: '1002', fullName: 'Nagy Béla', storeNumber: '02', position: 'Raktáros' }),
    employee({ employeeNumber: '1003', fullName: 'Szabó Csaba', storeNumber: '02', employmentEndDate: '2021-05-31T00:00:00' }),
  ];

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [EmployeeList],
      providers: [
        { provide: EmployeeApiService, useValue: { getAll: () => of(employees) } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(EmployeeList);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  function renderedRows(): number {
    fixture.detectChanges();
    return fixture.nativeElement.querySelectorAll('tr.mat-mdc-row').length;
  }

  it('lists every employee in the Material table with a paginator', () => {
    expect(renderedRows()).toBe(3);
    expect(fixture.nativeElement.querySelector('mat-paginator')).toBeTruthy();
    expect(component.filteredCount()).toBe(3);
  });

  it('searches by name, employee number and position', () => {
    component.updateSearchTerm('nagy');
    expect(renderedRows()).toBe(1);

    component.updateSearchTerm('1003');
    expect(renderedRows()).toBe(1);

    component.updateSearchTerm('RAKTÁR');
    expect(renderedRows()).toBe(1);
  });

  it('filters by store and employment state', () => {
    component.updateStore('02');
    expect(component.filteredCount()).toBe(2);

    component.updateEmployment('active');
    expect(component.filteredCount()).toBe(1);

    component.clearFilters();
    expect(component.filteredCount()).toBe(3);
  });

  it('offers the store numbers of the loaded employees', () => {
    expect(component.storeNumbers()).toEqual(['01', '02']);
  });
});
