import { Routes } from '@angular/router';
import { MsalGuard } from '@azure/msal-angular';
import { AppLayoutComponent } from './core/layout/app-layout';
import { permissionGuard } from './features/auth/guards/permission.guard';
import { loginRedirectGuard } from './features/auth/guards/login-redirect.guard';
import { APPLICATION_PERMISSIONS } from './features/auth/authorization/application-permission';

export const routes: Routes = [
  {
    path: 'login',
    canActivate: [loginRedirectGuard],
    loadComponent: () => import('./features/auth/login/login').then(component => component.Login),
  },
  {
    path: '',
    component: AppLayoutComponent,
    canActivate: [MsalGuard],
    children: [
      {
        path: '',
        pathMatch: 'full',
        redirectTo: 'dashboard',
      },
      {
        path: 'dashboard',
        canActivate: [permissionGuard],
        data: {
          permissions: [
            APPLICATION_PERMISSIONS.dashboardReadAll,
            APPLICATION_PERMISSIONS.dashboardReadOwnStore,
          ]
        },
        loadComponent: () => import('./features/dashboard/dashboard').then(component => component.Dashboard),
      },
      {
        path: 'assets/new',
        canActivate: [permissionGuard],
        data: {
          permissions: [
            APPLICATION_PERMISSIONS.assetsManage
          ]
        },
        loadComponent: () => import('./features/assets/asset-create/asset-create').then(component => component.AssetCreate),
      },
      {
        path: 'assets/:id/edit',
        canActivate: [permissionGuard],
        data: {
          permissions: [
            APPLICATION_PERMISSIONS.assetsManage
          ],
        },
        loadComponent: () => import('./features/assets/asset-update/asset-update').then(component => component.AssetUpdate),
      },
      {
        path: 'assets/:id',
        canActivate: [permissionGuard],
        data: {
          permissions: [
            APPLICATION_PERMISSIONS.assetsReadAll,
            APPLICATION_PERMISSIONS.assetsReadOwnStore
          ],
        },
        loadComponent: () => import('./features/assets/asset-details/asset-details').then(component => component.AssetDetails),
      },
      {
        path: 'asset-list',
        canActivate: [permissionGuard],
        data: {
          permissions: [
            APPLICATION_PERMISSIONS.assetsReadAll,
            APPLICATION_PERMISSIONS.assetsReadOwnStore
          ],
        },
        loadComponent: () => import('./features/assets/asset-list/asset-list').then(component => component.AssetList),
      },
      {
        path: 'stores/new',
        canActivate: [permissionGuard],
        data: {
          permissions: [
            APPLICATION_PERMISSIONS.storesManage
          ],
        },
        loadComponent: () =>
          import('./features/stores/store-create/store-create').then(component => component.StoreCreate),
      },
      {
        path: 'stores/:id/edit',
        canActivate: [permissionGuard],
        data: {
          permissions: [
            APPLICATION_PERMISSIONS.storesManage
          ],
        },
        loadComponent: () =>
          import('./features/stores/store-create/store-create').then(component => component.StoreCreate),
      },
      {
        path: 'stores/:id',
        canActivate: [permissionGuard],
        data: {
          permissions: [
            APPLICATION_PERMISSIONS.storesManage
          ],
        },
        loadComponent: () =>
          import('./features/stores/store-details/store-details').then(component => component.StoreDetails),
      },
      {
        path: 'stores',
        canActivate: [permissionGuard],
        data: {
          permissions: [
            APPLICATION_PERMISSIONS.storesManage
          ],
        },
        loadComponent: () =>
          import('./features/stores/store-list/store-list').then(component => component.StoreList),
      },
      {
        path: 'users',
        loadChildren: () => import('./features/users/users.routes').then(module => module.usersRoutes),
      },
      {
        // The former employee page moved under the "Felhasználók" menu.
        path: 'employees',
        pathMatch: 'full',
        redirectTo: 'users/employees',
      },
      // The inventories moved under "Ügyintézés"; old links (e.g. in e-mails) still work.
      {
        path: 'inventories',
        pathMatch: 'full',
        redirectTo: 'administration/inventories',
      },
      {
        path: 'inventories/:id',
        redirectTo: 'administration/inventories/:id',
      },
      {
        path: 'partners',
        canActivate: [permissionGuard],
        data: {
          permissions: [
            APPLICATION_PERMISSIONS.assetsManage
          ],
        },
        loadChildren: () => import('./features/partners/partners.routes').then(module => module.partnersRoutes),
      },
      {
        path: 'administration',
        loadChildren: () => import('../app/features/administration/administration.routes').then(module => module.administrationRoutes),
      },
      {
        path: 'settings',
        loadChildren: () => import('../app/features/settings/settings.routes').then(module => module.settingsRoutes),
      },
      {
        path: 'forbidden',
        loadComponent: () =>
          import(
            './features/auth/forbidden/forbidden'
          ).then(component => component.Forbidden),
      },
    ],
  },
  {
        path: 'asset-movement',
        loadComponent: () => import('./features/asset-movements/asset-movement-create/asset-movement-create').then(component => component.AssetMovementCreate),
  },
  {
    path: '**',
    redirectTo: 'login',
  },
];