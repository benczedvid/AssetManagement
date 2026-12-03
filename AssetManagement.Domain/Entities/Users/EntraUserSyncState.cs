namespace AssetManagement.Domain.Entities.Users
{
    /// <summary>
    /// Stores the Microsoft Graph delta link of the Entra ID user synchronization,
    /// so that subsequent runs only request the changes since the previous run.
    /// </summary>
    public sealed class EntraUserSyncState
    {
        public const string UsersScope = "Users";

        public string Scope { get; private set; } = null!;
        public string? DeltaLink { get; private set; }
        public DateTime? LastFullSynchronizationAtUtc { get; private set; }
        public DateTime? LastSynchronizationAtUtc { get; private set; }

        private EntraUserSyncState() { }

        public static EntraUserSyncState CreateForUsers()
        {
            return new EntraUserSyncState
            {
                Scope = UsersScope
            };
        }

        public void RegisterSynchronization(
            string deltaLink,
            bool wasFullSynchronization,
            DateTime synchronizedAtUtc)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(deltaLink);

            if (synchronizedAtUtc.Kind != DateTimeKind.Utc)
            {
                throw new ArgumentException(
                    "The synchronization time must be expressed in UTC.",
                    nameof(synchronizedAtUtc));
            }

            DeltaLink = deltaLink.Trim();
            LastSynchronizationAtUtc = synchronizedAtUtc;

            if (wasFullSynchronization)
            {
                LastFullSynchronizationAtUtc = synchronizedAtUtc;
            }
        }

        public void ResetDeltaLink()
        {
            DeltaLink = null;
        }
    }
}
