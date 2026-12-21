namespace AssetManagement.Application.Common.Authorization
{
    public static class AuthorizationPolicies
    {
        public const string ViewDashboard = nameof(ViewDashboard);
        public const string ViewAssets = nameof(ViewAssets);
        public const string ViewEmployees = nameof(ViewEmployees);
        public const string ManageAssets = nameof(ManageAssets);
        public const string ManageStores = nameof(ManageStores);

        /// <summary>
        /// Policy for listing the stores (e.g. as source/destination options when creating a package).
        /// </summary>
        public const string ViewStoreList = nameof(ViewStoreList);
        public const string ManageUsers = nameof(ManageUsers);
        public const string ManageVendors = nameof(ManageVendors);

        public const string ViewServiceCases = nameof(ViewServiceCases);
        public const string ManageServiceCases = nameof(ManageServiceCases);
        public const string ManageAllServiceCases = nameof(ManageAllServiceCases);
        public const string CloseServiceCases = nameof(CloseServiceCases);
        /// <summary>
        /// Policy for viewing packages.
        /// </summary>
        public const string ViewPackages = "ViewPackages";

        /// <summary>
        /// Policy for package modification operations.
        /// </summary>
        public const string ManagePackages =  "ManagePackages";

        /// <summary>
        /// Policy for viewing inventories.
        /// </summary>
        public const string ViewInventories = nameof(ViewInventories);

        /// <summary>
        /// Policy for counting inventories (marking and scanning items, submitting).
        /// </summary>
        public const string CountInventories = nameof(CountInventories);

        /// <summary>
        /// Policy for starting, approving, sending back and cancelling inventories.
        /// </summary>
        public const string ManageInventories = nameof(ManageInventories);

        /// <summary>
        /// Policy for viewing the runtime-editable application settings and their change log.
        /// </summary>
        public const string ViewSettings = nameof(ViewSettings);

        /// <summary>
        /// Policy for changing the runtime-editable application settings.
        /// </summary>
        public const string ManageSettings = nameof(ManageSettings);

        /// <summary>
        /// Policy for changing the manufacturers and models of the asset catalog.
        /// </summary>
        public const string ManageAssetCatalog = nameof(ManageAssetCatalog);

        /// <summary>
        /// Policy for viewing the data sent by the device agent app (battery status):
        /// only the central roles (application administrator, hotline, central user).
        /// </summary>
        public const string ViewDeviceTelemetry = nameof(ViewDeviceTelemetry);
            }
}