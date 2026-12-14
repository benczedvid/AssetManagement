import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, effect, inject, input, output, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { MatAutocompleteModule, MatAutocompleteSelectedEvent } from '@angular/material/autocomplete';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { finalize } from 'rxjs';

import { ApplicationUsersApi } from '../../users/data-access/application-users-api';
import { ApplicationUserListItem } from '../../users/models/application-user-list-item';
import { AssetApi } from '../data-access/asset-api';
import { AssetStatus } from '../models/asset-status';

/** Maximum number of suggestions shown in the dropdown. */
const MAX_SUGGESTIONS = 50;

/**
 * Shows and edits the application user an asset is assigned to.
 *
 * Users with the asset management permission get a text field with a
 * dropdown that lists the users and filters it while typing. Any user,
 * including inactive ones, can be selected. This assignment is independent
 * of the employee checkout of PDT devices.
 */
@Component({
  selector: 'app-asset-user-assignment',
  standalone: true,
  imports: [
    RouterLink,
    MatAutocompleteModule,
    MatButtonModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
  ],
  templateUrl: './asset-user-assignment.html',
  styleUrl: './asset-user-assignment.css',
})
export class AssetUserAssignment {
  private readonly applicationUsersApi = inject(ApplicationUsersApi);
  private readonly assetApi = inject(AssetApi);

  readonly assetId = input.required<string>();
  readonly assetStatus = input.required<AssetStatus>();
  readonly assignedUserId = input<string | null>(null);
  readonly assignedUserName = input<string | null>(null);
  /** Whether the current user may change the assignment. */
  readonly canEdit = input(false);
  /** Whether the user name may link to the user's details page. */
  readonly canOpenUser = input(false);

  /** Emitted after the assignment has been saved. */
  readonly assignmentChanged = output<void>();

  readonly users = signal<readonly ApplicationUserListItem[]>([]);
  readonly usersLoading = signal(false);
  readonly usersLoadError = signal<string | null>(null);

  readonly searchText = signal('');
  readonly selectedUser = signal<ApplicationUserListItem | null>(null);
  readonly isSaving = signal(false);
  readonly saveError = signal<string | null>(null);

  readonly isDisposed = computed(() => this.assetStatus() === 'Disposed');

  readonly filteredUsers = computed(() => {
    const term = normalize(this.searchText());
    const users = this.users();

    const matches = term.length === 0
      ? users
      : users.filter(user =>
          normalize(user.displayName).includes(term) ||
          normalize(user.mail ?? '').includes(term));

    return matches.slice(0, MAX_SUGGESTIONS);
  });

  readonly hasMoreMatches = computed(() => {
    const term = normalize(this.searchText());

    return term.length === 0
      ? this.users().length > MAX_SUGGESTIONS
      : this.users().filter(user =>
          normalize(user.displayName).includes(term) ||
          normalize(user.mail ?? '').includes(term)).length > MAX_SUGGESTIONS;
  });

  readonly canSave = computed(() => {
    const selected = this.selectedUser();

    return selected !== null &&
      selected.id !== this.assignedUserId() &&
      !this.isSaving() &&
      !this.isDisposed();
  });

  constructor() {
    // Load the selectable users once editing becomes possible.
    effect(() => {
      if (this.canEdit() && this.users().length === 0 && !this.usersLoading() && this.usersLoadError() === null) {
        this.loadUsers();
      }
    });
  }

  displayUser = (user: ApplicationUserListItem | string | null): string => {
    if (user === null) {
      return '';
    }

    return typeof user === 'string' ? user : user.displayName;
  };

  updateSearch(value: string): void {
    this.searchText.set(value);
    this.saveError.set(null);

    // Typing invalidates a previous selection.
    const selected = this.selectedUser();

    if (selected !== null && selected.displayName !== value) {
      this.selectedUser.set(null);
    }
  }

  selectUser(event: MatAutocompleteSelectedEvent): void {
    const user = event.option.value as ApplicationUserListItem;

    this.selectedUser.set(user);
    this.searchText.set(user.displayName);
    this.saveError.set(null);
  }

  clearSearch(input: HTMLInputElement): void {
    input.value = '';
    this.searchText.set('');
    this.selectedUser.set(null);
    this.saveError.set(null);
  }

  save(input: HTMLInputElement): void {
    const user = this.selectedUser();

    if (user === null || !this.canSave()) {
      return;
    }

    this.submit(user.id, () => this.clearSearch(input));
  }

  unassign(): void {
    if (this.assignedUserId() === null || this.isSaving()) {
      return;
    }

    this.submit(null);
  }

  loadUsers(): void {
    this.usersLoading.set(true);
    this.usersLoadError.set(null);

    this.applicationUsersApi
      .getAssignable()
      .pipe(finalize(() => this.usersLoading.set(false)))
      .subscribe({
        next: users => this.users.set(
          [...users].sort((first, second) => first.displayName.localeCompare(second.displayName, 'hu-HU'))),
        error: (error: HttpErrorResponse) => {
          console.error('A felhasználók betöltése sikertelen.', error);
          this.usersLoadError.set('A felhasználók listája nem tölthető be.');
        },
      });
  }

  private submit(userId: string | null, onSuccess?: () => void): void {
    this.isSaving.set(true);
    this.saveError.set(null);

    this.assetApi
      .assignUser(this.assetId(), userId)
      .pipe(finalize(() => this.isSaving.set(false)))
      .subscribe({
        next: () => {
          onSuccess?.();
          this.assignmentChanged.emit();
        },
        error: (error: HttpErrorResponse) => {
          console.error('A felhasználó hozzárendelése sikertelen.', error);
          this.saveError.set(getAssignmentErrorMessage(error));
        },
      });
  }
}

function normalize(value: string): string {
  return value
    .toLocaleLowerCase('hu-HU')
    .normalize('NFD')
    .replace(/[̀-ͯ]/g, '')
    .trim();
}

/** Hungarian error message for a failed assignment request. */
export function getAssignmentErrorMessage(error: HttpErrorResponse): string {
  switch (error.status) {
    case 0:
      return 'A szerver nem érhető el. Ellenőrizd a kapcsolatot.';
    case 403:
      return 'Nincs jogosultságod az eszköz hozzárendeléséhez.';
    case 404:
      return 'Az eszköz vagy a felhasználó nem található.';
    case 409:
      return 'Az eszköz a jelenlegi státuszában nem rendelhető felhasználóhoz. Csak központban vagy áruházban lévő eszköz rendelhető hozzá (szervizben, úton lévő vagy selejtezett nem).';
    case 422:
      return 'A felhasználóhoz nincs áruház rendelve, ezért az eszköz nem rendelhető hozzá.';
    default:
      return 'A hozzárendelés mentése nem sikerült.';
  }
}
