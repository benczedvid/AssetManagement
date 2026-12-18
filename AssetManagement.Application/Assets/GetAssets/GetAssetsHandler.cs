using AssetManagement.Application.Common.Authorization;
using AssetManagement.Application.Common.Interfaces.Assets;
using AssetManagement.Application.Common.Interfaces.Employees;
using AssetManagement.Application.Common.Interfaces.Stores;
using AssetManagement.Application.Common.Interfaces.Users;
using AssetManagement.Domain.Entities.Assets;

namespace AssetManagement.Application.Assets.GetAssets
{
    public sealed class GetAssetsHandler
    {
        private readonly IAssetRepository _assetRepository;
        private readonly IEmployeeRepository _employeeRepository;
        private readonly IStoreRepository _storeRepository;
        private readonly IUserAccessScopeResolver _userAccessScopeResolver;
        private readonly IApplicationUserRepository _applicationUserRepository;

        public GetAssetsHandler(
            IAssetRepository assetRepository,
            IEmployeeRepository employeeRepository,
            IStoreRepository storeRepository,
            IUserAccessScopeResolver userAccessScopeResolver,
            IApplicationUserRepository applicationUserRepository)
        {
            ArgumentNullException.ThrowIfNull(assetRepository);
            ArgumentNullException.ThrowIfNull(employeeRepository);
            ArgumentNullException.ThrowIfNull(storeRepository);
            ArgumentNullException.ThrowIfNull(userAccessScopeResolver);
            ArgumentNullException.ThrowIfNull(applicationUserRepository);

            _assetRepository = assetRepository;
            _employeeRepository = employeeRepository;
            _storeRepository = storeRepository;
            _userAccessScopeResolver = userAccessScopeResolver;
            _applicationUserRepository = applicationUserRepository;
        }

        public async Task<IReadOnlyList<GetAssetsResponse>> HandleAsync(CancellationToken cancellationToken)
        {
            var accessScope = await _userAccessScopeResolver.ResolveAsync(cancellationToken);

            IReadOnlyList<Asset> assets;

            if (accessScope.CanAccessAllStores)
            {
                assets = await _assetRepository.GetAllAsync(cancellationToken);
            }
            else
            {
                if (!accessScope.StoreId.HasValue)
                {
                    throw new InvalidOperationException("The current user does not have a valid store assignment.");
                }

                assets = await _assetRepository.GetAllByStoreIdAsync(accessScope.StoreId.Value, cancellationToken);
            }

            var employeeNumbers = assets
                .Select(asset => asset.AssignedEmployeeNumber)
                .Where(employeeNumber => !string.IsNullOrWhiteSpace(employeeNumber))
                .Select(employeeNumber => employeeNumber!)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            var employees = employeeNumbers.Length == 0
                ? []
                : await _employeeRepository.GetByEmployeeNumbersAsync(employeeNumbers, cancellationToken);

            var employeeNamesByNumber = employees
                .GroupBy(employee => employee.EmployeeNumber, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(group => group.Key, group => group.First().FullName, StringComparer.OrdinalIgnoreCase);

            var storeIds = assets
                .Select(asset => asset.AssignedStoreId)
                .Distinct()
                .ToArray();

            var stores = storeIds.Length == 0
                ? []
                : await _storeRepository.GetByIdsAsync(storeIds, cancellationToken);

            var storeNumbersById = stores
                .GroupBy(store => store.Id)
                .ToDictionary(group => group.Key, group => group.First().StoreNumber);

            // The assigned user's name is shown only to central users (global scope);
            // store-scoped users never receive it.
            var userDisplayNamesById = accessScope.CanAccessAllStores
                ? await GetUserDisplayNamesAsync(assets, cancellationToken)
                : new Dictionary<Guid, string>();

            return assets
                .OrderBy(asset => asset.AssetName)
                .Select(asset => Map(
                    asset,
                    GetAssignedEmployeeName(asset.AssignedEmployeeNumber, employeeNamesByNumber),
                    GetStoreNumber(asset.AssignedStoreId, storeNumbersById),
                    GetAssignedUserDisplayName(asset.AssignedUserId, userDisplayNamesById),
                    // The inventory number is internal to IT and the headquarters; stores never receive it.
                    includeInventoryNumber: accessScope.CanAccessAllStores))
                .ToArray();
        }

        private async Task<IReadOnlyDictionary<Guid, string>> GetUserDisplayNamesAsync(
            IReadOnlyList<Asset> assets,
            CancellationToken cancellationToken)
        {
            if (!assets.Any(asset => asset.AssignedUserId.HasValue))
            {
                return new Dictionary<Guid, string>();
            }

            // Inactive users are included: an asset can stay assigned to a user who lost their role.
            var users = await _applicationUserRepository.GetAllIncludingInactiveAsync(cancellationToken);

            return users
                .GroupBy(user => user.Id)
                .ToDictionary(group => group.Key, group => group.First().DisplayName);
        }

        private static string? GetAssignedUserDisplayName(Guid? userId, IReadOnlyDictionary<Guid, string> userDisplayNamesById)
        {
            if (!userId.HasValue)
            {
                return null;
            }

            return userDisplayNamesById.TryGetValue(userId.Value, out var displayName)
                ? displayName
                : null;
        }

        private static string? GetAssignedEmployeeName(string? employeeNumber, IReadOnlyDictionary<string, string> employeeNamesByNumber)
        {
            if (string.IsNullOrWhiteSpace(employeeNumber))
            {
                return null;
            }

            return employeeNamesByNumber.TryGetValue(
                employeeNumber,
                out var employeeName)
                    ? employeeName
                    : null;
        }

        private static string GetStoreNumber(Guid storeId, IReadOnlyDictionary<Guid, string> storeNumberById)
        {
            return storeNumberById.TryGetValue(
                storeId,
                out var storeNumber)
                    ? storeNumber
                    : "Unknown store";
        }

        private static GetAssetsResponse Map(
            Asset asset,
            string? assignedEmployeeName,
            string assignedStoreNumber,
            string? assignedUserDisplayName,
            bool includeInventoryNumber)
        {
            return new GetAssetsResponse(
                AssetId: asset.Id,
                InventoryNumber: includeInventoryNumber ? asset.InventoryNumber : null,
                AssetName: asset.AssetName,
                AssetType: asset.AssetType,
                AssetStatus: asset.AssetStatus,
                Manufacturer: asset.Manufacturer,
                Model: asset.Model,
                SerialNumber: asset.SerialNumber,
                MacAddress: asset.MacAddress,
                WifiMacAddress: asset.WiFiMacAddress,
                Imei: asset.Imei,
                OperatingSystem: asset.OperatingSystem,
                OperatingSystemVersion: asset.OperatingSystemVersion,
                AssignedStoreId: asset.AssignedStoreId,
                AssignedStoreNumber: assignedStoreNumber,
                AssignedUserId: asset.AssignedUserId,
                AssignedUserDisplayName: assignedUserDisplayName,
                AssignedEmployeeName: assignedEmployeeName,
                CreatedAtUtc: asset.CreatedAtUtc,
                AssignedVendorId: asset.AssignedVendorId,
                AssignedVendorName: asset.AssignedVendor?.Name,
                RfidTagId: asset.RfidTagId,
                WarrantyEndDate: asset.WarrantyEndDate,
                LastCheckInTime: asset.LastCheckInTime);
        }
    }
}