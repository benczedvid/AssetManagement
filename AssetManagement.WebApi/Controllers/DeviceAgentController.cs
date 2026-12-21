using AssetManagement.Application.DeviceTelemetry.ReportBatteryStatus;
using AssetManagement.WebApi.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetManagement.WebApi.Controllers;

/// <summary>
/// The endpoints called by the device agent app running on the Android devices (Zebra, Urovo).
/// </summary>
/// <remarks>
/// The app authenticates with a device API key (<c>X-Device-Api-Key</c> header), not with a user token.
/// </remarks>
[ApiController]
[Route("api/device-agent")]
[Authorize(AuthenticationSchemes = DeviceApiKeyAuthenticationHandler.AuthenticationScheme, Roles = DeviceApiKeyAuthenticationHandler.DeviceAgentRole)]
public sealed class DeviceAgentController : ControllerBase
{
    /// <summary>
    /// Stores a battery status report of a device.
    /// </summary>
    /// <remarks>
    /// The device is matched to the asset by its serial number. Only the serial number is required;
    /// the app sends every value the device reports (the Zebra PowerPrecision values are optional).
    /// </remarks>
    /// <response code="201">The reading was stored.</response>
    /// <response code="400">The serial number is missing or a value is out of range.</response>
    /// <response code="401">The device API key is missing or invalid.</response>
    /// <response code="404">No asset has the serial number.</response>
    [HttpPost("battery-status")]
    [Consumes("application/json")]
    [Produces("application/json")]
    [ProducesResponseType<ReportBatteryStatusResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReportBatteryStatusResponse>> ReportBatteryStatus(
        [FromBody] ReportBatteryStatusRequest request,
        [FromServices] ReportBatteryStatusHandler handler,
        CancellationToken cancellationToken)
    {
        var response = await handler.HandleAsync(request, cancellationToken);

        return StatusCode(StatusCodes.Status201Created, response);
    }
}
