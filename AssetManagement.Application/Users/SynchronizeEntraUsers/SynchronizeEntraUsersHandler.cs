using AssetManagement.Application.Common.Interfaces.Employees;
using AssetManagement.Application.Common.Interfaces.Stores;
using AssetManagement.Application.Common.Interfaces.Users;
using AssetManagement.Application.Common.Models;
using AssetManagement.Domain.Entities.Stores;
using AssetManagement.Domain.Entities.Users;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AssetManagement.Application.Users.SynchronizeEntraUsers;

/// <summary>
/// Synchronizes the <see cref="ApplicationUser"/> table with the users of Microsoft Entra ID.
/// </summary>
/// <remarks>
/// - Profile changes are read with Graph delta queries: the first run reads every user, later runs only the changes.
///   The delta link is saved in the same transaction as the user changes.
/// - The role comes from the app role assignments of the API application (direct or through a group).
///   Exactly one AssetManagement role is supported, the same as at login.
/// - Store-scoped roles get their store from the employee number: Entra employeeId → Employee → Store.
/// - Central roles (administrator, central user, hotline) get the headquarters store (999).
/// - A user is active when the Entra account is enabled, the user has a valid role,
///   and a store-scoped user has a store.
/// - Users that do not exist yet are created (members by default; anyone who has a role assignment).
/// - Users deleted from Entra ID are deactivated.
/// </remarks>
public sealed class SynchronizeEntraUsersHandler
{
    private const int DisplayNameMaxLength = 200;

    private readonly IEntraUserDirectory _directory;
    private readonly IEntraAppRoleAssignmentReader _roleAssignmentReader;
    private readonly IEntraUserProfileService _profileService;
    private readonly IApplicationUserRepository _userRepository;
    private readonly IEntraUserSyncStateRepository _syncStateRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IStoreRepository _storeRepository;
    private readonly TimeProvider _timeProvider;
    private readonly SynchronizeEntraUsersOptions _options;
    private readonly ILogger<SynchronizeEntraUsersHandler> _logger;

    public SynchronizeEntraUsersHandler(
        IEntraUserDirectory directory,
        IEntraAppRoleAssignmentReader roleAssignmentReader,
        IEntraUserProfileService profileService,
        IApplicationUserRepository userRepository,
        IEntraUserSyncStateRepository syncStateRepository,
        IEmployeeRepository employeeRepository,
        IStoreRepository storeRepository,
        TimeProvider timeProvider,
        IOptionsMonitor<SynchronizeEntraUsersOptions> options,
        ILogger<SynchronizeEntraUsersHandler> logger)
    {
        ArgumentNullException.ThrowIfNull(directory);
        ArgumentNullException.ThrowIfNull(roleAssignmentReader);
        ArgumentNullException.ThrowIfNull(profileService);
        ArgumentNullException.ThrowIfNull(userRepository);
        ArgumentNullException.ThrowIfNull(syncStateRepository);
        ArgumentNullException.ThrowIfNull(employeeRepository);
        ArgumentNullException.ThrowIfNull(storeRepository);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);

        _directory = directory;
        _roleAssignmentReader = roleAssignmentReader;
        _profileService = profileService;
        _userRepository = userRepository;
        _syncStateRepository = syncStateRepository;
        _employeeRepository = employeeRepository;
        _storeRepository = storeRepository;
        _timeProvider = timeProvider;
        _options = options.CurrentValue;
        _logger = logger;
    }

    public async Task<SynchronizeEntraUsersResult> HandleAsync(CancellationToken cancellationToken = default)
    {
        var tenantId = _directory.TenantId;

        if (tenantId == Guid.Empty)
        {
            throw new InvalidOperationException("The Entra tenant identifier of the user directory is not configured (MicrosoftGraphEmail:TenantId must be a GUID).");
        }

        var syncState = await _syncStateRepository.GetUsersStateAsync(cancellationToken);

        if (syncState is null)
        {
            syncState = EntraUserSyncState.CreateForUsers();
            await _syncStateRepository.AddAsync(syncState, cancellationToken);
        }

        var changeSet = await GetChangesAsync(syncState, cancellationToken);
        var roleValues = await _roleAssignmentReader.GetUserRoleValuesAsync(cancellationToken);
        var users = await _userRepository.GetAllByEntraTenantAsync(tenantId, cancellationToken);

        var changes = new Dictionary<Guid, EntraUserChange>();

        foreach (var change in changeSet.Changes)
        {
            changes[change.EntraObjectId] = change;
        }

        var run = new SynchronizationRun(this, tenantId, roleValues);

        // Users whose profile changed, whose role assignment differs from the stored role,
        // and users with a role assignment who are not in the database yet.
        var candidateIds = new HashSet<Guid>(changes.Keys);

        foreach (var (entraObjectId, user) in users)
        {
            if (run.ResolveRole(entraObjectId, logWarnings: false) != user.Role)
            {
                candidateIds.Add(entraObjectId);
            }
        }

        foreach (var entraObjectId in roleValues.Keys)
        {
            if (!users.ContainsKey(entraObjectId))
            {
                candidateIds.Add(entraObjectId);
            }
        }

        foreach (var entraObjectId in candidateIds)
        {
            users.TryGetValue(entraObjectId, out var user);
            changes.TryGetValue(entraObjectId, out var change);

            await run.ApplyAsync(entraObjectId, user, change, cancellationToken);
        }

        syncState.RegisterSynchronization(
            changeSet.DeltaLink,
            changeSet.IsFullSynchronization,
            _timeProvider.GetUtcNow().UtcDateTime);

        await _userRepository.SaveChangesAsync(cancellationToken);

        var result = new SynchronizeEntraUsersResult(
            WasFullSynchronization: changeSet.IsFullSynchronization,
            ReceivedChanges: changeSet.Changes.Count,
            Created: run.Created,
            Updated: run.Updated,
            Activated: run.Activated,
            Deactivated: run.Deactivated,
            Skipped: run.Skipped);

        _logger.LogInformation(
            "Entra user synchronization finished. Full: {Full}, changes: {Changes}, created: {Created}, updated: {Updated}, activated: {Activated}, deactivated: {Deactivated}, skipped: {Skipped}.",
            result.WasFullSynchronization,
            result.ReceivedChanges,
            result.Created,
            result.Updated,
            result.Activated,
            result.Deactivated,
            result.Skipped);

        return result;
    }

    private async Task<EntraUserChangeSet> GetChangesAsync(
        EntraUserSyncState syncState,
        CancellationToken cancellationToken)
    {
        try
        {
            return await _directory.GetUserChangesAsync(syncState.DeltaLink, cancellationToken);
        }
        catch (EntraUserDeltaLinkExpiredException) when (syncState.DeltaLink is not null)
        {
            _logger.LogWarning("The Entra user delta link has expired. Starting a full synchronization.");

            syncState.ResetDeltaLink();

            return await _directory.GetUserChangesAsync(null, cancellationToken);
        }
    }

    private static bool IsStoreScopedRole(ApplicationRole role)
    {
        return role == ApplicationRole.StoreManagement || role == ApplicationRole.StoreAdministrator;
    }

    private static string Truncate(string value, int maxLength)
    {
        return value.Length <= maxLength ? value : value[..maxLength].TrimEnd();
    }

    /// <summary>
    /// State of one synchronization run: counters and the store lookup cache.
    /// </summary>
    private sealed class SynchronizationRun
    {
        private readonly SynchronizeEntraUsersHandler _handler;
        private readonly Guid _tenantId;
        private readonly IReadOnlyDictionary<Guid, IReadOnlySet<string>> _roleValues;
        private readonly Dictionary<string, Guid?> _storeIdsByEmployeeNumber = new(StringComparer.OrdinalIgnoreCase);
        private Guid? _headquartersStoreId;
        private bool _headquartersStoreResolved;

        public SynchronizationRun(
            SynchronizeEntraUsersHandler handler,
            Guid tenantId,
            IReadOnlyDictionary<Guid, IReadOnlySet<string>> roleValues)
        {
            _handler = handler;
            _tenantId = tenantId;
            _roleValues = roleValues;
        }

        public int Created { get; private set; }
        public int Updated { get; private set; }
        public int Activated { get; private set; }
        public int Deactivated { get; private set; }
        public int Skipped { get; private set; }

        private ILogger Logger => _handler._logger;

        public ApplicationRole ResolveRole(Guid entraObjectId, bool logWarnings)
        {
            if (!_roleValues.TryGetValue(entraObjectId, out var values))
            {
                return ApplicationRole.Unknown;
            }

            var roles = new HashSet<ApplicationRole>();

            foreach (var value in values)
            {
                if (Enum.TryParse<ApplicationRole>(value, ignoreCase: true, out var role) &&
                    Enum.IsDefined(role) &&
                    role != ApplicationRole.Unknown &&
                    !int.TryParse(value, out _))
                {
                    roles.Add(role);
                }
            }

            if (roles.Count == 1)
            {
                return roles.Single();
            }

            if (roles.Count > 1 && logWarnings)
            {
                Logger.LogWarning(
                    "Entra user {EntraObjectId} has multiple AssetManagement roles ({Roles}). Only one role is supported; the user gets no role.",
                    entraObjectId,
                    string.Join(", ", roles));
            }

            return ApplicationRole.Unknown;
        }

        public async Task ApplyAsync(
            Guid entraObjectId,
            ApplicationUser? user,
            EntraUserChange? change,
            CancellationToken cancellationToken)
        {
            var role = ResolveRole(entraObjectId, logWarnings: true);

            if (change is { IsRemoved: true })
            {
                Deactivate(user);
                return;
            }

            var profile = change?.Profile;
            var isMember = change?.IsMember ?? true;

            // A role change of a user whose profile did not change: the current profile
            // is needed for the account state and the employee number.
            profile ??= await _handler._profileService.GetByObjectIdAsync(entraObjectId, cancellationToken);

            if (profile is null)
            {
                Deactivate(user);
                return;
            }

            if (string.IsNullOrWhiteSpace(profile.DisplayName))
            {
                Logger.LogWarning("Entra user {EntraObjectId} has no display name and was skipped.", entraObjectId);
                Skipped++;
                return;
            }

            var displayName = Truncate(profile.DisplayName.Trim(), DisplayNameMaxLength);
            var hasRole = role != ApplicationRole.Unknown;

            Guid? storeId = IsStoreScopedRole(role)
                ? await ResolveStoreIdAsync(entraObjectId, profile.EmployeeNumber, cancellationToken)
                : ApplicationUser.IsCentralRole(role)
                    ? await ResolveHeadquartersStoreIdAsync(cancellationToken)
                    : null;

            var isActive =
                profile.IsAccountEnabled &&
                hasRole &&
                (!IsStoreScopedRole(role) || storeId.HasValue);

            if (user is null)
            {
                var isWanted = hasRole ||
                               (profile.IsAccountEnabled && (isMember || _handler._options.IncludeGuestUsers));

                if (!isWanted)
                {
                    Skipped++;
                    return;
                }

                var newUser = ApplicationUser.CreateFromEntra(
                    entraObjectId: entraObjectId,
                    entraTenantId: _tenantId,
                    firstName: profile.FirstName,
                    lastName: profile.LastName,
                    displayName: displayName,
                    role: role,
                    isActive: isActive,
                    mail: profile.Mail,
                    department: profile.Department,
                    jobTitle: profile.JobTitle,
                    mobilePhone: profile.MobilePhone,
                    storeId: storeId);

                await _handler._userRepository.AddAsync(newUser, cancellationToken);
                Created++;
                return;
            }

            var wasActive = user.IsActive;

            user.SynchronizeProfile(
                firstName: profile.FirstName,
                lastName: profile.LastName,
                displayName: displayName,
                mail: profile.Mail,
                department: profile.Department,
                jobTitle: profile.JobTitle,
                mobilePhone: profile.MobilePhone);

            user.SynchronizeAccess(role, isActive);

            if (storeId.HasValue)
            {
                user.AssignStore(storeId.Value);
            }

            if (wasActive && !isActive)
            {
                Deactivated++;
            }
            else if (!wasActive && isActive)
            {
                Activated++;
            }
            else
            {
                Updated++;
            }
        }

        private void Deactivate(ApplicationUser? user)
        {
            if (user is null || !user.IsActive)
            {
                Skipped++;
                return;
            }

            user.SynchronizeAccess(user.Role, isActive: false);
            Deactivated++;
        }

        private async Task<Guid?> ResolveHeadquartersStoreIdAsync(CancellationToken cancellationToken)
        {
            if (!_headquartersStoreResolved)
            {
                var headquarters = await _handler._storeRepository.GetByStoreNumberAsync(
                    Store.HeadquartersStoreNumber,
                    cancellationToken);

                if (headquarters is null)
                {
                    Logger.LogWarning(
                        "No headquarters store was found for store number {StoreNumber}; central users get no store.",
                        Store.HeadquartersStoreNumber);
                }

                _headquartersStoreId = headquarters?.Id;
                _headquartersStoreResolved = true;
            }

            return _headquartersStoreId;
        }

        private async Task<Guid?> ResolveStoreIdAsync(
            Guid entraObjectId,
            string? employeeNumber,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(employeeNumber))
            {
                Logger.LogWarning(
                    "Store-scoped Entra user {EntraObjectId} has no employee number; the user stays inactive.",
                    entraObjectId);

                return null;
            }

            employeeNumber = employeeNumber.Trim();

            if (_storeIdsByEmployeeNumber.TryGetValue(employeeNumber, out var cached))
            {
                return cached;
            }

            Guid? storeId = null;

            var employee = await _handler._employeeRepository.GetByEmployeeNumberAsync(employeeNumber, cancellationToken);

            if (employee is null || string.IsNullOrWhiteSpace(employee.StoreNumber))
            {
                Logger.LogWarning(
                    "No employee with a store was found for employee number {EmployeeNumber} (Entra user {EntraObjectId}); the user stays inactive.",
                    employeeNumber,
                    entraObjectId);
            }
            else
            {
                var store = await _handler._storeRepository.GetByStoreNumberAsync(employee.StoreNumber.Trim(), cancellationToken);

                if (store is null)
                {
                    Logger.LogWarning(
                        "No store was found for store number {StoreNumber} (Entra user {EntraObjectId}); the user stays inactive.",
                        employee.StoreNumber,
                        entraObjectId);
                }

                storeId = store?.Id;
            }

            _storeIdsByEmployeeNumber[employeeNumber] = storeId;

            return storeId;
        }
    }
}
