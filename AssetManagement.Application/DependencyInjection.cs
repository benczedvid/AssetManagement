using AssetManagement.Application.Settings;
using AssetManagement.Application.AssetHistories.GetAssetHistory;
using AssetManagement.Application.AssetMovements.AssetMovementReports;
using AssetManagement.Application.AssetMovements.CreateAssetMovement;
using AssetManagement.Application.Assets.AssignAssetUser;
using AssetManagement.Application.Assets.CreateAsset;
using AssetManagement.Application.Assets.DisposeAsset;
using AssetManagement.Application.Assets.GetAsset;
using AssetManagement.Application.Assets.GetAssetDetails;
using AssetManagement.Application.Assets.GetAssets;
using AssetManagement.Application.Assets.RingAssetDevice;
using AssetManagement.Application.DeviceTelemetry.GetAssetBattery;
using AssetManagement.Application.DeviceTelemetry.ReportBatteryStatus;
using AssetManagement.Application.Assets.SynchronizeMdmDevices;
using AssetManagement.Application.Assets.UpdateAsset;
using AssetManagement.Application.Common.Authorization;
using AssetManagement.Application.Common.Interfaces.AssetMovements;
using AssetManagement.Application.Dashboard.GetStoreDashboard;
using AssetManagement.Application.Employees.GetEmployeeByEmployeeNumber;
using AssetManagement.Application.Employees.GetEmployees;
using AssetManagement.Application.Packages.AddPackageAsset;
using AssetManagement.Application.Packages.AssignCourier;
using AssetManagement.Application.Packages.CancelPackage;
using AssetManagement.Application.Packages.CreatePackage;
using AssetManagement.Application.Packages.DispatchPackage;
using AssetManagement.Application.Packages.GetPackageById;
using AssetManagement.Application.Packages.GetPackages;
using AssetManagement.Application.Packages.ReceivePackage;
using AssetManagement.Application.Packages.RemovePackageAsset;
using AssetManagement.Application.ServiceCases.CloseServiceCase;
using AssetManagement.Application.ServiceCases.CompleteRepairAtHeadquarters;
using AssetManagement.Application.ServiceCases.ConfirmReceivedByExternalService;
using AssetManagement.Application.ServiceCases.DispatchToExternalService;
using AssetManagement.Application.ServiceCases.DisposeServiceCaseAsset;
using AssetManagement.Application.ServiceCases.GetServiceCaseDetails;
using AssetManagement.Application.ServiceCases.GetServiceCases;
using AssetManagement.Application.ServiceCases.HandOverToExternalService;
using AssetManagement.Application.ServiceCases.OpenServiceCase;
using AssetManagement.Application.ServiceCases.RequireExternalService;
using AssetManagement.Application.ServiceCases.ResolveAfterExternalServiceReturn;
using AssetManagement.Application.ServiceCases.ReturnFromExternalService;
using AssetManagement.Application.ServiceDesk.GetServiceDeskSyncOperations;
using AssetManagement.Application.ServiceDesk.ReconcileServiceDeskRequest;
using AssetManagement.Application.ServiceDesk.Reconciliation;
using AssetManagement.Application.ServiceDesk.RequestServiceDeskNoteRetry;
using AssetManagement.Application.Stores.CreateStore;
using AssetManagement.Application.Stores.GetStoreById;
using AssetManagement.Application.Stores.GetStores;
using AssetManagement.Application.Stores.UpdateStore;
using AssetManagement.Application.Stores.AssetTargets;
using AssetManagement.Application.Stores.AssetDiscrepancyReport;
using AssetManagement.Application.Common.Interfaces.Stores;
using AssetManagement.Application.Inventories;
using AssetManagement.Application.Inventories.Notifications;
using AssetManagement.Application.Users.GetApplicationUserDetails;
using AssetManagement.Application.Users.GetApplicationUsers;
using AssetManagement.Application.Users.GetOrCreateCurrentUser;
using AssetManagement.Application.Users.SynchronizeEntraUsers;
using AssetManagement.Application.Contacts.CreateContact;
using AssetManagement.Application.Contacts.DeleteContact;
using AssetManagement.Application.Contacts.GetContactById;
using AssetManagement.Application.Contacts.GetContacts;
using AssetManagement.Application.Contacts.UpdateContact;
using AssetManagement.Application.Vendors.AttachContactToVendor;
using AssetManagement.Application.Vendors.CreateVendor;
using AssetManagement.Application.Vendors.DetachContactFromVendor;
using AssetManagement.Application.Vendors.GetVendorById;
using AssetManagement.Application.Vendors.GetVendors;
using AssetManagement.Application.Vendors.UpdateVendor;
using AssetManagement.Application.Catalog;
using Microsoft.Extensions.DependencyInjection;

namespace AssetManagement.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication( this IServiceCollection services)
        {
            services.AddScoped<AssetCatalogQueryHandler>();
            services.AddScoped<AssetCatalogCommandHandler>();
            services.AddScoped<AssetModelResolver>();

            services.AddScoped<GetOrCreateCurrentUserHandler>();
            services.AddScoped<GetApplicationUsersHandler>();
            services.AddScoped<GetApplicationUserDetailsHandler>();
            services.AddScoped<SynchronizeEntraUsersHandler>();

            services.AddScoped<CreateStoreHandler>();
            services.AddScoped<GetStoreByIdHandler>();
            services.AddScoped<GetStoresHandler>();
            services.AddScoped<UpdateStoreHandler>();
            services.AddScoped<GetStoreAssetSummaryHandler>();
            services.AddScoped<SetStoreAssetTargetsHandler>();

            services.AddScoped<InventoryDetailsBuilder>();
            services.AddScoped<GetInventoryStoresHandler>();
            services.AddScoped<GetInventoryPreviewHandler>();
            services.AddScoped<StartInventoryHandler>();
            services.AddScoped<GetInventoriesHandler>();
            services.AddScoped<GetInventoryByIdHandler>();
            services.AddScoped<CountInventoryHandler>();
            services.AddScoped<ReviewInventoryHandler>();
            services.AddScoped<IInventoryNotificationService, InventoryNotificationService>();

            services.AddScoped<CreateAssetHandler>();
            services.AddScoped<GetAssetsHandler>();
            services.AddScoped<GetAssetByIdHandler>();
            services.AddScoped<UpdateAssetHandler>();
            services.AddScoped<GetAssetDetailsHandler>();
            services.AddScoped<DisposeAssetHandler>();
            services.AddScoped<AssignAssetUserHandler>();
            services.AddScoped<RingAssetDeviceHandler>();
            services.AddScoped<SynchronizeMdmDevicesHandler>();
            services.AddScoped<SynchronizeMdmDevicesNowHandler>();
            services.AddScoped<GetMdmSynchronizationStatusHandler>();
            services.AddSingleton<MdmSynchronizationLock>();
            services.AddScoped<ReportBatteryStatusHandler>();
            services.AddScoped<GetAssetBatteryHandler>();

            services.AddScoped<GetStoreDashboardHandler>();

            services.AddScoped<GetEmployeeByEmployeeNumberHandler>();
            services.AddScoped<GetEmployeesHandler>();

            services.AddScoped<CreateAssetMovementHandler>();


            services.AddScoped<CreateVendorHandler>();
            services.AddScoped<GetVendorByIdHandler>();
            services.AddScoped<GetVendorsHandler>();
            services.AddScoped<UpdateVendorHandler>();
            services.AddScoped<AttachContactToVendorHandler>();
            services.AddScoped<DetachContactFromVendorHandler>();

            services.AddScoped<CreateContactHandler>();
            services.AddScoped<GetContactByIdHandler>();
            services.AddScoped<GetContactsHandler>();
            services.AddScoped<UpdateContactHandler>();
            services.AddScoped<DeleteContactHandler>();

            services.AddScoped<OpenServiceCaseHandler>();
            services.AddScoped<RequireExternalServiceHandler>();
            services.AddScoped<DispatchToExternalServiceHandler>();
            services.AddScoped<HandOverToExternalServiceHandler>();
            services.AddScoped<ConfirmReceivedByExternalServiceHandler>();
            services.AddScoped<ReturnFromExternalServiceHandler>();
            services.AddScoped<CompleteRepairAtHeadquartersHandler>();
            services.AddScoped<ResolveAfterExternalServiceReturnHandler>();
            services.AddScoped<CloseServiceCaseHandler>();
            services.AddScoped<GetServiceCasesHandler>();
            services.AddScoped<GetServiceCaseDetailsHandler>();
            services.AddScoped<DisposeServiceCaseAssetHandler>();
            
            services.AddScoped<ReconcileServiceDeskRequestHandler>();
            services.AddScoped<GetServiceDeskSyncOperationsHandler>();

            services.AddSingleton(TimeProvider.System);
            services.AddScoped<IStartOfDayAssetReportService, StartOfDayAssetReportService>();
            services.AddScoped<IEndOfDayAssetReportService, EndOfDayAssetReportService>();
            services.AddScoped<IOverdueAssetReportService, OverdueAssetReportService>();
            services.AddScoped<IStoreAssetDiscrepancyReportService, StoreAssetDiscrepancyReportService>();

            services.AddScoped<IUserAccessScopeResolver, UserAccessScopeResolver>();
            services.AddScoped<GetAssetHistoryHandler>();

            services.AddScoped<CreatePackageHandler>();
            services.AddScoped<GetPackageByIdHandler>();
            services.AddScoped<GetPackagesHandler>();
            services.AddScoped<AssignCourierHandler>();
            services.AddScoped<DispatchPackageHandler>();
            services.AddScoped<ReceivePackageHandler>();
            services.AddScoped<CancelPackageHandler>();
            services.AddScoped<AddPackageAssetHandler>();
            services.AddScoped<RemovePackageAssetHandler>();

            services.AddScoped<ResolveServiceDeskReconciliationHandler>();
            services.AddScoped<RequestServiceDeskNoteRetryHandler>();

            services.AddApplicationSettings();

            return services;
        }


    }
}
