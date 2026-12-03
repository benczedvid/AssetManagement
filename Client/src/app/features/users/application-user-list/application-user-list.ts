import { Component, computed, inject, OnInit, signal, ViewChild } from '@angular/core';
import { DatePipe } from '@angular/common';
import { Router } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatPaginator, MatPaginatorModule } from '@angular/material/paginator';
import { MatSelectModule } from '@angular/material/select';
import { MatSort, MatSortModule } from '@angular/material/sort';
import { MatTableDataSource, MatTableModule } from '@angular/material/table';
import {
  APPLICATION_ROLE_LABELS,
  APPLICATION_ROLES,
  ApplicationRole,
} from '../../auth/data-access/models/application-role';
import { ApplicationUsersApi } from '../data-access/application-users-api';
import { ApplicationUserListItem } from '../models/application-user-list-item';

/** Account state filter of the user list. */
export type UserStateFilter = 'all' | 'active' | 'inactive';

interface ApplicationUserFilter {
  readonly term: string;
  readonly role: ApplicationRole | null;
  readonly state: UserStateFilter;
  readonly storeNumber: string | null;
}

@Component({
  selector: 'app-application-user-list',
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
  templateUrl: './application-user-list.html',
  styleUrl: '../shared/people-list.css',
})
export class ApplicationUserList implements OnInit {
  private readonly applicationUsersApi = inject(ApplicationUsersApi);
  private readonly router = inject(Router);

  readonly displayedColumns: readonly string[] = [
    'displayName',
    'mail',
    'role',
    'storeNumber',
    'department',
    'jobTitle',
    'mobilePhone',
    'isActive',
    'lastLoginAtUtc',
  ];

  /** Opens the details page of the user (data and assigned assets). */
  openUser(user: ApplicationUserListItem): void {
    void this.router.navigate(['/users/application-users', user.id]);
  }

  readonly roleOptions = APPLICATION_ROLES
    .map(role => ({ value: role, label: roleLabel(role) }));

  readonly dataSource = new MatTableDataSource<ApplicationUserListItem>([]);

  readonly users = signal<ApplicationUserListItem[]>([]);
  readonly isLoading = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly searchTerm = signal('');
  readonly selectedRole = signal<ApplicationRole | null>(null);
  readonly selectedStore = signal<string | null>(null);
  readonly selectedState = signal<UserStateFilter>('all');
  readonly activeCount = computed(() => this.users().filter(user => user.isActive).length);
  readonly filteredCount = signal(0);

  readonly storeNumbers = computed(() =>
    [...new Set(this.users().map(user => user.storeNumber).filter((value): value is string => !!value))]
      .sort((first, second) => first.localeCompare(second, 'hu-HU', { numeric: true }))
  );

  readonly hasActiveFilter = computed(() =>
    this.searchTerm().trim() !== '' ||
    this.selectedRole() !== null ||
    this.selectedStore() !== null ||
    this.selectedState() !== 'all'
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
    this.dataSource.filterPredicate = (user, filter) =>
      matchesUser(user, JSON.parse(filter) as ApplicationUserFilter);

    this.dataSource.sortingDataAccessor = (user, column) => {
      if (column === 'role') {
        return roleLabel(user.role).toLocaleLowerCase('hu-HU');
      }

      if (column === 'isActive') {
        return user.isActive ? 0 : 1;
      }

      const value = user[column as keyof ApplicationUserListItem];

      return typeof value === 'string' ? value.toLocaleLowerCase('hu-HU') : '';
    };
  }

  ngOnInit(): void {
    this.loadUsers();
  }

  loadUsers(): void {
    if (this.isLoading()) {
      return;
    }

    this.isLoading.set(true);
    this.errorMessage.set(null);

    this.applicationUsersApi.getAllIncludingInactive().subscribe({
      next: users => {
        this.users.set(users);
        this.dataSource.data = users;
        this.applyFilter();
        this.isLoading.set(false);
      },
      error: error => {
        console.error('A felhasználók betöltése sikertelen.', error);

        this.errorMessage.set('A felhasználók listáját nem sikerült betölteni.');
        this.isLoading.set(false);
      }
    });
  }

  roleLabel(role: ApplicationRole): string {
    return roleLabel(role);
  }

  updateSearchTerm(value: string): void {
    this.searchTerm.set(value);
    this.applyFilter();
  }

  updateRole(role: ApplicationRole | null): void {
    this.selectedRole.set(role);
    this.applyFilter();
  }

  updateStore(storeNumber: string | null): void {
    this.selectedStore.set(storeNumber);
    this.applyFilter();
  }

  updateState(state: UserStateFilter): void {
    this.selectedState.set(state);
    this.applyFilter();
  }

  clearSearch(): void {
    this.searchTerm.set('');
    this.applyFilter();
  }

  clearFilters(): void {
    this.searchTerm.set('');
    this.selectedRole.set(null);
    this.selectedStore.set(null);
    this.selectedState.set('all');
    this.applyFilter();
  }

  private applyFilter(): void {
    const filter: ApplicationUserFilter = {
      term: this.searchTerm().trim().toLocaleLowerCase('hu-HU'),
      role: this.selectedRole(),
      storeNumber: this.selectedStore(),
      state: this.selectedState(),
    };

    this.dataSource.filter = JSON.stringify(filter);
    this.dataSource.paginator?.firstPage();
    this.filteredCount.set(this.dataSource.filteredData.length);
  }
}

function roleLabel(role: ApplicationRole): string {
  // Users synchronized from Entra ID without an application role have the Unknown role.
  return role === 'Unknown' ? 'Nincs szerepkör' : APPLICATION_ROLE_LABELS[role] ?? role;
}

function matchesUser(user: ApplicationUserListItem, filter: ApplicationUserFilter): boolean {
  if (filter.role !== null && user.role !== filter.role) {
    return false;
  }

  if (filter.storeNumber !== null && user.storeNumber !== filter.storeNumber) {
    return false;
  }

  if (filter.state !== 'all' && user.isActive !== (filter.state === 'active')) {
    return false;
  }

  if (!filter.term) {
    return true;
  }

  return [
    user.displayName,
    user.mail,
    roleLabel(user.role),
    user.storeNumber,
    user.department,
    user.jobTitle,
    user.mobilePhone,
  ].some(value => value?.toLocaleLowerCase('hu-HU').includes(filter.term));
}
