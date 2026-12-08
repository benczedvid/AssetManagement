import { Routes } from '@angular/router';

import { permissionGuard } from '../auth/guards/permission.guard';
import { APPLICATION_PERMISSIONS } from '../auth/authorization/application-permission';
import { USER_SYNCHRONIZATION_SECTION } from './data-access/settings-models';

const viewSettings = {
  permissions: [
    APPLICATION_PERMISSIONS.settingsRead,
  ],
};

const viewServiceDesk = {
  permissions: [
    APPLICATION_PERMISSIONS.serviceCasesManageAll,
  ],
};

export const settingsRoutes: Routes = [
  {
    path: '',
    loadComponent: () => import('./settings-layout/settings-layout').then(component => component.SettingsLayout),
    children: [
      {
        path: '',
        pathMatch: 'full',
        canActivate: [permissionGuard],
        data: {
          permissions: [
            APPLICATION_PERMISSIONS.serviceCasesManageAll,
            APPLICATION_PERMISSIONS.settingsRead,
          ],
        },
        loadComponent: () => import('./settings-dashboard/settings-dashboard')
            .then(component => component.SettingsDashboard),
      },
      {
        path: 'scheduled-emails',
        canActivate: [permissionGuard],
        data: viewSettings,
        loadComponent: () => import('./scheduled-emails/scheduled-emails').then(component => component.ScheduledEmails),
      },
      {
        path: 'sections/:section',
        canActivate: [permissionGuard],
        data: viewSettings,
        loadComponent: () => import('./setting-section-edit/setting-section-edit').then(component => component.SettingSectionEdit),
      },
      {
        path: 'asset-catalog',
        canActivate: [permissionGuard],
        data: viewSettings,
        loadComponent: () => import('./asset-catalog/asset-catalog').then(component => component.AssetCatalog),
      },
      {
        path: 'changes',
        canActivate: [permissionGuard],
        data: viewSettings,
        loadComponent: () => import('./settings-change-log/settings-change-log').then(component => component.SettingsChangeLog),
      },
      {
        path: 'external-apps',
        children: [
          {
            path: '',
            pathMatch: 'full',
            canActivate: [permissionGuard],
            data: {
              permissions: [
                APPLICATION_PERMISSIONS.serviceCasesManageAll,
                APPLICATION_PERMISSIONS.settingsRead,
              ],
            },
            loadComponent: () => import('./external-apps/external-apps').then(component => component.ExternalApps),
          },
          {
            path: 'service-desk',
            canActivate: [permissionGuard],
            data: viewServiceDesk,
            loadComponent: () => import('../service-desk/service-desk-dashboard/service-desk-dashboard')
                .then(component => component.ServiceDeskDashboard),
          },
          {
            path: 'user-synchronization',
            canActivate: [permissionGuard],
            data: { ...viewSettings, section: USER_SYNCHRONIZATION_SECTION },
            loadComponent: () => import('./setting-section-edit/setting-section-edit').then(component => component.SettingSectionEdit),
          },
          {
            path: 'intune',
            canActivate: [permissionGuard],
            data: viewSettings,
            loadComponent: () => import('./intune-settings/intune-settings').then(component => component.IntuneSettings),
          },
        ],
      },
      // Earlier addresses of the pages that moved under "Külső alkalmazások".
      { path: 'service-desk', redirectTo: 'external-apps/service-desk', pathMatch: 'full' },
      { path: 'user-synchronization', redirectTo: 'external-apps/user-synchronization', pathMatch: 'full' },
    ],
  },
];
