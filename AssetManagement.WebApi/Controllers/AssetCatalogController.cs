using AssetManagement.Application.Catalog;
using AssetManagement.Application.Common.Authorization;
using AssetManagement.Application.Common.Interfaces.Catalog;
using AssetManagement.Domain.Entities.Assets;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Identity.Web.Resource;

namespace AssetManagement.WebApi.Controllers;

/// <summary>
/// The asset catalog: manufacturers and their models, grouped by asset category.
/// </summary>
/// <remarks>
/// Everyone who can see assets can read the catalog. Only the application administrator can change it.
/// Items are never deleted, only archived.
/// </remarks>
[ApiController]
[Route("api/catalog")]
[Authorize]
[RequiredScope(RequiredScopesConfigurationKey = "AzureAd:Scopes")]
public sealed class AssetCatalogController : ControllerBase
{
    /// <summary>
    /// Lists manufacturers. Without <paramref name="includeArchived"/> only the selectable ones:
    /// active manufacturers with an active model (in <paramref name="assetType"/>, when given).
    /// </summary>
    [HttpGet("manufacturers")]
    [Authorize(Policy = AuthorizationPolicies.ViewAssets)]
    [Produces("application/json")]
    [ProducesResponseType<IReadOnlyList<ManufacturerSummary>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<ManufacturerSummary>>> GetManufacturers(
        [FromQuery] AssetType? assetType,
        [FromQuery] bool includeArchived,
        [FromServices] AssetCatalogQueryHandler handler,
        CancellationToken cancellationToken)
    {
        return Ok(await handler.GetManufacturersAsync(assetType, includeArchived, cancellationToken));
    }

    /// <summary>
    /// Lists models. Without <paramref name="includeArchived"/> only active models of active manufacturers.
    /// </summary>
    [HttpGet("models")]
    [Authorize(Policy = AuthorizationPolicies.ViewAssets)]
    [Produces("application/json")]
    [ProducesResponseType<IReadOnlyList<AssetModelSummary>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<AssetModelSummary>>> GetModels(
        [FromQuery] AssetType? assetType,
        [FromQuery] Guid? manufacturerId,
        [FromQuery] bool includeArchived,
        [FromServices] AssetCatalogQueryHandler handler,
        CancellationToken cancellationToken)
    {
        return Ok(await handler.GetModelsAsync(assetType, manufacturerId, includeArchived, cancellationToken));
    }

    /// <summary>Creates a manufacturer. Returns 409 if the name is taken.</summary>
    [HttpPost("manufacturers")]
    [Authorize(Policy = AuthorizationPolicies.ManageAssetCatalog)]
    [Consumes("application/json")]
    [Produces("application/json")]
    [ProducesResponseType<ManufacturerSummary>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ManufacturerSummary>> CreateManufacturer(
        [FromBody] SaveManufacturerRequest request,
        [FromServices] AssetCatalogCommandHandler handler,
        CancellationToken cancellationToken)
    {
        var created = await handler.CreateManufacturerAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    /// <summary>Renames a manufacturer and the manufacturer name stored on its assets.</summary>
    [HttpPut("manufacturers/{id:guid}")]
    [Authorize(Policy = AuthorizationPolicies.ManageAssetCatalog)]
    [Consumes("application/json")]
    [Produces("application/json")]
    [ProducesResponseType<ManufacturerSummary>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ManufacturerSummary>> RenameManufacturer(
        [FromRoute] Guid id,
        [FromBody] SaveManufacturerRequest request,
        [FromServices] AssetCatalogCommandHandler handler,
        CancellationToken cancellationToken)
    {
        return Ok(await handler.RenameManufacturerAsync(id, request, cancellationToken));
    }

    /// <summary>Archives a manufacturer: neither it nor its models can be chosen for new assets.</summary>
    [HttpPost("manufacturers/{id:guid}/archive")]
    [Authorize(Policy = AuthorizationPolicies.ManageAssetCatalog)]
    [Produces("application/json")]
    [ProducesResponseType<ManufacturerSummary>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ManufacturerSummary>> ArchiveManufacturer(
        [FromRoute] Guid id,
        [FromServices] AssetCatalogCommandHandler handler,
        CancellationToken cancellationToken)
    {
        return Ok(await handler.SetManufacturerActiveAsync(id, isActive: false, cancellationToken));
    }

    /// <summary>Restores an archived manufacturer.</summary>
    [HttpPost("manufacturers/{id:guid}/restore")]
    [Authorize(Policy = AuthorizationPolicies.ManageAssetCatalog)]
    [Produces("application/json")]
    [ProducesResponseType<ManufacturerSummary>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ManufacturerSummary>> RestoreManufacturer(
        [FromRoute] Guid id,
        [FromServices] AssetCatalogCommandHandler handler,
        CancellationToken cancellationToken)
    {
        return Ok(await handler.SetManufacturerActiveAsync(id, isActive: true, cancellationToken));
    }

    /// <summary>Creates a model. Returns 409 if the manufacturer already has a model with that name.</summary>
    [HttpPost("models")]
    [Authorize(Policy = AuthorizationPolicies.ManageAssetCatalog)]
    [Consumes("application/json")]
    [Produces("application/json")]
    [ProducesResponseType<AssetModelSummary>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AssetModelSummary>> CreateModel(
        [FromBody] CreateAssetModelRequest request,
        [FromServices] AssetCatalogCommandHandler handler,
        CancellationToken cancellationToken)
    {
        var created = await handler.CreateModelAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    /// <summary>
    /// Renames a model (and the model name stored on its assets), or moves it to another category
    /// while no asset uses it.
    /// </summary>
    [HttpPut("models/{id:guid}")]
    [Authorize(Policy = AuthorizationPolicies.ManageAssetCatalog)]
    [Consumes("application/json")]
    [Produces("application/json")]
    [ProducesResponseType<AssetModelSummary>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AssetModelSummary>> UpdateModel(
        [FromRoute] Guid id,
        [FromBody] UpdateAssetModelRequest request,
        [FromServices] AssetCatalogCommandHandler handler,
        CancellationToken cancellationToken)
    {
        return Ok(await handler.UpdateModelAsync(id, request, cancellationToken));
    }

    /// <summary>Archives a model: it cannot be chosen for new assets.</summary>
    [HttpPost("models/{id:guid}/archive")]
    [Authorize(Policy = AuthorizationPolicies.ManageAssetCatalog)]
    [Produces("application/json")]
    [ProducesResponseType<AssetModelSummary>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AssetModelSummary>> ArchiveModel(
        [FromRoute] Guid id,
        [FromServices] AssetCatalogCommandHandler handler,
        CancellationToken cancellationToken)
    {
        return Ok(await handler.SetModelActiveAsync(id, isActive: false, cancellationToken));
    }

    /// <summary>Restores an archived model.</summary>
    [HttpPost("models/{id:guid}/restore")]
    [Authorize(Policy = AuthorizationPolicies.ManageAssetCatalog)]
    [Produces("application/json")]
    [ProducesResponseType<AssetModelSummary>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AssetModelSummary>> RestoreModel(
        [FromRoute] Guid id,
        [FromServices] AssetCatalogCommandHandler handler,
        CancellationToken cancellationToken)
    {
        return Ok(await handler.SetModelActiveAsync(id, isActive: true, cancellationToken));
    }
}
