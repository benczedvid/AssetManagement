import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';

import { CurrentUserApi } from '../../auth/current-user-api';

@Component({
  selector: 'app-administration-layout',
  standalone: true,
  imports: [
    RouterLink,
    RouterLinkActive,
    RouterOutlet,
  ],
  templateUrl: './administration-layout.html',
  styleUrl: './administration-layout.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdministrationLayout {
  private readonly currentUserApi = inject(CurrentUserApi);

  readonly canViewInventories = computed(() =>
    this.currentUserApi.currentUser()?.isActive === true &&
    this.currentUserApi.canViewInventories()
  );
}