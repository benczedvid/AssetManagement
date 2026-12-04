import { Routes } from '@angular/router';

import { APPLICATION_PERMISSIONS } from '../auth/authorization/application-permission';
import { permissionGuard } from '../auth/guards/permission.guard';

export const inventoriesRoutes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    canActivate: [permissionGuard],
    data: {
      permissions: [
        APPLICATION_PERMISSIONS.inventoriesReadAll,
        APPLICATION_PERMISSIONS.inventoriesReadOwnStore,
      ],
    },
    loadComponent: () => import('./inventory-list/inventory-list').then(component => component.InventoryList),
  },
  {
    path: 'new',
    canActivate: [permissionGuard],
    data: {
      permissions: [APPLICATION_PERMISSIONS.inventoriesManage],
    },
    loadComponent: () => import('./inventory-start/inventory-start').then(component => component.InventoryStart),
  },
  {
    path: ':id',
    canActivate: [permissionGuard],
    data: {
      permissions: [
        APPLICATION_PERMISSIONS.inventoriesReadAll,
        APPLICATION_PERMISSIONS.inventoriesReadOwnStore,
      ],
    },
    loadComponent: () => import('./inventory-details/inventory-details').then(component => component.InventoryDetails),
  },
];
