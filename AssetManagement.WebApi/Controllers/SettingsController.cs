using AssetManagement.Application.Common.Authorization;
using AssetManagement.Application.Settings.Exceptions;
using AssetManagement.Application.Settings.GetSettingChanges;
using AssetManagement.Application.Settings.GetSettingSection;
using AssetManagement.Application.Settings.GetSettingSections;
using AssetManagement.Application.Settings.Models;
using AssetManagement.Application.Settings.RunScheduledJob;
using AssetManagement.Application.Settings.UpdateSettingSection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Identity.Web.Resource;

namespace AssetManagement.WebApi.Controllers;

/// <summary>
/// Runtime-editable application settings (scheduled e-mails, user synchronization).
/// </summary>
/// <remarks>
/// Only allow-listed, non-secret settings are exposed. Connection strings, Entra ID and
/// Microsoft Graph credentials and the ServiceDesk API key are never readable or writable here.
/// </remarks>
[ApiController]
[Route("api/settings")]
[Authorize]
[RequiredScope(RequiredScopesConfigurationKey = "AzureAd:Scopes")]
public sealed class SettingsController : ControllerBase
{
    /// <summary>
    /// Lists the setting sections with their state, schedule and next run time.
    /// </summary>
    [HttpGet("sections")]
    [Authorize(Policy = AuthorizationPolicies.ViewSettings)]
    [Produces("application/json")]
    [ProducesResponseType<IReadOnlyList<SettingSectionSummaryResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<SettingSectionSummaryResponse>>> GetSections(
        [FromServices] GetSettingSectionsHandler handler,
        CancellationToken cancellationToken)
    {
        return Ok(await handler.HandleAsync(cancellationToken));
    }

    /// <summary>
    /// Returns every editable value of a setting section.
    /// </summary>
    [HttpGet("sections/{section}")]
    [Authorize(Policy = AuthorizationPolicies.ViewSettings)]
    [Produces("application/json")]
    [ProducesResponseType<SettingSectionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SettingSectionResponse>> GetSection(
        [FromRoute] string section,
        [FromServices] GetSettingSectionHandler handler,
        CancellationToken cancellationToken)
    {
        return Ok(await handler.HandleAsync(section, cancellationToken));
    }

    /// <summary>
    /// Saves new values of a setting section. The change takes effect immediately.
    /// </summary>
    /// <remarks>
    /// Returns 400 with the errors keyed by setting key if a value is invalid,
    /// and 409 if the settings were changed by someone else since they were loaded.
    /// </remarks>
    [HttpPut("sections/{section}")]
    [Authorize(Policy = AuthorizationPolicies.ManageSettings)]
    [Consumes("application/json")]
    [Produces("application/json")]
    [ProducesResponseType<SettingSectionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SettingSectionResponse>> UpdateSection(
        [FromRoute] string section,
        [FromBody] UpdateSettingSectionRequest request,
        [FromServices] UpdateSettingSectionHandler handler,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        try
        {
            return Ok(await handler.HandleAsync(section, request, cancellationToken));
        }
        catch (SettingsValidationException exception)
        {
            return ValidationProblem(new ValidationProblemDetails(
                exception.Errors.ToDictionary(pair => pair.Key, pair => pair.Value))
            {
                Title = "A beállítások nem menthetők.",
                Detail = "Egy vagy több érték érvénytelen.",
                Status = StatusCodes.Status400BadRequest,
            });
        }
    }

    /// <summary>
    /// Runs the scheduled job of a section once, now, with its current settings.
    /// </summary>
    [HttpPost("sections/{section}/run")]
    [Authorize(Policy = AuthorizationPolicies.ManageSettings)]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RunSectionJob(
        [FromRoute] string section,
        [FromServices] RunScheduledJobHandler handler,
        CancellationToken cancellationToken)
    {
        await handler.HandleAsync(section, cancellationToken);

        return Accepted();
    }

    /// <summary>
    /// Returns the setting change log, newest first.
    /// </summary>
    [HttpGet("changes")]
    [Authorize(Policy = AuthorizationPolicies.ViewSettings)]
    [Produces("application/json")]
    [ProducesResponseType<SettingChangesResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SettingChangesResponse>> GetChanges(
        [FromQuery] string? section,
        [FromServices] GetSettingChangesHandler handler,
        CancellationToken cancellationToken,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25)
    {
        return Ok(await handler.HandleAsync(section, page, pageSize, cancellationToken));
    }
}
