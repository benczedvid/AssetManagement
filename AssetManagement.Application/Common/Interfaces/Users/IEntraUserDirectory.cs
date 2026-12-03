using AssetManagement.Application.Common.Models;

namespace AssetManagement.Application.Common.Interfaces.Users
{
    /// <summary>
    /// Reads user changes from the Microsoft Entra ID directory.
    /// </summary>
    public interface IEntraUserDirectory
    {
        /// <summary>
        /// The tenant whose users are returned.
        /// </summary>
        Guid TenantId { get; }

        /// <summary>
        /// Returns the user changes since <paramref name="deltaLink"/>, or every user when it is <c>null</c>.
        /// </summary>
        /// <exception cref="EntraUserDeltaLinkExpiredException">
        /// The delta link is no longer valid and a full synchronization is required.
        /// </exception>
        Task<EntraUserChangeSet> GetUserChangesAsync(
            string? deltaLink,
            CancellationToken cancellationToken = default);
    }

    public sealed class EntraUserDeltaLinkExpiredException : Exception
    {
        public EntraUserDeltaLinkExpiredException(Exception? innerException = null)
            : base("The Microsoft Graph delta link has expired; a full synchronization is required.", innerException)
        {
        }
    }
}
