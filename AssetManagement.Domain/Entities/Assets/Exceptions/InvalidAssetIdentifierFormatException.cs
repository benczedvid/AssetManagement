namespace AssetManagement.Domain.Entities.Assets.Exceptions;

/// <summary>
/// Thrown when a hardware identifier of an asset (MAC address, IMEI) does not match its required format.
/// </summary>
/// <remarks>
/// It derives from <see cref="ArgumentException"/>, so it is a bad request, but its message is
/// safe to show to the user and tells which field is wrong.
/// </remarks>
public sealed class InvalidAssetIdentifierFormatException : ArgumentException
{
    public InvalidAssetIdentifierFormatException(string message, string parameterName)
        : base(message, parameterName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
    }

    /// <summary>
    /// The message without the parameter name suffix that <see cref="ArgumentException.Message"/> appends.
    /// </summary>
    public string UserMessage => base.Message.Replace($" (Parameter '{ParamName}')", string.Empty, StringComparison.Ordinal);
}
