using AssetManagement.Application.Users.GetApplicationUserDetails;
using AssetManagement.Application.Users.GetApplicationUsers;
using AssetManagement.Application.Users.GetOrCreateCurrentUser;
using AssetManagement.Application.Users.SynchronizeEntraUsers;
using AssetManagement.Application.Common.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Identity.Web.Resource;
using System.Security.Claims;

namespace AssetManagement.WebApi.Controllers
{
    [Route("api/users")]
    [ApiController]
    [Authorize]
    public class UsersController : ControllerBase
    {
        private readonly GetOrCreateCurrentUserHandler _handler;
        private readonly GetApplicationUsersHandler _getApplicationUsersHandler;
        private readonly SynchronizeEntraUsersHandler _synchronizeEntraUsersHandler;
        private readonly GetApplicationUserDetailsHandler _getApplicationUserDetailsHandler;

        public UsersController(
            GetOrCreateCurrentUserHandler handler,
            GetApplicationUsersHandler getApplicationUsersHandler,
            SynchronizeEntraUsersHandler synchronizeEntraUsersHandler,
            GetApplicationUserDetailsHandler getApplicationUserDetailsHandler)
        {
            ArgumentNullException.ThrowIfNull(getApplicationUserDetailsHandler);
            ArgumentNullException.ThrowIfNull(handler);
            ArgumentNullException.ThrowIfNull(getApplicationUsersHandler);
            ArgumentNullException.ThrowIfNull(synchronizeEntraUsersHandler);

            _handler = handler;
            _getApplicationUsersHandler = getApplicationUsersHandler;
            _synchronizeEntraUsersHandler = synchronizeEntraUsersHandler;
            _getApplicationUserDetailsHandler = getApplicationUserDetailsHandler;
        }
        
        /// <summary>
        /// Retrieves the current authenticated application user.
        /// </summary>
        /// <remarks>
        /// Retrieves and synchronizes the application user associated with the
        /// currently authenticated Microsoft Entra ID user.
        ///
        /// If the application user does not yet exist, a new user record is created.
        /// If the user already exists, the stored profile and access information are
        /// synchronized with the current Microsoft Entra ID profile.
        ///
        /// The operation validates that:
        /// - the user is authenticated,
        /// - the Entra Object ID and Tenant ID are valid,
        /// - the user exists in Microsoft Entra ID,
        /// - the Entra ID profile belongs to the authenticated user,
        /// - the user has a valid display name,
        /// - exactly one valid application role is assigned.
        ///
        /// For store-scoped roles, the employee number is used to resolve the
        /// employee and the corresponding store assignment.
        ///
        /// The user's login is registered after successful synchronization.
        ///
        /// The request requires the configured API scope.
        /// </remarks>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The synchronized current application user.</returns>
        /// <response code="200">The current user was retrieved and synchronized successfully.</response>
        /// <response code="401">The user could not be authenticated or does not have valid identity, role, or account information.</response>
        /// <response code="403">The authenticated user does not have the required API scope.</response>
        /// <response code="500">An unexpected error occurred while retrieving or synchronizing the current user.</response>
        [HttpGet("me")]
        [RequiredScope(RequiredScopesConfigurationKey = "AzureAd:Scopes")]
        [Produces("application/json")]
        [ProducesResponseType<CurrentUserResponse>(StatusCodes.Status200OK)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<CurrentUserResponse>>GetMe(CancellationToken cancellationToken)
        {
            var response = await _handler.HandleAsync(cancellationToken);

            return Ok(response);
        }

        /// <summary>
        /// Retrieves all application users.
        /// </summary>
        /// <remarks>
        /// Returns all application users registered in the system.
        ///
        /// Each returned user contains the unique identifier and display
        /// name required for user selection.
        ///
        /// The returned users can be used when assigning a courier to a
        /// package.
        ///
        /// The authenticated user must have the required API scope.
        /// </remarks>
        /// <param name="token">Cancellation token.</param>
        /// <returns>
        /// A list of all application users registered in the system.
        /// </returns>
        /// <response code="200">
        /// The application users were retrieved successfully.
        /// </response>
        /// <response code="401">
        /// Authentication is required to perform this operation.
        /// </response>
        /// <response code="403">
        /// The authenticated user does not have the required API scope.
        /// </response>
        /// <response code="500">
        /// An unexpected error occurred while retrieving the application
        /// users.
        /// </response>
        [HttpGet]
        [RequiredScope(RequiredScopesConfigurationKey = "AzureAd:Scopes")]
        [Produces("application/json")]
        [ProducesResponseType<IReadOnlyList<GetApplicationUsersResponse>>(StatusCodes.Status200OK)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<IReadOnlyList<GetApplicationUsersResponse>>>
            GetApplicationUsers(CancellationToken token)
        {
            var users = await _getApplicationUsersHandler.HandleAsync(token);

            return Ok(users);
        }
    
        /// <summary>
        /// Retrieves every application user, including the inactive ones.
        /// </summary>
        /// <remarks>
        /// Users synchronized from Microsoft Entra ID without an application role,
        /// and disabled accounts, are inactive. The user list of the administration
        /// shows them too, so this endpoint returns every user.
        ///
        /// Requires the ApplicationAdministrator role.
        /// </remarks>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Every application user.</returns>
        /// <response code="200">The application users were retrieved successfully.</response>
        /// <response code="401">Authentication is required to perform this operation.</response>
        /// <response code="403">The authenticated user is not an application administrator.</response>
        /// <response code="500">An unexpected error occurred while retrieving the application users.</response>
        [HttpGet("all")]
        [Authorize(Policy = AuthorizationPolicies.ManageUsers)]
        [RequiredScope(RequiredScopesConfigurationKey = "AzureAd:Scopes")]
        [Produces("application/json")]
        [ProducesResponseType<IReadOnlyList<GetApplicationUsersResponse>>(StatusCodes.Status200OK)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<IReadOnlyList<GetApplicationUsersResponse>>>
            GetAllApplicationUsers(CancellationToken token)
        {
            var users = await _getApplicationUsersHandler.HandleIncludingInactiveAsync(token);

            return Ok(users);
        }

        /// <summary>
        /// Retrieves every application user (including inactive ones) for asset assignment.
        /// </summary>
        /// <remarks>
        /// Used by the user selector of the asset details page.
        /// The authenticated user must have the ManageAssets permission.
        /// </remarks>
        /// <response code="200">The users were retrieved successfully.</response>
        /// <response code="401">Authentication is required to perform this operation.</response>
        /// <response code="403">The user does not have permission to manage assets.</response>
        [HttpGet("assignable")]
        [Authorize(Policy = AuthorizationPolicies.ManageAssets)]
        [RequiredScope(RequiredScopesConfigurationKey = "AzureAd:Scopes")]
        [Produces("application/json")]
        [ProducesResponseType<IReadOnlyList<GetApplicationUsersResponse>>(StatusCodes.Status200OK)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<IReadOnlyList<GetApplicationUsersResponse>>>
            GetAssignableApplicationUsers(CancellationToken cancellationToken)
        {
            var users = await _getApplicationUsersHandler.HandleIncludingInactiveAsync(cancellationToken);

            return Ok(users);
        }

        /// <summary>
        /// Retrieves an application user with the assets assigned to the user.
        /// </summary>
        /// <remarks>
        /// Inactive users can be retrieved as well.
        /// Requires the ManageUsers permission.
        /// </remarks>
        /// <response code="200">The user was retrieved successfully.</response>
        /// <response code="401">Authentication is required to perform this operation.</response>
        /// <response code="403">The authenticated user is not an application administrator.</response>
        /// <response code="404">The user was not found.</response>
        [HttpGet("{id:guid}")]
        [Authorize(Policy = AuthorizationPolicies.ManageUsers)]
        [RequiredScope(RequiredScopesConfigurationKey = "AzureAd:Scopes")]
        [Produces("application/json")]
        [ProducesResponseType<GetApplicationUserDetailsResponse>(StatusCodes.Status200OK)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<GetApplicationUserDetailsResponse>> GetApplicationUserDetails(
            [FromRoute] Guid id,
            CancellationToken cancellationToken)
        {
            var response = await _getApplicationUserDetailsHandler.HandleAsync(id, cancellationToken);

            return Ok(response);
        }

        /// <summary>
        /// Synchronizes the application users with Microsoft Entra ID now.
        /// </summary>
        /// <remarks>
        /// Runs the same synchronization as the periodic background job: creates the users
        /// that do not exist yet, updates profiles, roles and store assignments, and
        /// deactivates users that are disabled or deleted in Microsoft Entra ID.
        ///
        /// Requires the ApplicationAdministrator role.
        /// </remarks>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The counts of the synchronization run.</returns>
        /// <response code="200">The synchronization finished.</response>
        /// <response code="401">Authentication is required to perform this operation.</response>
        /// <response code="403">The authenticated user is not an application administrator.</response>
        /// <response code="500">The synchronization failed.</response>
        [HttpPost("synchronize")]
        [Authorize(Policy = AuthorizationPolicies.ManageUsers)]
        [RequiredScope(RequiredScopesConfigurationKey = "AzureAd:Scopes")]
        [Produces("application/json")]
        [ProducesResponseType<SynchronizeEntraUsersResult>(StatusCodes.Status200OK)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<SynchronizeEntraUsersResult>> Synchronize(CancellationToken cancellationToken)
        {
            var result = await _synchronizeEntraUsersHandler.HandleAsync(cancellationToken);

            return Ok(result);
        }
    }
}
