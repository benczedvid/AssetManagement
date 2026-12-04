import { APPLICATION_PERMISSIONS } from './application-permission';
import { hasPermission } from './role-permissions';

describe('inventory role permissions', () => {
  it('lets only IT manage inventories', () => {
    expect(hasPermission('ApplicationAdministrator', APPLICATION_PERMISSIONS.inventoriesManage)).toBeTrue();
    expect(hasPermission('HotlineAgent', APPLICATION_PERMISSIONS.inventoriesManage)).toBeTrue();
    expect(hasPermission('CentralUser', APPLICATION_PERMISSIONS.inventoriesManage)).toBeFalse();
    expect(hasPermission('StoreManagement', APPLICATION_PERMISSIONS.inventoriesManage)).toBeFalse();
    expect(hasPermission('StoreAdministrator', APPLICATION_PERMISSIONS.inventoriesManage)).toBeFalse();
  });

  it('lets store roles read and count their own store', () => {
    for (const role of ['StoreManagement', 'StoreAdministrator'] as const) {
      expect(hasPermission(role, APPLICATION_PERMISSIONS.inventoriesReadOwnStore)).toBeTrue();
      expect(hasPermission(role, APPLICATION_PERMISSIONS.inventoriesCountOwnStore)).toBeTrue();
      expect(hasPermission(role, APPLICATION_PERMISSIONS.inventoriesReadAll)).toBeFalse();
    }

    expect(hasPermission('CentralUser', APPLICATION_PERMISSIONS.inventoriesReadAll)).toBeTrue();
  });
});
