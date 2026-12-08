using AssetManagement.Application.Assets.SynchronizeMdmDevices;
using AssetManagement.Application.Common.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Identity.Web.Resource;

namespace AssetManagement.WebApi.Controllers;

/// <summary>
/// The MDM (Intune) integration on the settings page: the device synchronization state and
/// the manual "sync now" action.
/// </summary>
/// <remarks>
/// The synchronization settings (on/off, interval) are edited through the settings API
/// (section <c>Mdm:Synchronization</c>). The Intune credentials stay in the server configuration.
/// </remarks>
[ApiController]
[Route("api/mdm")]
[Authorize]
[RequiredScope(RequiredScopesConfigurationKey = "AzureAd:Scopes")]
public sealed class MdmController : ControllerBase
{
    /// <summary>
    /// Returns the MDM provider and the outcome and time of the last device synchronization.
    /// </summary>
    /// <response code="200">The synchronization state.</response>
    /// <response code="401">Authentication is required to perform this operation.</response>
    /// <response code="403">The user cannot view the settings.</response>
    [HttpGet("synchronization")]
    [Authorize(Policy = AuthorizationPolicies.ViewSettings)]
    [Produces("application/json")]
    [ProducesResponseType<MdmSynchronizationStatusResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<MdmSynchronizationStatusResponse>> GetSynchronizationStatus(
        [FromServices] GetMdmSynchronizationStatusHandler handler,
        CancellationToken cancellationToken)
    {
        return Ok(await handler.HandleAsync(cancellationToken));
    }

    /// <summary>
    /// Runs the device synchronization now. It is the same synchronization as the daily one.
    /// </summary>
    /// <remarks>
    /// The request waits until the run finishes. An MDM error is returned in the state
    /// (<c>lastRunSucceeded</c> false, <c>lastErrorMessage</c>), not as an error response.
    /// </remarks>
    /// <response code="200">The run finished; the new synchronization state.</response>
    /// <response code="401">Authentication is required to perform this operation.</response>
    /// <response code="403">The user cannot manage the settings.</response>
    /// <response code="409">No MDM provider is configured, or a synchronization is already running.</response>
    [HttpPost("synchronization/run")]
    [Authorize(Policy = AuthorizationPolicies.ManageSettings)]
    [Produces("application/json")]
    [ProducesResponseType<MdmSynchronizationStatusResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MdmSynchronizationStatusResponse>> RunSynchronization(
        [FromServices] SynchronizeMdmDevicesNowHandler handler,
        CancellationToken cancellationToken)
    {
        return Ok(await handler.HandleAsync(cancellationToken));
    }
}
