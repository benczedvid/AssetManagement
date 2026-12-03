namespace AssetManagement.Infrastructure.Identity.UserSynchronization;

/// <summary>
/// Infrastructure settings of the Entra user synchronization (section <c>EntraUserSynchronization</c>).
/// </summary>
public sealed class EntraUserSynchronizationGraphOptions
{
    /// <summary>
    /// The client ID of the API application whose app roles are synchronized.
    /// Defaults to <c>AzureAd:ClientId</c>.
    /// </summary>
    public string ApplicationClientId { get; set; } = string.Empty;
}
