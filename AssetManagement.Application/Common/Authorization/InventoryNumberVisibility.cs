using AssetManagement.Domain.Entities.Inventories;
using AssetManagement.Domain.Entities.Users;

namespace AssetManagement.Application.Common.Authorization;

/// <summary>
/// Who may see the inventory number (leltári szám) of an asset.
/// </summary>
/// <remarks>
/// The inventory number is internal to IT and the headquarters: store-scoped users
/// (store management, store administrators) never receive it from the API.
/// In the inventory module it is shown only on IT inventories (IT leltár),
/// never on store inventories (áruházi leltár), whoever views them.
/// </remarks>
public static class InventoryNumberVisibility
{
    /// <summary>
    /// True when the role may see inventory numbers: the central (all-store) roles.
    /// </summary>
    public static bool IsVisibleTo(ApplicationRole role)
    {
        return role is ApplicationRole.ApplicationAdministrator
            or ApplicationRole.CentralUser
            or ApplicationRole.HotlineAgent;
    }

    /// <summary>
    /// True when the inventory numbers of the inventory's items may be returned to the user:
    /// the inventory is an IT inventory and the user has a central role.
    /// </summary>
    public static bool IsVisibleOnInventory(ApplicationUser currentUser, Inventory inventory)
    {
        ArgumentNullException.ThrowIfNull(currentUser);
        ArgumentNullException.ThrowIfNull(inventory);

        return inventory.Type == InventoryType.It && IsVisibleTo(currentUser.Role);
    }
}
