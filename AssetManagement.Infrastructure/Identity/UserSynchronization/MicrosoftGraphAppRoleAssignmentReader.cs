using AssetManagement.Application.Common.Interfaces.Users;
using Microsoft.Graph;
using Microsoft.Graph.Models;
using Microsoft.Kiota.Abstractions;

namespace AssetManagement.Infrastructure.Identity.UserSynchronization;

/// <summary>
/// Reads the app role assignments of the API application's service principal.
/// </summary>
/// <remarks>
/// Group assignments are expanded to the group's transitive user members.
/// Requires the <c>Application.Read.All</c> application permission, and
/// <c>GroupMember.Read.All</c> when roles are assigned to groups.
/// </remarks>
public sealed class MicrosoftGraphAppRoleAssignmentReader : IEntraAppRoleAssignmentReader
{
    private readonly GraphServiceClient _graphServiceClient;
    private readonly string _applicationClientId;

    public MicrosoftGraphAppRoleAssignmentReader(GraphServiceClient graphServiceClient, string applicationClientId)
    {
        ArgumentNullException.ThrowIfNull(graphServiceClient);

        _graphServiceClient = graphServiceClient;
        _applicationClientId = applicationClientId;
    }

    public async Task<IReadOnlyDictionary<Guid, IReadOnlySet<string>>> GetUserRoleValuesAsync(
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_applicationClientId))
        {
            throw new InvalidOperationException(
                "The client ID of the API application is not configured (EntraUserSynchronization:ApplicationClientId or AzureAd:ClientId).");
        }

        ServicePrincipal? servicePrincipal;

        try
        {
            servicePrincipal = await _graphServiceClient
                .ServicePrincipalsWithAppId(_applicationClientId)
                .GetAsync(
                    configuration => configuration.QueryParameters.Select = ["id", "appRoles"],
                    cancellationToken);
        }
        catch (ApiException exception) when (exception.ResponseStatusCode == 404)
        {
            servicePrincipal = null;
        }

        if (servicePrincipal?.Id is null)
        {
            throw new InvalidOperationException(
                $"No service principal was found for the application '{_applicationClientId}'.");
        }

        var roleValuesById = (servicePrincipal.AppRoles ?? [])
            .Where(role => role.Id.HasValue && !string.IsNullOrWhiteSpace(role.Value) && role.IsEnabled != false)
            .ToDictionary(role => role.Id!.Value, role => role.Value!);

        var result = new Dictionary<Guid, HashSet<string>>();
        var groupMembersCache = new Dictionary<Guid, IReadOnlyList<Guid>>();

        foreach (var assignment in await GetAssignmentsAsync(servicePrincipal.Id, cancellationToken))
        {
            if (assignment.PrincipalId is not { } principalId ||
                assignment.AppRoleId is not { } appRoleId ||
                !roleValuesById.TryGetValue(appRoleId, out var roleValue))
            {
                // The default access role (empty GUID) and disabled roles are ignored.
                continue;
            }

            IReadOnlyList<Guid> userIds;

            if (string.Equals(assignment.PrincipalType, "User", StringComparison.OrdinalIgnoreCase))
            {
                userIds = [principalId];
            }
            else if (string.Equals(assignment.PrincipalType, "Group", StringComparison.OrdinalIgnoreCase))
            {
                if (!groupMembersCache.TryGetValue(principalId, out userIds!))
                {
                    userIds = await GetGroupUserIdsAsync(principalId, cancellationToken);
                    groupMembersCache[principalId] = userIds;
                }
            }
            else
            {
                continue;
            }

            foreach (var userId in userIds)
            {
                if (!result.TryGetValue(userId, out var values))
                {
                    values = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    result[userId] = values;
                }

                values.Add(roleValue);
            }
        }

        return result.ToDictionary(
            entry => entry.Key,
            entry => (IReadOnlySet<string>)entry.Value);
    }

    private async Task<List<AppRoleAssignment>> GetAssignmentsAsync(
        string servicePrincipalId,
        CancellationToken cancellationToken)
    {
        var builder = _graphServiceClient.ServicePrincipals[servicePrincipalId].AppRoleAssignedTo;
        var assignments = new List<AppRoleAssignment>();

        var page = await builder.GetAsync(
            configuration =>
            {
                configuration.QueryParameters.Select = ["principalId", "principalType", "appRoleId"];
                configuration.QueryParameters.Top = 999;
            },
            cancellationToken);

        while (page is not null)
        {
            assignments.AddRange(page.Value ?? []);

            if (string.IsNullOrWhiteSpace(page.OdataNextLink))
            {
                break;
            }

            page = await builder.WithUrl(page.OdataNextLink).GetAsync(cancellationToken: cancellationToken);
        }

        return assignments;
    }

    private async Task<IReadOnlyList<Guid>> GetGroupUserIdsAsync(Guid groupId, CancellationToken cancellationToken)
    {
        var builder = _graphServiceClient.Groups[groupId.ToString()].TransitiveMembers.GraphUser;
        var userIds = new List<Guid>();

        var page = await builder.GetAsync(
            configuration =>
            {
                configuration.QueryParameters.Select = ["id"];
                configuration.QueryParameters.Top = 999;
            },
            cancellationToken);

        while (page is not null)
        {
            foreach (var user in page.Value ?? [])
            {
                if (Guid.TryParse(user.Id, out var userId))
                {
                    userIds.Add(userId);
                }
            }

            if (string.IsNullOrWhiteSpace(page.OdataNextLink))
            {
                break;
            }

            page = await builder.WithUrl(page.OdataNextLink).GetAsync(cancellationToken: cancellationToken);
        }

        return userIds;
    }
}
