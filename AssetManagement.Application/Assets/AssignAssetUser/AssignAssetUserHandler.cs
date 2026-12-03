using AssetManagement.Application.Common.Authorization;
using AssetManagement.Application.Common.Interfaces.AssetHistories;
using AssetManagement.Application.Common.Interfaces.Assets;
using AssetManagement.Application.Common.Interfaces.Users;
using AssetManagement.Application.Users;
using AssetManagement.Domain.Entities.AssetHistories;
using AssetManagement.Domain.Entities.Assets;

namespace AssetManagement.Application.Assets.AssignAssetUser;

/// <summary>
/// Assigns an asset to an application user, or removes its user assignment.
/// </summary>
/// <remarks>
/// An asset belongs to at most one user; assigning it to another user
/// replaces the previous assignment. Any application user can be selected,
/// including inactive ones. Disposed assets cannot be assigned.
///
/// The change is recorded in the asset history with the display names
/// of the previous and the new user. The employee checkout
/// (<c>AssignedEmployeeNumber</c>) is not affected.
///
/// The operation runs under the asset-level lock so that it cannot
/// interleave with disposal or package workflows of the same asset.
/// </remarks>
public sealed class AssignAssetUserHandler
{
    private const string UpdateAction = "Updated";

    private readonly IAssetRepository _assetRepository;
    private readonly IApplicationUserRepository _userRepository;
    private readonly IAssetHistoryRepository _assetHistoryRepository;
    private readonly IUserAccessScopeResolver _userAccessScopeResolver;
    private readonly ICurrentApplicationUserResolver _currentApplicationUserResolver;
    private readonly IAssetOperationExecutor _assetOperationExecutor;

    public AssignAssetUserHandler(
        IAssetRepository assetRepository,
        IApplicationUserRepository userRepository,
        IAssetHistoryRepository assetHistoryRepository,
        IUserAccessScopeResolver userAccessScopeResolver,
        ICurrentApplicationUserResolver currentApplicationUserResolver,
        IAssetOperationExecutor assetOperationExecutor)
    {
        ArgumentNullException.ThrowIfNull(assetRepository);
        ArgumentNullException.ThrowIfNull(userRepository);
        ArgumentNullException.ThrowIfNull(assetHistoryRepository);
        ArgumentNullException.ThrowIfNull(userAccessScopeResolver);
        ArgumentNullException.ThrowIfNull(currentApplicationUserResolver);
        ArgumentNullException.ThrowIfNull(assetOperationExecutor);

        _assetRepository = assetRepository;
        _userRepository = userRepository;
        _assetHistoryRepository = assetHistoryRepository;
        _userAccessScopeResolver = userAccessScopeResolver;
        _currentApplicationUserResolver = currentApplicationUserResolver;
        _assetOperationExecutor = assetOperationExecutor;
    }

    /// <exception cref="ArgumentException">The asset or user identifier is empty.</exception>
    /// <exception cref="AssetNotFoundException">The asset does not exist or is outside the user's store scope.</exception>
    /// <exception cref="ApplicationUserNotFoundException">The selected user does not exist.</exception>
    /// <exception cref="Domain.Entities.Assets.Exceptions.AssetStateConflictException">The asset has been disposed.</exception>
    public Task<AssignAssetUserResponse> HandleAsync(
        Guid assetId,
        AssignAssetUserRequest request,
        CancellationToken cancellationToken = default)
    {
        if (assetId == Guid.Empty)
        {
            throw new ArgumentException("The asset identifier cannot be empty.", nameof(assetId));
        }

        ArgumentNullException.ThrowIfNull(request);

        if (request.UserId == Guid.Empty)
        {
            throw new ArgumentException("The user identifier cannot be empty.", nameof(request));
        }

        return _assetOperationExecutor.ExecuteAsync(
            assetIds: [assetId],
            operation: token => HandleCoreAsync(assetId, request.UserId, token),
            cancellationToken: cancellationToken);
    }

    private async Task<AssignAssetUserResponse> HandleCoreAsync(
        Guid assetId,
        Guid? userId,
        CancellationToken cancellationToken)
    {
        var accessScope = await _userAccessScopeResolver.ResolveAsync(cancellationToken);

        var asset = await _assetRepository.GetForUpdateByIdAsync(assetId, cancellationToken)
            ?? throw new AssetNotFoundException(assetId);

        if (!accessScope.CanAccessAllStores && asset.AssignedStoreId != accessScope.StoreId)
        {
            throw new AssetNotFoundException(assetId);
        }

        var previousUserId = asset.AssignedUserId;

        var newUser = userId.HasValue
            ? await _userRepository.GetByIdAsync(userId.Value, cancellationToken)
                ?? throw new ApplicationUserNotFoundException(userId.Value)
            : null;

        if (previousUserId == userId)
        {
            return new AssignAssetUserResponse(asset.Id, asset.AssignedUserId, newUser?.DisplayName);
        }

        var previousUser = previousUserId.HasValue
            ? await _userRepository.GetByIdAsync(previousUserId.Value, cancellationToken)
            : null;

        if (newUser is null)
        {
            asset.UnassignFromUser();
        }
        else
        {
            asset.AssignToUser(newUser.Id);
        }

        var currentUser = await _currentApplicationUserResolver.ResolveAsync(cancellationToken);

        var history = new AssetHistory(
            assetId: asset.Id,
            action: UpdateAction,
            propertyName: nameof(Asset.AssignedUserId),
            oldValue: previousUser?.DisplayName ?? previousUserId?.ToString(),
            newValue: newUser?.DisplayName,
            changedByUserId: currentUser.Id,
            changedByUserName: currentUser.DisplayName,
            changedAtUtc: DateTime.UtcNow);

        await _assetHistoryRepository.AddRangeAsync([history], cancellationToken);

        // The asset and its history entry are saved together (shared DbContext).
        await _assetRepository.SaveChangesAsync(cancellationToken);

        return new AssignAssetUserResponse(asset.Id, asset.AssignedUserId, newUser?.DisplayName);
    }
}
