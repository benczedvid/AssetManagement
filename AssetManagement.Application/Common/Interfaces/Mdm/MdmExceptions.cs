namespace AssetManagement.Application.Common.Interfaces.Mdm;

/// <summary>
/// The MDM system could not be reached, or it refused the request.
/// </summary>
public class MdmProviderException : Exception
{
    public MdmProviderException(string message, int? statusCode = null, Exception? innerException = null)
        : base(message, innerException)
    {
        StatusCode = statusCode;
    }

    /// <summary>
    /// Gets the HTTP status code returned by the MDM system, if any.
    /// </summary>
    public int? StatusCode { get; }
}

/// <summary>
/// The MDM system no longer has the requested device.
/// </summary>
public sealed class MdmDeviceNotFoundException : MdmProviderException
{
    public MdmDeviceNotFoundException(string deviceId)
        : base($"The MDM device '{deviceId}' was not found.", 404)
    {
        DeviceId = deviceId;
    }

    public string DeviceId { get; }
}
