using AssetManagement.Application.Common.Interfaces.Stores;
using AssetManagement.Application.Users;
using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Domain.Entities.Users;

namespace AssetManagement.Application.Assets.Common;

/// <summary>
/// Assigns an asset to an application user, with the status taken from the user's store:
/// headquarters (999 - Központ) means central use, any other store means store use.
/// </summary>
internal static class AssetUserAssignment
{
    /// <exception cref="ApplicationUserHasNoStoreException">The user has no (existing) store.</exception>
    /// <exception cref="Domain.Entities.Assets.Exceptions.AssetStateConflictException">The asset's status does not allow a user assignment.</exception>
    public static async Task AssignAsync(
        Asset asset,
        ApplicationUser user,
        IStoreRepository storeRepository,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(asset);
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(storeRepository);

        if (user.StoreId is not Guid storeId)
        {
            throw new ApplicationUserHasNoStoreException(user.Id);
        }

        var store = await storeRepository.GetByIdAsync(storeId, cancellationToken)
            ?? throw new ApplicationUserHasNoStoreException(user.Id);

        asset.AssignToUser(user.Id, userIsInHeadquarters: store.IsHeadquarters);
    }
}
