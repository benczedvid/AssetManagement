namespace AssetManagement.Infrastructure.Mdm.Intune;

/// <summary>
/// Microsoft Intune settings (<c>Mdm:Intune</c> configuration section).
/// </summary>
/// <remarks>
/// Intune is called with the <c>MicrosoftGraphEmail</c> app registration, which needs the
/// <c>DeviceManagementManagedDevices.Read.All</c> and
/// <c>DeviceManagementManagedDevices.PrivilegedOperations.All</c> Microsoft Graph application
/// permissions with admin consent.
/// </remarks>
public sealed class IntuneOptions
{
    public const string SectionName = "Mdm:Intune";

    public const string DefaultGraphBaseUrl = "https://graph.microsoft.com/beta";

    /// <summary>
    /// Gets the Microsoft Graph base URL. The ring action (<c>playLostModeSound</c>) only exists
    /// on the beta endpoint.
    /// </summary>
    public string GraphBaseUrl { get; set; } = DefaultGraphBaseUrl;

    /// <summary>
    /// Gets how long the device plays the sound, in minutes.
    /// </summary>
    public int RingDurationMinutes { get; set; } = 2;
}
