import { Component, computed, inject, OnInit, signal, ViewChild } from '@angular/core';
import { DatePipe } from '@angular/common';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatPaginator, MatPaginatorModule } from '@angular/material/paginator';
import { MatSelectModule } from '@angular/material/select';
import { MatSort, MatSortModule } from '@angular/material/sort';
import { MatTableDataSource, MatTableModule } from '@angular/material/table';
import { EmployeeApiService } from '../data-access/employee-api';
import { GetEmployeesResponse } from '../data-access/models/get-employees-response';

/** Employment state filter of the employee list. */
export type EmploymentFilter = 'all' | 'active' | 'left';

interface EmployeeFilter {
  readonly term: string;
  readonly storeNumber: string | null;
  readonly employment: EmploymentFilter;
}

@Component({
  selector: 'app-employee-list',
  imports: [
    DatePipe,
    MatButtonModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatPaginatorModule,
    MatSelectModule,
    MatSortModule,
    MatTableModule,
  ],
  templateUrl: './employee-list.html',
  styleUrls: ['../../users/shared/people-list.css', './employee-list.css'],
})
export class EmployeeList implements OnInit {
  private readonly employeeApiService = inject(EmployeeApiService);

  readonly displayedColumns: readonly string[] = [
    'employeeNumber',
    'fullName',
    'employmentStartDate',
    'employmentEndDate',
    'storeNumber',
    'organizationType',
    'positionCode',
    'position',
    'phoneNumber',
    'email',
  ];

  readonly dataSource = new MatTableDataSource<GetEmployeesResponse>([]);

  readonly employees = signal<GetEmployeesResponse[]>([]);
  readonly isLoading = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly searchTerm = signal('');
  readonly selectedStore = signal<string | null>(null);
  readonly selectedEmployment = signal<EmploymentFilter>('all');
  readonly filteredCount = signal(0);

  readonly storeNumbers = computed(() =>
    [...new Set(this.employees().map(employee => employee.storeNumber).filter(Boolean))]
      .sort((first, second) => first.localeCompare(second, 'hu-HU', { numeric: true }))
  );

  readonly hasActiveFilter = computed(() =>
    this.searchTerm().trim() !== '' ||
    this.selectedStore() !== null ||
    this.selectedEmployment() !== 'all'
  );

  @ViewChild(MatSort)
  set sort(sort: MatSort | undefined) {
    if (sort) {
      this.dataSource.sort = sort;
    }
  }

  @ViewChild(MatPaginator)
  set paginator(paginator: MatPaginator | undefined) {
    if (paginator) {
      this.dataSource.paginator = paginator;
    }
  }

  constructor() {
    this.dataSource.filterPredicate = (employee, filter) =>
      matchesEmployee(employee, JSON.parse(filter) as EmployeeFilter);

    this.dataSource.sortingDataAccessor = (employee, column) => {
      const value = employee[column as keyof GetEmployeesResponse];

      return typeof value === 'string' ? value.toLocaleLowerCase('hu-HU') : '';
    };
  }

  ngOnInit(): void {
    this.loadEmployees();
  }

  loadEmployees(): void {
    if (this.isLoading()) {
      return;
    }

    this.isLoading.set(true);
    this.errorMessage.set(null);

    this.employeeApiService.getAll().subscribe({
      next: employees => {
        this.employees.set(employees);
        this.dataSource.data = employees;
        this.applyFilter();
        this.isLoading.set(false);
      },
      error: error => {
        console.error('A dolgozók betöltése sikertelen.', error);

        this.errorMessage.set('A dolgozók listáját nem sikerült betölteni.');
        this.isLoading.set(false);
      }
    });
  }

  updateSearchTerm(value: string): void {
    this.searchTerm.set(value);
    this.applyFilter();
  }

  updateStore(storeNumber: string | null): void {
    this.selectedStore.set(storeNumber);
    this.applyFilter();
  }

  updateEmployment(employment: EmploymentFilter): void {
    this.selectedEmployment.set(employment);
    this.applyFilter();
  }

  clearSearch(): void {
    this.searchTerm.set('');
    this.applyFilter();
  }

  clearFilters(): void {
    this.searchTerm.set('');
    this.selectedStore.set(null);
    this.selectedEmployment.set('all');
    this.applyFilter();
  }

  private applyFilter(): void {
    const filter: EmployeeFilter = {
      term: this.searchTerm().trim().toLocaleLowerCase('hu-HU'),
      storeNumber: this.selectedStore(),
      employment: this.selectedEmployment(),
    };

    this.dataSource.filter = JSON.stringify(filter);
    this.dataSource.paginator?.firstPage();
    this.filteredCount.set(this.dataSource.filteredData.length);
  }
}

function matchesEmployee(employee: GetEmployeesResponse, filter: EmployeeFilter): boolean {
  if (filter.storeNumber !== null && employee.storeNumber !== filter.storeNumber) {
    return false;
  }

  if (filter.employment !== 'all') {
    const hasLeft = employee.employmentEndDate !== null &&
      new Date(employee.employmentEndDate).getTime() < Date.now();

    if ((filter.employment === 'left') !== hasLeft) {
      return false;
    }
  }

  if (!filter.term) {
    return true;
  }

  return [
    employee.employeeNumber,
    employee.fullName,
    employee.storeNumber,
    employee.organizationType,
    employee.positionCode,
    employee.position,
    employee.phoneNumber,
    employee.email,
  ].some(value => value?.toLocaleLowerCase('hu-HU').includes(filter.term));
}
