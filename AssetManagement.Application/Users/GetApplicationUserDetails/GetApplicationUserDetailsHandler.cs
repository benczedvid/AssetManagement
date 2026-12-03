using AssetManagement.Application.Common.Interfaces.Assets;
using AssetManagement.Application.Common.Interfaces.Stores;
using AssetManagement.Application.Common.Interfaces.Users;

namespace AssetManagement.Application.Users.GetApplicationUserDetails;

/// <summary>
/// Retrieves an application user (active or inactive) with the assets assigned to the user.
/// </summary>
public sealed class GetApplicationUserDetailsHandler
{
    private readonly IApplicationUserRepository _userRepository;
    private readonly IAssetRepository _assetRepository;
    private readonly IStoreRepository _storeRepository;

    public GetApplicationUserDetailsHandler(
        IApplicationUserRepository userRepository,
        IAssetRepository assetRepository,
        IStoreRepository storeRepository)
    {
        ArgumentNullException.ThrowIfNull(userRepository);
        ArgumentNullException.ThrowIfNull(assetRepository);
        ArgumentNullException.ThrowIfNull(storeRepository);

        _userRepository = userRepository;
        _assetRepository = assetRepository;
        _storeRepository = storeRepository;
    }

    /// <exception cref="ArgumentException">The user identifier is empty.</exception>
    /// <exception cref="ApplicationUserNotFoundException">The user does not exist.</exception>
    public async Task<GetApplicationUserDetailsResponse> HandleAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("The user identifier cannot be empty.", nameof(userId));
        }

        var user = await _userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw new ApplicationUserNotFoundException(userId);

        var assets = await _assetRepository.GetByAssignedUserIdAsync(user.Id, cancellationToken);

        var storeIds = assets
            .Select(asset => asset.AssignedStoreId)
            .Append(user.StoreId ?? Guid.Empty)
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToList();

        var stores = storeIds.Count == 0
            ? new Dictionary<Guid, (string Number, string Name)>()
            : (await _storeRepository.GetByIdsAsync(storeIds, cancellationToken))
                .ToDictionary(store => store.Id, store => (Number: store.StoreNumber, store.Name));

        (string Number, string Name)? userStore = user.StoreId is Guid userStoreId && stores.TryGetValue(userStoreId, out var found)
            ? found
            : null;

        var assetResponses = assets
            .OrderBy(asset => asset.AssetName, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(asset => asset.InventoryNumber)
            .Select(asset =>
            {
                var hasStore = stores.TryGetValue(asset.AssignedStoreId, out var store);

                return new ApplicationUserAssetResponse(
                    AssetId: asset.Id,
                    InventoryNumber: asset.InventoryNumber,
                    AssetName: asset.AssetName,
                    AssetType: asset.AssetType,
                    AssetStatus: asset.AssetStatus,
                    Manufacturer: asset.Manufacturer,
                    Model: asset.Model,
                    SerialNumber: asset.SerialNumber,
                    StoreNumber: hasStore ? store.Number : null,
                    StoreName: hasStore ? store.Name : null,
                    MacAddress: asset.MacAddress,
                    WiFiMacAddress: asset.WiFiMacAddress);
            })
            .ToList();

        return new GetApplicationUserDetailsResponse(
            Id: user.Id,
            DisplayName: user.DisplayName,
            FirstName: user.FirstName,
            LastName: user.LastName,
            Mail: user.Mail,
            Role: user.Role,
            StoreNumber: userStore?.Number,
            StoreName: userStore?.Name,
            Department: user.Department,
            JobTitle: user.JobTitle,
            MobilePhone: user.MobilePhone,
            IsActive: user.IsActive,
            LastLoginAtUtc: user.LastLoginAtUtc,
            Assets: assetResponses);
    }
}
