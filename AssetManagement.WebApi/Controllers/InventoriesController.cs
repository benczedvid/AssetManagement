using AssetManagement.Application.Common.Authorization;
using AssetManagement.Application.Common.Interfaces.Inventories;
using AssetManagement.Application.Inventories;
using AssetManagement.Domain.Entities.Inventories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Identity.Web.Resource;

namespace AssetManagement.WebApi.Controllers;

/// <summary>
/// Inventories (leltár): IT inventories counted by IT and store inventories counted by the store.
/// </summary>
/// <remarks>
/// Only IT (application administrators and hotline agents) can start, approve, send back
/// and cancel an inventory. The store management and store administrators of a store can
/// count and submit its store inventories. An inventory never changes an asset: missing
/// and unexpected assets are only listed.
/// </remarks>
[ApiController]
[Route("api/inventories")]
[Authorize]
[RequiredScope(RequiredScopesConfigurationKey = "AzureAd:Scopes")]
public sealed class InventoriesController : ControllerBase
{
    private readonly GetInventoryStoresHandler _storesHandler;
    private readonly GetInventoryPreviewHandler _previewHandler;
    private readonly StartInventoryHandler _startHandler;
    private readonly GetInventoriesHandler _listHandler;
    private readonly GetInventoryByIdHandler _detailsHandler;
    private readonly CountInventoryHandler _countHandler;
    private readonly ReviewInventoryHandler _reviewHandler;

    public InventoriesController(
        GetInventoryStoresHandler storesHandler,
        GetInventoryPreviewHandler previewHandler,
        StartInventoryHandler startHandler,
        GetInventoriesHandler listHandler,
        GetInventoryByIdHandler detailsHandler,
        CountInventoryHandler countHandler,
        ReviewInventoryHandler reviewHandler)
    {
        ArgumentNullException.ThrowIfNull(storesHandler);
        ArgumentNullException.ThrowIfNull(previewHandler);
        ArgumentNullException.ThrowIfNull(startHandler);
        ArgumentNullException.ThrowIfNull(listHandler);
        ArgumentNullException.ThrowIfNull(detailsHandler);
        ArgumentNullException.ThrowIfNull(countHandler);
        ArgumentNullException.ThrowIfNull(reviewHandler);

        _storesHandler = storesHandler;
        _previewHandler = previewHandler;
        _startHandler = startHandler;
        _listHandler = listHandler;
        _detailsHandler = detailsHandler;
        _countHandler = countHandler;
        _reviewHandler = reviewHandler;
    }

    /// <summary>
    /// Returns the stores that can be selected on the launch screen.
    /// </summary>
    /// <response code="200">The stores were retrieved.</response>
    /// <response code="403">Only IT can start an inventory.</response>
    [HttpGet("stores")]
    [Authorize(Policy = AuthorizationPolicies.ManageInventories)]
    [Produces("application/json")]
    [ProducesResponseType<IReadOnlyList<InventoryStoreOption>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<InventoryStoreOption>>> GetStores(CancellationToken cancellationToken)
    {
        return Ok(await _storesHandler.HandleAsync(cancellationToken));
    }

    /// <summary>
    /// Returns the counts per category of a store for the launch screen, and its open inventory.
    /// </summary>
    /// <response code="200">The preview was retrieved.</response>
    /// <response code="403">Only IT can start an inventory.</response>
    /// <response code="404">The store was not found.</response>
    [HttpGet("preview")]
    [Authorize(Policy = AuthorizationPolicies.ManageInventories)]
    [Produces("application/json")]
    [ProducesResponseType<InventoryPreviewResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<InventoryPreviewResponse>> GetPreview([FromQuery] Guid storeId, CancellationToken cancellationToken)
    {
        return Ok(await _previewHandler.HandleAsync(storeId, cancellationToken));
    }

    /// <summary>
    /// Starts an inventory and takes the snapshot of the expected assets.
    /// </summary>
    /// <remarks>
    /// The expected assets are the In_Store and Used_In_Store assets of the selected categories
    /// whose responsible store is the store. An IT inventory without selected categories covers every category.
    /// A store can have only one open inventory. The due date is required and cannot be in the past.
    /// </remarks>
    /// <response code="201">The inventory was started.</response>
    /// <response code="400">The request is invalid.</response>
    /// <response code="403">Only IT can start an inventory.</response>
    /// <response code="404">The store was not found.</response>
    /// <response code="409">The store already has an open inventory.</response>
    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.ManageInventories)]
    [Consumes("application/json")]
    [Produces("application/json")]
    [ProducesResponseType<InventoryDetailsResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<InventoryDetailsResponse>> Start([FromBody] CreateInventoryRequest request, CancellationToken cancellationToken)
    {
        var response = await _startHandler.HandleAsync(request, cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = response.Id }, response);
    }

    /// <summary>
    /// Lists the inventories the current user can see, newest first.
    /// </summary>
    /// <remarks>Store users only see the inventories of their own store.</remarks>
    [HttpGet]
    [Authorize(Policy = AuthorizationPolicies.ViewInventories)]
    [Produces("application/json")]
    [ProducesResponseType<GetInventoriesResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<GetInventoriesResponse>> GetList(
        [FromQuery] Guid? storeId,
        [FromQuery] InventoryStatus? status,
        [FromQuery] InventoryType? type,
        CancellationToken cancellationToken)
    {
        return Ok(await _listHandler.HandleAsync(new InventoryListFilter(storeId, status, type), cancellationToken));
    }

    /// <summary>
    /// Returns an inventory with its items.
    /// </summary>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = AuthorizationPolicies.ViewInventories)]
    [Produces("application/json")]
    [ProducesResponseType<InventoryDetailsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<InventoryDetailsResponse>> GetById([FromRoute] Guid id, CancellationToken cancellationToken)
    {
        return Ok(await _detailsHandler.HandleAsync(id, cancellationToken));
    }

    /// <summary>
    /// Sets an expected item to Found, Missing or back to Pending.
    /// </summary>
    [HttpPut("{id:guid}/items/{itemId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.CountInventories)]
    [Consumes("application/json")]
    [Produces("application/json")]
    [ProducesResponseType<InventoryItemResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<InventoryItemResponse>> MarkItem(
        [FromRoute] Guid id,
        [FromRoute] Guid itemId,
        [FromBody] MarkInventoryItemRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await _countHandler.MarkItemAsync(id, itemId, request, cancellationToken));
    }

    /// <summary>
    /// Records a scanned or typed code: inventory number, serial number or RFID tag.
    /// </summary>
    /// <remarks>
    /// An expected asset is marked as found. Any other asset is recorded as an unexpected item.
    /// A code that matches no asset returns 404; assets not in the system are not recorded.
    /// </remarks>
    [HttpPost("{id:guid}/scan")]
    [Authorize(Policy = AuthorizationPolicies.CountInventories)]
    [Consumes("application/json")]
    [Produces("application/json")]
    [ProducesResponseType<ScanInventoryItemResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ScanInventoryItemResponse>> Scan(
        [FromRoute] Guid id,
        [FromBody] ScanInventoryItemRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await _countHandler.ScanAsync(id, request, cancellationToken));
    }

    /// <summary>
    /// Removes an unexpected item that was recorded by mistake.
    /// </summary>
    [HttpDelete("{id:guid}/items/{itemId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.CountInventories)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RemoveUnexpectedItem([FromRoute] Guid id, [FromRoute] Guid itemId, CancellationToken cancellationToken)
    {
        await _countHandler.RemoveUnexpectedItemAsync(id, itemId, cancellationToken);

        return NoContent();
    }

    /// <summary>
    /// Finishes the counting. Items still pending become missing.
    /// </summary>
    [HttpPost("{id:guid}/submit")]
    [Authorize(Policy = AuthorizationPolicies.CountInventories)]
    [Produces("application/json")]
    [ProducesResponseType<InventoryDetailsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<InventoryDetailsResponse>> Submit([FromRoute] Guid id, CancellationToken cancellationToken)
    {
        return Ok(await _countHandler.SubmitAsync(id, cancellationToken));
    }

    /// <summary>
    /// Approves a submitted inventory and closes it. Sends the closing e-mail.
    /// </summary>
    [HttpPost("{id:guid}/approve")]
    [Authorize(Policy = AuthorizationPolicies.ManageInventories)]
    [Produces("application/json")]
    [ProducesResponseType<InventoryDetailsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<InventoryDetailsResponse>> Approve([FromRoute] Guid id, CancellationToken cancellationToken)
    {
        return Ok(await _reviewHandler.ApproveAsync(id, cancellationToken));
    }

    /// <summary>
    /// Sends a submitted inventory back for counting.
    /// </summary>
    [HttpPost("{id:guid}/reopen")]
    [Authorize(Policy = AuthorizationPolicies.ManageInventories)]
    [Produces("application/json")]
    [ProducesResponseType<InventoryDetailsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<InventoryDetailsResponse>> Reopen([FromRoute] Guid id, CancellationToken cancellationToken)
    {
        return Ok(await _reviewHandler.ReopenAsync(id, cancellationToken));
    }

    /// <summary>
    /// Cancels an open inventory. Sends the closing e-mail.
    /// </summary>
    [HttpPost("{id:guid}/cancel")]
    [Authorize(Policy = AuthorizationPolicies.ManageInventories)]
    [Produces("application/json")]
    [ProducesResponseType<InventoryDetailsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<InventoryDetailsResponse>> Cancel([FromRoute] Guid id, CancellationToken cancellationToken)
    {
        return Ok(await _reviewHandler.CancelAsync(id, cancellationToken));
    }
}
