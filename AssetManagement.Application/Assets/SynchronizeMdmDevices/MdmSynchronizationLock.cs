namespace AssetManagement.Application.Assets.SynchronizeMdmDevices;

/// <summary>
/// Makes sure that only one MDM device synchronization runs at a time, whether it was started
/// by the daily schedule or by the "sync now" button. Registered as a singleton.
/// </summary>
public sealed class MdmSynchronizationLock : IDisposable
{
    private readonly SemaphoreSlim _semaphore = new(1, 1);

    /// <summary>
    /// Gets a value indicating whether a synchronization is running now.
    /// </summary>
    public bool IsRunning => _semaphore.CurrentCount == 0;

    /// <summary>
    /// Takes the lock without waiting.
    /// </summary>
    /// <returns>A handle that releases the lock, or null when a synchronization is already running.</returns>
    public IDisposable? TryAcquire() =>
        _semaphore.Wait(0) ? new Releaser(_semaphore) : null;

    public void Dispose() => _semaphore.Dispose();

    private sealed class Releaser(SemaphoreSlim semaphore) : IDisposable
    {
        private SemaphoreSlim? _semaphore = semaphore;

        public void Dispose() => Interlocked.Exchange(ref _semaphore, null)?.Release();
    }
}

/// <summary>
/// Thrown when a synchronization is started while another one is still running.
/// </summary>
public sealed class MdmSynchronizationAlreadyRunningException()
    : Exception("An MDM device synchronization is already running.");

/// <summary>
/// Thrown when a synchronization is started manually, but no MDM provider is configured.
/// </summary>
public sealed class MdmIntegrationDisabledException()
    : Exception("No MDM provider is configured (Mdm:Provider is None).");
