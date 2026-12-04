using AssetManagement.Application.Common.Authorization;
using AssetManagement.Application.Inventories.Exceptions;
using AssetManagement.Domain.Entities.Inventories;
using AssetManagement.Domain.Entities.Users;

namespace AssetManagement.Application.Inventories;

/// <summary>
/// Authorization rules of the inventory module.
/// </summary>
/// <remarks>
/// Only IT (application administrators and hotline agents) can start, approve,
/// send back and cancel inventories, and only IT counts an IT inventory.
/// A store inventory can also be counted by the store management and store
/// administrators of its store.
/// </remarks>
public static class InventoryAuthorization
{
    public static bool CanManage(ApplicationUser currentUser)
    {
        ArgumentNullException.ThrowIfNull(currentUser);

        return currentUser.IsActive && HasPermission(currentUser, ApplicationPermissions.InventoriesManage);
    }

    public static bool CanCount(ApplicationUser currentUser, Inventory inventory)
    {
        ArgumentNullException.ThrowIfNull(currentUser);
        ArgumentNullException.ThrowIfNull(inventory);

        if (CanManage(currentUser))
        {
            return true;
        }

        return currentUser.IsActive
            && inventory.Type == InventoryType.Store
            && HasPermission(currentUser, ApplicationPermissions.InventoriesCountOwnStore)
            && currentUser.StoreId == inventory.StoreId;
    }

    public static bool CanRead(ApplicationUser currentUser, Guid storeId)
    {
        ArgumentNullException.ThrowIfNull(currentUser);

        if (!currentUser.IsActive)
        {
            return false;
        }

        if (HasPermission(currentUser, ApplicationPermissions.InventoriesReadAll))
        {
            return true;
        }

        return HasPermission(currentUser, ApplicationPermissions.InventoriesReadOwnStore)
            && currentUser.StoreId == storeId;
    }

    public static void EnsureCanManage(ApplicationUser currentUser)
    {
        if (!CanManage(currentUser))
        {
            throw new InventoryAccessDeniedException("Only IT can start, approve, send back or cancel an inventory.");
        }
    }

    public static void EnsureCanCount(ApplicationUser currentUser, Inventory inventory)
    {
        if (!CanCount(currentUser, inventory))
        {
            throw new InventoryAccessDeniedException("The current user cannot count this inventory.");
        }
    }

    public static void EnsureCanRead(ApplicationUser currentUser, Guid storeId)
    {
        if (!CanRead(currentUser, storeId))
        {
            throw new InventoryAccessDeniedException("The current user cannot view the inventories of this store.");
        }
    }

    /// <summary>
    /// Returns the store the current user is limited to, or null when the user can read every store.
    /// </summary>
    public static Guid? ResolveReadScope(ApplicationUser currentUser)
    {
        ArgumentNullException.ThrowIfNull(currentUser);

        if (!currentUser.IsActive)
        {
            throw new InventoryAccessDeniedException("The current user is inactive.");
        }

        if (HasPermission(currentUser, ApplicationPermissions.InventoriesReadAll))
        {
            return null;
        }

        if (HasPermission(currentUser, ApplicationPermissions.InventoriesReadOwnStore)
            && currentUser.StoreId is { } storeId && storeId != Guid.Empty)
        {
            return storeId;
        }

        throw new InventoryAccessDeniedException("The current user cannot view inventories.");
    }

    private static bool HasPermission(ApplicationUser currentUser, string permission)
    {
        return RolePermissions.HasPermission(currentUser.Role.ToString(), permission);
    }
}
