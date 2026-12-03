using AssetManagement.Application.Common.Interfaces.Stores;
using AssetManagement.Application.Common.Interfaces.Users;
using AssetManagement.Domain.Entities.Users;

namespace AssetManagement.Application.Users.GetApplicationUsers;

/// <summary>
/// Handles requests for retrieving the active application users.
/// </summary>
public sealed class GetApplicationUsersHandler
{
    private readonly IApplicationUserRepository _applicationUserRepository;
    private readonly IStoreRepository _storeRepository;

    /// <summary>
    /// Initializes a new instance of the
    /// <see cref="GetApplicationUsersHandler"/> class.
    /// </summary>
    /// <param name="applicationUserRepository">
    /// The application user repository.
    /// </param>
    /// <param name="storeRepository">
    /// The store repository used to resolve the store numbers of the users.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when any of the dependencies is <see langword="null"/>.
    /// </exception>
    public GetApplicationUsersHandler(
        IApplicationUserRepository applicationUserRepository,
        IStoreRepository storeRepository)
    {
        ArgumentNullException.ThrowIfNull(applicationUserRepository);
        ArgumentNullException.ThrowIfNull(storeRepository);

        _applicationUserRepository = applicationUserRepository;
        _storeRepository = storeRepository;
    }

    /// <summary>
    /// Retrieves the application users with their profile, role and store.
    /// </summary>
    /// <param name="cancellationToken">
    /// A token used to cancel the asynchronous operation.
    /// </param>
    /// <returns>
    /// A read-only list of the application users.
    /// </returns>
    public async Task<IReadOnlyList<GetApplicationUsersResponse>> HandleAsync(CancellationToken cancellationToken = default)
    {
        var users = await _applicationUserRepository.GetAllAsync(cancellationToken);

        return await MapAsync(users, cancellationToken);
    }

    /// <summary>
    /// Retrieves every application user, including the inactive ones
    /// (for example users synchronized from Entra ID without an application role).
    /// </summary>
    /// <param name="cancellationToken">
    /// A token used to cancel the asynchronous operation.
    /// </param>
    /// <returns>
    /// A read-only list of all application users.
    /// </returns>
    public async Task<IReadOnlyList<GetApplicationUsersResponse>> HandleIncludingInactiveAsync(CancellationToken cancellationToken = default)
    {
        var users = await _applicationUserRepository.GetAllIncludingInactiveAsync(cancellationToken);

        return await MapAsync(users, cancellationToken);
    }

    private async Task<IReadOnlyList<GetApplicationUsersResponse>> MapAsync(
        IReadOnlyList<ApplicationUser> users,
        CancellationToken cancellationToken)
    {
        var storeIds = users
            .Where(user => user.StoreId.HasValue)
            .Select(user => user.StoreId!.Value)
            .Distinct()
            .ToList();

        var storeNumbers = storeIds.Count == 0
            ? new Dictionary<Guid, string>()
            : (await _storeRepository.GetByIdsAsync(storeIds, cancellationToken))
                .ToDictionary(store => store.Id, store => store.StoreNumber);

        return [.. users.Select(user => Map(user, storeNumbers))];
    }

    private static GetApplicationUsersResponse Map(
        ApplicationUser applicationUser,
        IReadOnlyDictionary<Guid, string> storeNumbers)
    {
        string? storeNumber = null;

        if (applicationUser.StoreId is Guid storeId)
        {
            storeNumbers.TryGetValue(storeId, out storeNumber);
        }

        return new GetApplicationUsersResponse(
            Id: applicationUser.Id,
            DisplayName: applicationUser.DisplayName,
            Mail: applicationUser.Mail,
            Role: applicationUser.Role,
            StoreNumber: storeNumber,
            Department: applicationUser.Department,
            JobTitle: applicationUser.JobTitle,
            MobilePhone: applicationUser.MobilePhone,
            IsActive: applicationUser.IsActive,
            LastLoginAtUtc: applicationUser.LastLoginAtUtc);
    }
}
