namespace AssetManagement.Application.Common.Interfaces.Users
{
    /// <summary>
    /// Reads the app role assignments of the AssetManagement API application from Microsoft Entra ID.
    /// </summary>
    public interface IEntraAppRoleAssignmentReader
    {
        /// <summary>
        /// Returns the app role values (for example <c>CentralUser</c>) assigned to each user,
        /// directly or through group membership, keyed by the user's Entra object identifier.
        /// Users without an assignment are not in the result.
        /// </summary>
        /// <exception cref="InvalidOperationException">The assignments could not be read.</exception>
        Task<IReadOnlyDictionary<Guid, IReadOnlySet<string>>> GetUserRoleValuesAsync(
            CancellationToken cancellationToken = default);
    }
}
