import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatChipsModule } from '@angular/material/chips';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { finalize } from 'rxjs';

import { CurrentUserApi } from '../../auth/current-user-api';
import { InventoriesApi } from '../data-access/inventories-api';
import {
  getProblemMessage,
  INVENTORY_STATUS_LABELS,
  INVENTORY_TYPE_LABELS,
  InventoryListItem,
  InventoryStatus,
  toUtcDate,
} from '../models/inventory';

type StatusFilter = 'open' | InventoryStatus | 'all';

@Component({
  selector: 'app-inventory-list',
  standalone: true,
  imports: [DatePipe, RouterLink, MatButtonModule, MatChipsModule, MatIconModule, MatProgressSpinnerModule],
  templateUrl: './inventory-list.html',
  styleUrl: '../inventories.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class InventoryList implements OnInit {
  private readonly api = inject(InventoriesApi);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly currentUserApi = inject(CurrentUserApi);

  readonly typeLabels = INVENTORY_TYPE_LABELS;
  readonly statusLabels = INVENTORY_STATUS_LABELS;
  readonly toUtcDate = toUtcDate;

  readonly items = signal<readonly InventoryListItem[]>([]);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly statusFilter = signal<StatusFilter>('open');

  readonly canManage = computed(() => this.currentUserApi.currentUser() !== null && this.currentUserApi.canManageInventories());

  readonly filteredItems = computed(() => {
    const filter = this.statusFilter();

    return this.items().filter(item => {
      switch (filter) {
        case 'all':
          return true;
        case 'open':
          return item.status === 'InProgress' || item.status === 'Submitted';
        default:
          return item.status === filter;
      }
    });
  });

  readonly counts = computed(() => {
    const items = this.items();

    return {
      all: items.length,
      open: items.filter(item => item.status === 'InProgress' || item.status === 'Submitted').length,
      submitted: items.filter(item => item.status === 'Submitted').length,
      approved: items.filter(item => item.status === 'Approved').length,
      cancelled: items.filter(item => item.status === 'Cancelled').length,
    };
  });

  ngOnInit(): void {
    this.currentUserApi.getOrCreateCurrentUser()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({ next: () => this.load(), error: () => this.load() });
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);

    this.api.getList()
      .pipe(takeUntilDestroyed(this.destroyRef), finalize(() => this.loading.set(false)))
      .subscribe({
        next: response => this.items.set(response.items),
        error: error => {
          this.items.set([]);
          this.error.set(getProblemMessage(error, 'A leltárak nem tölthetők be.'));
        },
      });
  }

  setFilter(value: StatusFilter | null | undefined): void {
    this.statusFilter.set(value ?? 'all');
  }

  open(item: InventoryListItem): void {
    void this.router.navigate(['/administration/inventories', item.id]);
  }

  checkedCount(item: InventoryListItem): number {
    return item.counts.expectedCount - item.counts.pendingCount;
  }

  statusTone(status: InventoryStatus): string {
    switch (status) {
      case 'InProgress':
        return 'blue';
      case 'Submitted':
        return 'amber';
      case 'Approved':
        return 'green';
      default:
        return 'gray';
    }
  }
}
