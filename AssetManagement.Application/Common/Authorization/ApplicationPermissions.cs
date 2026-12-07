namespace AssetManagement.Application.Common.Authorization;

public static class ApplicationPermissions
{
    public const string DashboardReadAll = "Dashboard.Read.All";
    public const string DashboardReadOwnStore = "Dashboard.Read.OwnStore";
    public const string AssetsReadAll = "Assets.Read.All";
    public const string AssetsReadOwnStore = "Assets.Read.OwnStore";
    public const string EmployeesReadAll = "Employees.Read.All";
    public const string EmployeesReadOwnStore = "Employees.Read.OwnStore";
    public const string ServiceCasesReadAll = "ServiceCases.Read.All";
    public const string ServiceCasesReadOwnStore = "ServiceCases.Read.OwnStore";
    public const string ServiceCasesManageAll = "ServiceCases.Manage.All";
    public const string ServiceCasesManageOwnStore = "ServiceCases.Manage.OwnStore";
    public const string ServiceCasesClose = "ServiceCases.Close";

    /// <summary>
    /// Allows reading every package regardless of store or status.
    /// </summary>
    public const string PackagesReadAll = "Packages.ReadAll";

    /// <summary>
    /// Allows reading packages involving the user's assigned store.
    /// </summary>
    public const string PackagesReadOwnStore = "Packages.ReadOwnStore";

    /// <summary>
    /// Allows managing every package.
    /// </summary>
    public const string PackagesManageAll = "Packages.ManageAll";

    /// <summary>
    /// Allows managing packages involving the user's assigned store.
    /// </summary>
    public const string PackagesManageOwnStore = "Packages.ManageOwnStore";

    /// <summary>
    /// Allows starting, approving, sending back and cancelling inventories,
    /// and counting any inventory.
    /// </summary>
    public const string InventoriesManage = "Inventories.Manage";

    /// <summary>
    /// Allows reading every inventory.
    /// </summary>
    public const string InventoriesReadAll = "Inventories.Read.All";

    /// <summary>
    /// Allows reading the inventories of the user's assigned store.
    /// </summary>
    public const string InventoriesReadOwnStore = "Inventories.Read.OwnStore";

    /// <summary>
    /// Allows counting and submitting store inventories (áruházi leltár) of the user's assigned store.
    /// </summary>
    public const string InventoriesCountOwnStore = "Inventories.Count.OwnStore";

    /// <summary>
    /// Allows viewing the runtime-editable application settings and their change log.
    /// </summary>
    public const string SettingsRead = "Settings.Read";

    /// <summary>
    /// Allows changing the runtime-editable application settings and running scheduled jobs manually.
    /// </summary>
    public const string SettingsManage = "Settings.Manage";

    /// <summary>
    /// Allows creating, renaming, archiving and restoring the manufacturers and models of the asset catalog.
    /// </summary>
    public const string AssetCatalogManage = "AssetCatalog.Manage";

    public static readonly IReadOnlySet<string> All =  new HashSet<string>(StringComparer.Ordinal)
        {
            DashboardReadAll,
            DashboardReadOwnStore,
            AssetsReadAll,
            AssetsReadOwnStore,
            EmployeesReadAll,
            EmployeesReadOwnStore,
            ServiceCasesReadAll,
            ServiceCasesReadOwnStore,
            ServiceCasesManageAll,
            ServiceCasesManageOwnStore,
            ServiceCasesClose,
            PackagesReadAll,
            PackagesReadOwnStore,
            PackagesManageAll,
            PackagesManageOwnStore,
            InventoriesManage,
            InventoriesReadAll,
            InventoriesReadOwnStore,
            InventoriesCountOwnStore,
            SettingsRead,
            SettingsManage,
            AssetCatalogManage
        };
}
