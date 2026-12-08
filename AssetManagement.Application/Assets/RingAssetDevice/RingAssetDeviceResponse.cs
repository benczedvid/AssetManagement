using AssetManagement.Domain.Entities.Mdm;

namespace AssetManagement.Application.Assets.RingAssetDevice;

/// <summary>
/// The result of a request to ring the device of an asset through the MDM system.
/// </summary>
/// <param name="AssetId">The asset that was rung.</param>
/// <param name="Provider">The MDM provider, for example <c>Intune</c>.</param>
/// <param name="Outcome">The outcome of the request.</param>
/// <param name="Message">A message that can be shown to the user.</param>
/// <param name="DeviceName">The device name in the MDM system, when the device was found.</param>
/// <param name="OperatingSystem">The operating system reported by the MDM system, when the device was found.</param>
/// <param name="RequestedAtUtc">When the request was made.</param>
public sealed record RingAssetDeviceResponse(
    Guid AssetId,
    string Provider,
    MdmRingOutcome Outcome,
    string Message,
    string? DeviceName,
    string? OperatingSystem,
    DateTime RequestedAtUtc);
