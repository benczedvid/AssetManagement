namespace AssetManagement.Domain.Entities.Mdm;

/// <summary>
/// Links an asset to its device record in an MDM system, and keeps the last ring request.
/// </summary>
/// <remarks>
/// There is at most one link per asset and MDM provider, so switching to another
/// MDM system starts with new links and never reuses the device identifiers of the old one.
/// </remarks>
public sealed class AssetMdmDevice
{
    public const int MaximumProviderLength = 50;
    public const int MaximumDeviceIdLength = 200;
    public const int MaximumDeviceNameLength = 200;
    public const int MaximumOperatingSystemLength = 100;
    public const int MaximumUserNameLength = 200;
    public const int MaximumMessageLength = 1000;

    public Guid Id { get; private set; }

    public Guid AssetId { get; private set; }

    /// <summary>
    /// Gets the name of the MDM provider, for example <c>Intune</c>.
    /// </summary>
    public string Provider { get; private set; } = null!;

    /// <summary>
    /// Gets the device identifier in the MDM system, or null when no device is linked.
    /// </summary>
    public string? DeviceId { get; private set; }

    public string? DeviceName { get; private set; }

    public string? OperatingSystem { get; private set; }

    public DateTime? LinkedAtUtc { get; private set; }

    public DateTime? LastRingRequestedAtUtc { get; private set; }

    public Guid? LastRingRequestedByUserId { get; private set; }

    public string? LastRingRequestedByUserName { get; private set; }

    public MdmRingOutcome? LastRingOutcome { get; private set; }

    public string? LastRingMessage { get; private set; }

    private AssetMdmDevice()
    {
    }

    public static AssetMdmDevice Create(Guid assetId, string provider)
    {
        if (assetId == Guid.Empty)
        {
            throw new ArgumentException("The asset identifier cannot be empty.", nameof(assetId));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(provider);

        return new AssetMdmDevice
        {
            Id = Guid.NewGuid(),
            AssetId = assetId,
            Provider = Truncate(provider.Trim(), MaximumProviderLength)!
        };
    }

    /// <summary>
    /// Links the asset to a device of the MDM system, or refreshes the device data.
    /// </summary>
    public void LinkDevice(string deviceId, string? deviceName, string? operatingSystem, DateTime nowUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deviceId);

        if (deviceId.Length > MaximumDeviceIdLength)
        {
            throw new ArgumentException(
                $"The MDM device identifier cannot exceed {MaximumDeviceIdLength} characters.", nameof(deviceId));
        }

        if (!string.Equals(DeviceId, deviceId, StringComparison.Ordinal))
        {
            DeviceId = deviceId;
            LinkedAtUtc = nowUtc;
        }

        DeviceName = Truncate(deviceName, MaximumDeviceNameLength);
        OperatingSystem = Truncate(operatingSystem, MaximumOperatingSystemLength);
    }

    /// <summary>
    /// Removes the device link, for example because the device was removed from the MDM system.
    /// </summary>
    public void UnlinkDevice()
    {
        DeviceId = null;
        DeviceName = null;
        OperatingSystem = null;
        LinkedAtUtc = null;
    }

    /// <summary>
    /// Records the result of a ring request.
    /// </summary>
    public void RecordRing(
        MdmRingOutcome outcome,
        string? message,
        Guid requestedByUserId,
        string requestedByUserName,
        DateTime requestedAtUtc)
    {
        if (!Enum.IsDefined(outcome))
        {
            throw new ArgumentOutOfRangeException(nameof(outcome), outcome, "The ring outcome is invalid.");
        }

        if (requestedByUserId == Guid.Empty)
        {
            throw new ArgumentException("The user identifier cannot be empty.", nameof(requestedByUserId));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(requestedByUserName);

        LastRingOutcome = outcome;
        LastRingMessage = Truncate(message, MaximumMessageLength);
        LastRingRequestedByUserId = requestedByUserId;
        LastRingRequestedByUserName = Truncate(requestedByUserName, MaximumUserNameLength);
        LastRingRequestedAtUtc = requestedAtUtc;
    }

    private static string? Truncate(string? value, int maximumLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();

        return trimmed.Length <= maximumLength ? trimmed : trimmed[..maximumLength];
    }
}
