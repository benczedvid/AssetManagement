namespace AssetManagement.Application.Users
{
    /// <summary>
    /// The application user has no store, so an asset cannot be assigned to them:
    /// the asset status depends on the user's store.
    /// </summary>
    public sealed class ApplicationUserHasNoStoreException : Exception
    {
        public ApplicationUserHasNoStoreException(Guid id)
            : base($"The user with identifier '{id}' has no store, so an asset cannot be assigned to them.")
        {
            Id = id;
        }

        public Guid Id { get; }
    }
}
