import { APPLICATION_PERMISSIONS, ApplicationPermission } from './application-permission';

import { ApplicationRole} from '../data-access/models/application-role';

const ROLE_PERMISSIONS:
  Readonly<Record<ApplicationRole, readonly ApplicationPermission[]>> = {
    Unknown: [],

    ApplicationAdministrator: [
      APPLICATION_PERMISSIONS.dashboardReadAll,
      APPLICATION_PERMISSIONS.assetsReadAll,
      APPLICATION_PERMISSIONS.employeesReadAll,
      APPLICATION_PERMISSIONS.assetsManage,
      APPLICATION_PERMISSIONS.storesManage,
      APPLICATION_PERMISSIONS.usersManage,
      APPLICATION_PERMISSIONS.serviceCasesManageAll,
      APPLICATION_PERMISSIONS.serviceCasesReadAll,
      APPLICATION_PERMISSIONS.serviceCasesClose,
      APPLICATION_PERMISSIONS.packagesManageAll,
      APPLICATION_PERMISSIONS.packagesReadAll,
      APPLICATION_PERMISSIONS.inventoriesManage,
      APPLICATION_PERMISSIONS.inventoriesReadAll,
      APPLICATION_PERMISSIONS.settingsRead,
      APPLICATION_PERMISSIONS.settingsManage,
      APPLICATION_PERMISSIONS.assetCatalogManage
    ],

    CentralUser: [
      APPLICATION_PERMISSIONS.dashboardReadAll,
      APPLICATION_PERMISSIONS.assetsReadAll,
      APPLICATION_PERMISSIONS.serviceCasesReadAll,
      APPLICATION_PERMISSIONS.packagesReadAll,
      APPLICATION_PERMISSIONS.inventoriesReadAll
    ],

    StoreManagement: [
      APPLICATION_PERMISSIONS.dashboardReadOwnStore,
      APPLICATION_PERMISSIONS.assetsReadOwnStore,
      APPLICATION_PERMISSIONS.serviceCasesManageOwnStore,
      APPLICATION_PERMISSIONS.serviceCasesReadOwnStore,
      APPLICATION_PERMISSIONS.packagesReadOwnStore,
      APPLICATION_PERMISSIONS.packagesManageOwnStore,
      APPLICATION_PERMISSIONS.inventoriesReadOwnStore,
      APPLICATION_PERMISSIONS.inventoriesCountOwnStore
    ],

    StoreAdministrator: [
      APPLICATION_PERMISSIONS.dashboardReadOwnStore,
      APPLICATION_PERMISSIONS.assetsReadOwnStore,
      APPLICATION_PERMISSIONS.serviceCasesReadOwnStore,
      APPLICATION_PERMISSIONS.serviceCasesManageOwnStore,
      APPLICATION_PERMISSIONS.packagesReadOwnStore,
      APPLICATION_PERMISSIONS.packagesManageOwnStore,
      APPLICATION_PERMISSIONS.inventoriesReadOwnStore,
      APPLICATION_PERMISSIONS.inventoriesCountOwnStore
    ],
    HotlineAgent: [
      APPLICATION_PERMISSIONS.dashboardReadAll,
      APPLICATION_PERMISSIONS.assetsReadAll,
      APPLICATION_PERMISSIONS.assetsManage,
      APPLICATION_PERMISSIONS.serviceCasesManageAll,
      APPLICATION_PERMISSIONS.serviceCasesReadAll,
      APPLICATION_PERMISSIONS.packagesManageAll,
      APPLICATION_PERMISSIONS.packagesReadAll,
      APPLICATION_PERMISSIONS.inventoriesManage,
      APPLICATION_PERMISSIONS.inventoriesReadAll,
      APPLICATION_PERMISSIONS.settingsRead
    ]
  };

export function getRolePermissions(role: ApplicationRole): readonly ApplicationPermission[] {
  return ROLE_PERMISSIONS[role];
}

export function hasPermission(role: ApplicationRole, permission: ApplicationPermission): boolean {
  return ROLE_PERMISSIONS[role].includes(permission);
}

export function hasAnyPermission(role: ApplicationRole, permissions: readonly ApplicationPermission[]): boolean {
  return permissions.some(permission => hasPermission(role, permission)
  );
}