using AssetManagement.Application.Common.Interfaces.Users;
using AssetManagement.Application.Common.Models;
using Microsoft.Graph;
using Microsoft.Graph.Models;
using Microsoft.Graph.Models.ODataErrors;
using Microsoft.Kiota.Abstractions;

namespace AssetManagement.Infrastructure.Identity.UserSynchronization;

/// <summary>
/// Reads user changes with the Microsoft Graph <c>users/delta</c> query.
/// </summary>
/// <remarks>
/// A full round (no delta link) returns every selected property of every user.
/// An incremental round only guarantees the changed properties, so changed users
/// are read again with <c>GET users/{id}</c> to get their full profile.
/// Requires the <c>User.Read.All</c> application permission.
/// </remarks>
public sealed class MicrosoftGraphEntraUserDirectory : IEntraUserDirectory
{
    internal static readonly string[] SelectedProperties =
    [
        "id",
        "employeeId",
        "givenName",
        "surname",
        "displayName",
        "mail",
        "department",
        "jobTitle",
        "mobilePhone",
        "accountEnabled",
        "userType"
    ];

    private readonly GraphServiceClient _graphServiceClient;

    public MicrosoftGraphEntraUserDirectory(GraphServiceClient graphServiceClient, Guid tenantId)
    {
        ArgumentNullException.ThrowIfNull(graphServiceClient);

        _graphServiceClient = graphServiceClient;
        TenantId = tenantId;
    }

    public Guid TenantId { get; }

    public async Task<EntraUserChangeSet> GetUserChangesAsync(
        string? deltaLink,
        CancellationToken cancellationToken = default)
    {
        var isFullSynchronization = string.IsNullOrWhiteSpace(deltaLink);
        var usersById = new Dictionary<Guid, User>();
        string? nextDeltaLink = null;

        try
        {
            var page = isFullSynchronization
                ? await _graphServiceClient.Users.Delta.GetAsDeltaGetResponseAsync(
                    configuration => configuration.QueryParameters.Select = SelectedProperties,
                    cancellationToken)
                : await _graphServiceClient.Users.Delta
                    .WithUrl(deltaLink!)
                    .GetAsDeltaGetResponseAsync(cancellationToken: cancellationToken);

            while (page is not null)
            {
                foreach (var user in page.Value ?? [])
                {
                    if (Guid.TryParse(user.Id, out var entraObjectId))
                    {
                        // A user can appear more than once; the last occurrence wins.
                        usersById[entraObjectId] = user;
                    }
                }

                if (!string.IsNullOrWhiteSpace(page.OdataNextLink))
                {
                    page = await _graphServiceClient.Users.Delta
                        .WithUrl(page.OdataNextLink)
                        .GetAsDeltaGetResponseAsync(cancellationToken: cancellationToken);

                    continue;
                }

                nextDeltaLink = page.OdataDeltaLink;
                break;
            }
        }
        catch (ApiException exception) when (!isFullSynchronization && exception.ResponseStatusCode == 410)
        {
            throw new EntraUserDeltaLinkExpiredException(exception);
        }

        if (string.IsNullOrWhiteSpace(nextDeltaLink))
        {
            throw new InvalidOperationException("Microsoft Graph did not return a delta link for the user delta query.");
        }

        var changes = new List<EntraUserChange>(usersById.Count);

        foreach (var (entraObjectId, deltaUser) in usersById)
        {
            if (IsRemoved(deltaUser))
            {
                changes.Add(new EntraUserChange(entraObjectId, IsRemoved: true, IsMember: false, Profile: null));
                continue;
            }

            var user = isFullSynchronization
                ? deltaUser
                : await GetUserAsync(entraObjectId, cancellationToken);

            changes.Add(user is null
                ? new EntraUserChange(entraObjectId, IsRemoved: true, IsMember: false, Profile: null)
                : Map(entraObjectId, user));
        }

        return new EntraUserChangeSet(changes, nextDeltaLink, isFullSynchronization);
    }

    private async Task<User?> GetUserAsync(Guid entraObjectId, CancellationToken cancellationToken)
    {
        try
        {
            return await _graphServiceClient.Users[entraObjectId.ToString()].GetAsync(
                configuration => configuration.QueryParameters.Select = SelectedProperties,
                cancellationToken);
        }
        catch (ApiException exception) when (exception.ResponseStatusCode == 404)
        {
            return null;
        }
    }

    private static bool IsRemoved(User user)
    {
        return user.AdditionalData is not null && user.AdditionalData.ContainsKey("@removed");
    }

    private static EntraUserChange Map(Guid entraObjectId, User user)
    {
        var profile = new EntraUserProfile(
            EntraObjectId: entraObjectId,
            EmployeeNumber: NormalizeOptional(user.EmployeeId),
            FirstName: NormalizeOptional(user.GivenName),
            LastName: NormalizeOptional(user.Surname),
            DisplayName: user.DisplayName?.Trim() ?? string.Empty,
            Mail: NormalizeOptional(user.Mail),
            Department: NormalizeOptional(user.Department),
            JobTitle: NormalizeOptional(user.JobTitle),
            MobilePhone: NormalizeOptional(user.MobilePhone),
            IsAccountEnabled: user.AccountEnabled ?? false);

        var isMember = !string.Equals(user.UserType, "Guest", StringComparison.OrdinalIgnoreCase);

        return new EntraUserChange(entraObjectId, IsRemoved: false, IsMember: isMember, Profile: profile);
    }

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
