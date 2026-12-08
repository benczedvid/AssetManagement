namespace AssetManagement.Infrastructure.Mdm;

/// <summary>
/// Selects the MDM system (<c>Mdm</c> configuration section).
/// </summary>
public sealed class MdmOptions
{
    public const string SectionName = "Mdm";

    public const string NoneProvider = "None";

    public const string IntuneProviderName = "Intune";

    /// <summary>
    /// Gets the MDM provider: <c>Intune</c>, or <c>None</c> to turn the integration off.
    /// </summary>
    public string Provider { get; init; } = IntuneProviderName;
}
