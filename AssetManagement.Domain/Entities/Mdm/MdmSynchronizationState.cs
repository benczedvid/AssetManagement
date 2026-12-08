namespace AssetManagement.Domain.Entities.Mdm;

/// <summary>
/// The outcome of the last MDM device synchronization run of a provider, so that the settings page
/// can show when the data was last synchronized.
/// </summary>
/// <remarks>
/// There is one row per MDM provider. Both the scheduled (daily) and the manual ("sync now") runs
/// update it. A failed run keeps the counts and the time of the last successful run.
/// </remarks>
public sealed class MdmSynchronizationState
{
    public const int MaximumProviderLength = 50;
    public const int MaximumUserNameLength = 200;
    public const int MaximumMessageLength = 1000;

    /// <summary>
    /// Gets the name of the MDM provider, for example <c>Intune</c>.
    /// </summary>
    public string Provider { get; private set; } = null!;

    /// <summary>
    /// Gets when the last run (successful or not) finished.
    /// </summary>
    public DateTime? LastRunAtUtc { get; private set; }

    public bool? LastRunSucceeded { get; private set; }

    /// <summary>
    /// Gets who started the last run, or null when it was the scheduled run.
    /// </summary>
    public string? LastRunStartedBy { get; private set; }

    /// <summary>
    /// Gets the error of the last run, or null when it succeeded.
    /// </summary>
    public string? LastErrorMessage { get; private set; }

    /// <summary>
    /// Gets when the last successful run finished.
    /// </summary>
    public DateTime? LastSuccessfulRunAtUtc { get; private set; }

    public int DeviceCount { get; private set; }

    public int LinkedAssetCount { get; private set; }

    public int UnlinkedAssetCount { get; private set; }

    public int UpdatedAssetCount { get; private set; }

    private MdmSynchronizationState()
    {
    }

    public static MdmSynchronizationState Create(string provider)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(provider);

        var trimmed = provider.Trim();

        if (trimmed.Length > MaximumProviderLength)
        {
            throw new ArgumentException(
                $"The provider name cannot be longer than {MaximumProviderLength} characters.",
                nameof(provider));
        }

        return new MdmSynchronizationState { Provider = trimmed };
    }

    public void RegisterSuccess(
        DateTime finishedAtUtc,
        string? startedBy,
        int deviceCount,
        int linkedAssetCount,
        int unlinkedAssetCount,
        int updatedAssetCount)
    {
        EnsureUtc(finishedAtUtc);
        ArgumentOutOfRangeException.ThrowIfNegative(deviceCount);
        ArgumentOutOfRangeException.ThrowIfNegative(linkedAssetCount);
        ArgumentOutOfRangeException.ThrowIfNegative(unlinkedAssetCount);
        ArgumentOutOfRangeException.ThrowIfNegative(updatedAssetCount);

        LastRunAtUtc = finishedAtUtc;
        LastRunSucceeded = true;
        LastRunStartedBy = Truncate(startedBy, MaximumUserNameLength);
        LastErrorMessage = null;
        LastSuccessfulRunAtUtc = finishedAtUtc;
        DeviceCount = deviceCount;
        LinkedAssetCount = linkedAssetCount;
        UnlinkedAssetCount = unlinkedAssetCount;
        UpdatedAssetCount = updatedAssetCount;
    }

    public void RegisterFailure(DateTime finishedAtUtc, string? startedBy, string errorMessage)
    {
        EnsureUtc(finishedAtUtc);
        ArgumentException.ThrowIfNullOrWhiteSpace(errorMessage);

        LastRunAtUtc = finishedAtUtc;
        LastRunSucceeded = false;
        LastRunStartedBy = Truncate(startedBy, MaximumUserNameLength);
        LastErrorMessage = Truncate(errorMessage, MaximumMessageLength);
    }

    private static void EnsureUtc(DateTime value)
    {
        if (value.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("The time must be expressed in UTC.", nameof(value));
        }
    }

    private static string? Truncate(string? value, int maximumLength)
    {
        var trimmed = value?.Trim();

        if (string.IsNullOrEmpty(trimmed))
        {
            return null;
        }

        return trimmed.Length > maximumLength ? trimmed[..maximumLength] : trimmed;
    }
}
