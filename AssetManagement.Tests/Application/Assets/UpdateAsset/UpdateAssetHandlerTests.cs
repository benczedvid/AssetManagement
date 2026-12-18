using AssetManagement.Application.Assets;
using AssetManagement.Application.Assets.UpdateAsset;
using AssetManagement.Application.Catalog;
using AssetManagement.Domain.Entities.Catalog;
using AssetManagement.Application.Common.Authorization;
using AssetManagement.Application.Stores;
using AssetManagement.Application.Users;
using AssetManagement.Application.Vendors;
using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Domain.Entities.AssetHistories;
using AssetManagement.Tests.Builders;
using AssetManagement.Tests.Fakes;

namespace AssetManagement.Tests.Application.Assets.UpdateAsset
{
    [TestClass]
    public sealed class UpdateAssetHandlerTests
    {
        private FakeAssetRepository _assetRepository = null!;
        private FakeAssetHistoryRepository _assetHistoryRepository = null!;
        private FakeStoreRepository _storeRepository = null!;
        private FakeApplicationUserRepository _userRepository = null!;
        private FakeUserAccessScopeResolver _userAccessScopeResolver = null!;
        private FakeCurrentApplicationUserResolver _currentApplicationUserResolver = null!;
        private FakeVendorRepository _vendorRepository = null!;
        private FakeAssetCatalogRepository _catalogRepository = null!;
        private AssetModelResolver _modelResolver = null!;
        private AssetModel _defaultModel = null!;
        private UpdateAssetHandler _handler = null!;

        [TestInitialize]
        public void Initialize()
        {
            _assetRepository = new FakeAssetRepository();
            _assetHistoryRepository = new FakeAssetHistoryRepository();
            _storeRepository = new FakeStoreRepository();
            _userRepository = new FakeApplicationUserRepository();
            _userAccessScopeResolver = new FakeUserAccessScopeResolver();
            _currentApplicationUserResolver = new FakeCurrentApplicationUserResolver();
            _vendorRepository = new FakeVendorRepository();
            _catalogRepository = new FakeAssetCatalogRepository();
            _modelResolver = new AssetModelResolver(_catalogRepository);
            _defaultModel = SeedModel("Lenovo", "ThinkPad T14", AssetType.Notebook);

            var currentUser = new ApplicationUserBuilder().Build();

            _currentApplicationUserResolver.SetCurrentUser(currentUser);

            _handler = new UpdateAssetHandler(
                _assetRepository,
                _assetHistoryRepository,
                _storeRepository,
                _userRepository,
                _userAccessScopeResolver,
                _currentApplicationUserResolver,
                _vendorRepository,
                _modelResolver);
        }

        [TestMethod]
        public void Constructor_Should_Throw_When_AssetRepository_Is_Null()
        {
            var exception =
                Assert.ThrowsExactly<ArgumentNullException>(
                    () => new UpdateAssetHandler(
                        null!,
                        _assetHistoryRepository,
                        _storeRepository,
                        _userRepository,
                        _userAccessScopeResolver,
                        _currentApplicationUserResolver,
                        _vendorRepository,
                        _modelResolver));

            Assert.AreEqual("assetRepository", exception.ParamName);
        }

        [TestMethod]
        public void Constructor_Should_Throw_When_AssetHistoryRepository_Is_Null()
        {
            var exception = Assert.ThrowsExactly<ArgumentNullException>(
                    () => new UpdateAssetHandler(
                        _assetRepository,
                        null!,
                        _storeRepository,
                        _userRepository,
                        _userAccessScopeResolver,
                        _currentApplicationUserResolver,
                        _vendorRepository,
                        _modelResolver));

            Assert.AreEqual("assetHistoryRepository", exception.ParamName);
        }

        [TestMethod]
        public void Constructor_Should_Throw_When_StoreRepository_Is_Null()
        {
            var exception = Assert.ThrowsExactly<ArgumentNullException>(
                    () => new UpdateAssetHandler(
                        _assetRepository,
                        _assetHistoryRepository,
                        null!,
                        _userRepository,
                        _userAccessScopeResolver,
                        _currentApplicationUserResolver,
                        _vendorRepository,
                        _modelResolver));

            Assert.AreEqual("storeRepository", exception.ParamName);
        }

        [TestMethod]
        public void Constructor_Should_Throw_When_UserRepository_Is_Null()
        {
            var exception = Assert.ThrowsExactly<ArgumentNullException>(
                    () => new UpdateAssetHandler(
                        _assetRepository,
                        _assetHistoryRepository,
                        _storeRepository,
                        null!,
                        _userAccessScopeResolver,
                        _currentApplicationUserResolver,
                        _vendorRepository,
                        _modelResolver));

            Assert.AreEqual("userRepository", exception.ParamName);
        }

        [TestMethod]
        public void Constructor_Should_Throw_When_AccessScopeResolver_Is_Null()
        {
            var exception = Assert.ThrowsExactly<ArgumentNullException>(
                    () => new UpdateAssetHandler(
                        _assetRepository,
                        _assetHistoryRepository,
                        _storeRepository,
                        _userRepository,
                        null!,
                        _currentApplicationUserResolver,
                        _vendorRepository,
                        _modelResolver));

            Assert.AreEqual("userAccessScopeResolver", exception.ParamName);
        }

        [TestMethod]
        public void Constructor_Should_Throw_When_CurrentUserResolver_Is_Null()
        {
            var exception = Assert.ThrowsExactly<ArgumentNullException>(
                    () => new UpdateAssetHandler(
                        _assetRepository,
                        _assetHistoryRepository,
                        _storeRepository,
                        _userRepository,
                        _userAccessScopeResolver,
                        null!,
                        _vendorRepository,
                        _modelResolver));

            Assert.AreEqual("currentApplicationUserResolver", exception.ParamName);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Throw_When_Id_Is_Empty()
        {
            var request = CreateValidRequest(assignedStoreId: Guid.NewGuid());

            var exception = await Assert.ThrowsExactlyAsync<ArgumentException>(
                    () => _handler.HandleAsync(
                        Guid.Empty,
                        request,
                        CancellationToken.None));

            Assert.AreEqual("id", exception.ParamName);
            Assert.AreEqual(0, _userAccessScopeResolver.ResolveCallCount);
            Assert.AreEqual(0, _currentApplicationUserResolver.ResolveCallCount);
            Assert.AreEqual(0, _assetRepository.GetForUpdateByIdCallCount);
            Assert.AreEqual(0, _assetRepository.GetByIdAndStoreIdCallCount);
            Assert.AreEqual(0, _assetHistoryRepository.AddRangeCallCount);
            Assert.AreEqual(0, _assetRepository.SaveChangesCallCount);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Throw_When_Request_Is_Null()
        {
            var exception = await Assert.ThrowsExactlyAsync<ArgumentNullException>(
                    () => _handler.HandleAsync(
                        Guid.NewGuid(),
                        null!,
                        CancellationToken.None));

            Assert.AreEqual("request", exception.ParamName);
            Assert.AreEqual(0, _userAccessScopeResolver.ResolveCallCount);
            Assert.AreEqual(0, _currentApplicationUserResolver.ResolveCallCount);
            Assert.AreEqual(0, _assetRepository.GetForUpdateByIdCallCount);
            Assert.AreEqual(0, _assetHistoryRepository.AddRangeCallCount);
            Assert.AreEqual(0, _assetRepository.SaveChangesCallCount);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Update_Asset_For_Global_Scope()
        {
            var originalStore = new StoreBuilder()
                .WithStoreNumber("321")
                .Build();

            var targetStore = new StoreBuilder()
                .WithStoreNumber("322")
                .Build();

            var assignedUser = new ApplicationUserBuilder().WithStoreId(targetStore.Id).Build();

            var asset = new AssetBuilder()
                .WithAssetName("Original asset")
                .WithManufacturer("Original manufacturer")
                .WithModel("Original model")
                .WithSerialNumber("IMMUTABLE-SERIAL")
                .WithAssignedStoreId(originalStore.Id)
                .WithAssignedUserId(null)
                .WithAssignedVendorId(null)
                .Build();

            _assetRepository.Seed(asset);
            _storeRepository.Seed(originalStore);
            _storeRepository.Seed(targetStore);
            _userRepository.Seed(assignedUser);

            _userAccessScopeResolver.SetGlobalScope();

            var vendor = new VendorBuilder().Build();

            _vendorRepository.Seed(vendor);

            var vendorId = vendor.VendorId;

            var request = CreateValidRequest(
                assignedStoreId: targetStore.Id,
                assignedUserId: assignedUser.Id,
                assignedVendorId: vendorId);

            var response = await _handler.HandleAsync(
                asset.Id,
                request,
                CancellationToken.None);

            Assert.AreEqual(asset.Id, response.AssetId);
            Assert.AreEqual(request.AssetName, response.AssetName);
            Assert.AreEqual(request.AssetType, response.AssetType);
            // A new user from a non-headquarters store puts the asset in store use.
            Assert.AreEqual(AssetStatus.Used_In_Store, response.AssetStatus);
            Assert.AreEqual("Lenovo", response.Manufacturer);
            Assert.AreEqual("ThinkPad T14", response.Model);
            Assert.AreEqual("IMMUTABLE-SERIAL", response.SerialNumber);
            Assert.AreEqual(request.MacAddress, response.MacAddress);
            Assert.AreEqual(request.WifiMacAddress, response.WifiMacAddress);
            Assert.AreEqual(request.Imei, response.Imei);
            Assert.AreEqual(request.OperatingSystem, response.OperatingSystem);
            Assert.AreEqual(request.OperatingSystemVersion, response.OperatingSystemVersion);
            Assert.AreEqual(request.AssignedStoreId, response.AssignedStoreId);
            Assert.AreEqual(request.AssignedUserId, response.AssignedUserId);
            Assert.AreEqual(request.AssignedVendorId, response.AssignedVendorId);
            Assert.AreEqual(request.RfIdTagId, response.RfidTagId);
            Assert.AreEqual(1, _userAccessScopeResolver.ResolveCallCount);
            Assert.AreEqual(1, _currentApplicationUserResolver.ResolveCallCount);
            Assert.AreEqual(1, _assetRepository.GetForUpdateByIdCallCount);
            Assert.AreEqual(0, _assetRepository.GetByIdAndStoreIdCallCount);
            // The target store and the assigned user's store.
            Assert.AreEqual(2, _storeRepository.GetByIdCallCount);
            Assert.AreEqual(1, _userRepository.GetByIdCallCount);
            Assert.AreEqual(1, _assetHistoryRepository.AddRangeCallCount);
            Assert.IsTrue(_assetHistoryRepository.AssetHistories.Count > 0);
            Assert.AreEqual(1, _assetRepository.SaveChangesCallCount);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Create_History_For_Changed_AssetName()
        {
            var store = new StoreBuilder().Build();

            var asset = new AssetBuilder()
                .WithAssetName("Original asset")
                .WithAssignedStoreId(store.Id)
                .Build();

            _assetRepository.Seed(asset);
            _storeRepository.Seed(store);
            _userAccessScopeResolver.SetGlobalScope();

            var request = CreateValidRequest(assignedStoreId: store.Id);

            await _handler.HandleAsync(
                asset.Id,
                request,
                CancellationToken.None);

            var history = _assetHistoryRepository.AssetHistories.Single(
                    item =>
                        item.PropertyName ==
                        nameof(Asset.AssetName));

            Assert.AreEqual("Updated", history.Action);
            Assert.AreEqual("Original asset", history.OldValue);
            Assert.AreEqual(request.AssetName, history.NewValue);
            Assert.AreEqual(asset.Id, history.AssetId);
            Assert.AreNotEqual(Guid.Empty, history.ChangedByUserId);
            Assert.IsFalse(string.IsNullOrWhiteSpace(history.ChangedByUserName));
            Assert.AreEqual(DateTimeKind.Utc, history.ChangedAtUtc.Kind);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Update_Asset_For_Matching_Store_Scope()
        {
            var store = new StoreBuilder().Build();

            var asset = new AssetBuilder()
                .WithAssignedStoreId(store.Id)
                .WithAssignedUserId(null)
                .Build();

            _assetRepository.Seed(asset);
            _storeRepository.Seed(store);

            _userAccessScopeResolver.SetStoreScope(store.Id);

            var request = CreateValidRequest(
                assignedStoreId: store.Id,
                assignedUserId: null);

            var response = await _handler.HandleAsync(
                asset.Id,
                request,
                CancellationToken.None);

            Assert.AreEqual(asset.Id, response.AssetId);
            Assert.AreEqual(store.Id, response.AssignedStoreId);
            Assert.AreEqual(0, _assetRepository.GetForUpdateByIdCallCount);
            Assert.AreEqual(1, _assetRepository.GetByIdAndStoreIdCallCount);
            Assert.AreEqual(asset.Id, _assetRepository.LastRequestedAssetId);
            Assert.AreEqual(store.Id, _assetRepository.LastRequestedStoreId);
            Assert.AreEqual(1, _currentApplicationUserResolver.ResolveCallCount);
            Assert.AreEqual(1, _assetRepository.SaveChangesCallCount);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Trim_Updated_Text_Values()
        {
            var store = new StoreBuilder().Build();

            var asset = new AssetBuilder()
                .WithAssignedStoreId(store.Id)
                .WithAssignedUserId(null)
                .Build();

            _assetRepository.Seed(asset);
            _storeRepository.Seed(store);

            _userAccessScopeResolver.SetGlobalScope();

            var request = CreateValidRequest(assignedStoreId: store.Id) with
                {
                    AssetName = "  Updated asset  ",
                    MacAddress = "  A1:B2:C3:D4:E5:F6  ",
                    WifiMacAddress = "  F6:E5:D4:C3:B2:A1  ",
                    Imei = "  123456789123456  ",
                    OperatingSystem = "  Windows  ",
                    OperatingSystemVersion = "  24H2  ",
                    RfIdTagId = "  RFID-001  "
                };

            var response = await _handler.HandleAsync(
                asset.Id,
                request,
                CancellationToken.None);

            Assert.AreEqual("Updated asset", response.AssetName);
            Assert.AreEqual("Lenovo", response.Manufacturer);
            Assert.AreEqual("ThinkPad T14", response.Model);
            Assert.AreEqual("A1:B2:C3:D4:E5:F6", response.MacAddress);
            Assert.AreEqual("F6:E5:D4:C3:B2:A1", response.WifiMacAddress);
            Assert.AreEqual("123456789123456", response.Imei);
            Assert.AreEqual("Windows", response.OperatingSystem);
            Assert.AreEqual("24H2", response.OperatingSystemVersion);
            Assert.AreEqual("RFID-001", response.RfidTagId);

            var assetNameHistory = _assetHistoryRepository.AssetHistories.Single(
                    history =>
                        history.PropertyName == nameof(Asset.AssetName));

            Assert.AreEqual("Updated asset", assetNameHistory.NewValue);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Allow_Null_Optional_Values()
        {
            var store = new StoreBuilder().Build();

            var asset = new AssetBuilder()
                .WithAssignedStoreId(store.Id)
                .WithAssignedUserId(Guid.NewGuid())
                .WithAssignedVendorId(Guid.NewGuid())
                .Build();

            _assetRepository.Seed(asset);
            _storeRepository.Seed(store);

            _userAccessScopeResolver.SetGlobalScope();

            var request = CreateValidRequest(assignedStoreId: store.Id) with
                {
                    AssignedUserId = null,
                    AssignedVendorId = null,
                    MacAddress = null,
                    WifiMacAddress = null,
                    Imei = null,
                    OperatingSystem = null,
                    OperatingSystemVersion = null,
                    RfIdTagId = null
                };

            var response = await _handler.HandleAsync(
                asset.Id,
                request,
                CancellationToken.None);

            Assert.IsNull(response.AssignedUserId);
            Assert.IsNull(response.AssignedVendorId);
            Assert.IsNull(response.MacAddress);
            Assert.IsNull(response.WifiMacAddress);
            Assert.IsNull(response.Imei);
            Assert.IsNull(response.OperatingSystem);
            Assert.IsNull(response.OperatingSystemVersion);
            Assert.IsNull(response.RfidTagId);
            Assert.AreEqual(0, _userRepository.GetByIdCallCount);
            Assert.AreEqual(1, _assetHistoryRepository.AddRangeCallCount);
            Assert.AreEqual(1, _assetRepository.SaveChangesCallCount);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Assign_Vendor_When_VendorId_Is_Provided()
        {
            var store = new StoreBuilder().Build();

            var asset = new AssetBuilder()
                .WithAssignedStoreId(store.Id)
                .WithAssignedVendorId(null)
                .Build();

            _assetRepository.Seed(asset);
            _storeRepository.Seed(store);
            _userAccessScopeResolver.SetGlobalScope();

            var vendor = new VendorBuilder().Build();

            _vendorRepository.Seed(vendor);

            var vendorId = vendor.VendorId;

            var request = CreateValidRequest(
                assignedStoreId: store.Id,
                assignedVendorId: vendorId);

            var response = await _handler.HandleAsync(
                asset.Id,
                request,
                CancellationToken.None);

            Assert.AreEqual(vendorId, asset.AssignedVendorId);
            Assert.AreEqual(vendorId, response.AssignedVendorId);

            var history = _assetHistoryRepository.AssetHistories.Single(
                    item =>
                        item.PropertyName == nameof(Asset.AssignedVendorId));

            Assert.IsNull(history.OldValue);
            Assert.AreEqual(vendorId.ToString(), history.NewValue);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Remove_Vendor_When_VendorId_Is_Null()
        {
            var store = new StoreBuilder().Build();

            var originalVendorId = Guid.NewGuid();

            var asset = new AssetBuilder()
                .WithAssignedStoreId(store.Id)
                .WithAssignedVendorId(originalVendorId)
                .Build();

            _assetRepository.Seed(asset);
            _storeRepository.Seed(store);
            _userAccessScopeResolver.SetGlobalScope();

            var request = CreateValidRequest(
                assignedStoreId: store.Id,
                assignedVendorId: null);

            var response = await _handler.HandleAsync(
                asset.Id,
                request,
                CancellationToken.None);

            Assert.IsNull(asset.AssignedVendorId);
            Assert.IsNull(response.AssignedVendorId);

            var history = _assetHistoryRepository.AssetHistories.Single(
                    item =>
                        item.PropertyName == nameof(Asset.AssignedVendorId));

            Assert.AreEqual(originalVendorId.ToString(), history.OldValue);
            Assert.IsNull(history.NewValue);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Not_Change_SerialNumber()
        {
            const string originalSerialNumber = "SERIAL-001";

            var store = new StoreBuilder().Build();

            var asset = new AssetBuilder()
                .WithSerialNumber(originalSerialNumber)
                .WithAssignedStoreId(store.Id)
                .Build();

            _assetRepository.Seed(asset);
            _storeRepository.Seed(store);
            _userAccessScopeResolver.SetGlobalScope();

            var request = CreateValidRequest(assignedStoreId: store.Id);

            var response = await _handler.HandleAsync(
                asset.Id,
                request,
                CancellationToken.None);

            Assert.AreEqual(originalSerialNumber, asset.SerialNumber);
            Assert.AreEqual(originalSerialNumber, response.SerialNumber);
            Assert.IsFalse(_assetHistoryRepository.AssetHistories.Any(
                    history =>
                        history.PropertyName == nameof(Asset.SerialNumber)));
        }

        [TestMethod]
        public async Task HandleAsync_Should_Not_Create_WarrantyHistory_When_Date_Did_Not_Change()
        {
            var store = new StoreBuilder().Build();
            var warrantyEndDate = new DateOnly(2029, 12, 31);
            var asset = new AssetBuilder()
                .WithAssignedStoreId(store.Id)
                .WithAssignedUserId(null)
                .WithAssignedVendorId(null)
                .WithWarrantyEndDate(warrantyEndDate)
                .Build();

            _assetRepository.Seed(asset);
            _storeRepository.Seed(store);
            _userAccessScopeResolver.SetGlobalScope();

            var request = new UpdateAssetRequest(
                AssetName: asset.AssetName,
                AssetType: asset.AssetType,
                AssetStatus: asset.AssetStatus,
                AssetModelId: SeedModel(asset.Manufacturer, asset.Model, asset.AssetType).Id,
                MacAddress: asset.MacAddress,
                WifiMacAddress: asset.WiFiMacAddress,
                Imei: asset.Imei,
                OperatingSystem: asset.OperatingSystem,
                OperatingSystemVersion: asset.OperatingSystemVersion,
                AssignedStoreId: asset.AssignedStoreId,
                AssignedUserId: asset.AssignedUserId,
                AssignedVendorId: asset.AssignedVendorId,
                RfIdTagId: asset.RfidTagId,
                WarrantyEndDate: warrantyEndDate);

            await _handler.HandleAsync(asset.Id, request, CancellationToken.None);

            Assert.IsFalse(_assetHistoryRepository.AssetHistories.Any(
                    item => item.PropertyName == nameof(Asset.WarrantyEndDate)));
        }

        [TestMethod]
        public async Task HandleAsync_Should_Throw_When_Asset_Does_Not_Exist_For_Global_Scope()
        {
            var assetId = Guid.NewGuid();

            _userAccessScopeResolver.SetGlobalScope();

            var request = CreateValidRequest(assignedStoreId: Guid.NewGuid());

            var exception = await Assert.ThrowsExactlyAsync<AssetNotFoundException>(
                    () => _handler.HandleAsync(
                        assetId,
                        request,
                        CancellationToken.None));

            Assert.AreEqual(assetId, exception.Id);
            Assert.AreEqual(1, _assetRepository.GetForUpdateByIdCallCount);
            Assert.AreEqual(0, _storeRepository.GetByIdCallCount);
            Assert.AreEqual(0, _userRepository.GetByIdCallCount);
            Assert.AreEqual(0, _assetHistoryRepository.AddRangeCallCount);
            Assert.AreEqual(0, _assetRepository.SaveChangesCallCount);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Throw_When_Asset_Is_In_Different_Store()
        {
            var assetStoreId = Guid.NewGuid();
            var currentUserStoreId = Guid.NewGuid();

            var asset = new AssetBuilder()
                .WithAssignedStoreId(assetStoreId)
                .Build();

            _assetRepository.Seed(asset);
            _userAccessScopeResolver.SetStoreScope(currentUserStoreId);

            var request = CreateValidRequest(assignedStoreId: currentUserStoreId);

            var exception = await Assert.ThrowsExactlyAsync<AssetNotFoundException>(
                    () => _handler.HandleAsync(
                        asset.Id,
                        request,
                        CancellationToken.None));

            Assert.AreEqual(asset.Id, exception.Id);
            Assert.AreEqual(0, _assetRepository.GetForUpdateByIdCallCount);
            Assert.AreEqual(1, _assetRepository.GetByIdAndStoreIdCallCount);
            Assert.AreEqual(0, _storeRepository.GetByIdCallCount);
            Assert.AreEqual(0, _assetHistoryRepository.AddRangeCallCount);
            Assert.AreEqual(0, _assetRepository.SaveChangesCallCount);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Throw_When_Store_Scope_Has_No_StoreId()
        {
            _userAccessScopeResolver.SetScope(
                new UserAccessScope(
                    CanAccessAllStores: false,
                    StoreId: null));

            var request = CreateValidRequest(assignedStoreId: Guid.NewGuid());

            var exception = await Assert.ThrowsExactlyAsync<InvalidOperationException>(
                    () => _handler.HandleAsync(
                        Guid.NewGuid(),
                        request,
                        CancellationToken.None));

            Assert.AreEqual("The current user does not have a valid store assignment.", exception.Message);
            Assert.AreEqual(0, _assetRepository.GetForUpdateByIdCallCount);
            Assert.AreEqual(0, _assetRepository.GetByIdAndStoreIdCallCount);
            Assert.AreEqual(0, _assetHistoryRepository.AddRangeCallCount);
            Assert.AreEqual(0, _assetRepository.SaveChangesCallCount);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Throw_When_Target_Store_Does_Not_Exist()
        {
            var originalStoreId = Guid.NewGuid();

            var asset = new AssetBuilder()
                .WithAssetName("Original asset")
                .WithAssignedStoreId(originalStoreId)
                .Build();

            _assetRepository.Seed(asset);
            _userAccessScopeResolver.SetGlobalScope();

            var unknownStoreId = Guid.NewGuid();

            var request = CreateValidRequest(assignedStoreId: unknownStoreId);

            await Assert.ThrowsExactlyAsync<StoreNotFoundException>(
                () => _handler.HandleAsync(
                    asset.Id,
                    request,
                    CancellationToken.None));

            Assert.AreEqual("Original asset", asset.AssetName);
            Assert.AreEqual(originalStoreId, asset.AssignedStoreId);
            Assert.AreEqual(0, _userRepository.GetByIdCallCount);
            Assert.AreEqual(0, _assetHistoryRepository.AddRangeCallCount);
            Assert.AreEqual(0, _assetRepository.SaveChangesCallCount);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Throw_When_Assigned_User_Does_Not_Exist()
        {
            var store = new StoreBuilder().Build();

            var asset = new AssetBuilder()
                .WithAssetName("Original asset")
                .WithAssignedStoreId(store.Id)
                .WithAssignedUserId(null)
                .Build();

            _assetRepository.Seed(asset);
            _storeRepository.Seed(store);
            _userAccessScopeResolver.SetGlobalScope();

            var request = CreateValidRequest(assignedStoreId: store.Id, assignedUserId: Guid.NewGuid());

            await Assert.ThrowsExactlyAsync<ApplicationUserNotFoundException>(
                () => _handler.HandleAsync(
                    asset.Id,
                    request,
                    CancellationToken.None));

            Assert.AreEqual("Original asset", asset.AssetName);
            Assert.IsNull(asset.AssignedUserId);
            Assert.AreEqual(1, _storeRepository.GetByIdCallCount);
            Assert.AreEqual(1, _userRepository.GetByIdCallCount);
            Assert.AreEqual(0, _assetHistoryRepository.AddRangeCallCount);
            Assert.AreEqual(0, _assetRepository.SaveChangesCallCount);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Throw_When_Assigned_Vendor_Does_Not_Exist()
        {
            var store = new StoreBuilder().Build();

            var asset = new AssetBuilder()
                .WithAssetName("Original asset")
                .WithAssignedStoreId(store.Id)
                .WithAssignedVendorId(null)
                .Build();

            _assetRepository.Seed(asset);
            _storeRepository.Seed(store);
            _userAccessScopeResolver.SetGlobalScope();

            var vendorId = Guid.NewGuid();
            var request = CreateValidRequest(assignedStoreId: store.Id, assignedVendorId: vendorId);

            var exception = await Assert.ThrowsExactlyAsync<VendorNotFoundException>(
                () => _handler.HandleAsync(
                    asset.Id,
                    request,
                    CancellationToken.None));

            Assert.AreEqual(vendorId, exception.Id);
            Assert.AreEqual("Original asset", asset.AssetName);
            Assert.IsNull(asset.AssignedVendorId);
            Assert.AreEqual(1, _vendorRepository.GetByIdCallCount);
            Assert.AreEqual(0, _assetHistoryRepository.AddRangeCallCount);
            Assert.AreEqual(0, _assetRepository.SaveChangesCallCount);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Propagate_Domain_Validation_Error()
        {
            var store = new StoreBuilder().Build();

            var asset = new AssetBuilder()
                .WithAssetName("Original asset")
                .WithAssignedStoreId(store.Id)
                .Build();

            _assetRepository.Seed(asset);
            _storeRepository.Seed(store);
            _userAccessScopeResolver.SetGlobalScope();

            var request =  CreateValidRequest(assignedStoreId: store.Id) with { AssetName = " " };

            var exception =
                await Assert.ThrowsExactlyAsync<ArgumentException>(
                    () => _handler.HandleAsync(
                        asset.Id,
                        request,
                        CancellationToken.None));

            Assert.AreEqual("assetName", exception.ParamName);
            Assert.AreEqual("Original asset", asset.AssetName);
            Assert.AreEqual(0, _assetHistoryRepository.AddRangeCallCount);
            Assert.AreEqual(0, _assetRepository.SaveChangesCallCount);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Set_Central_Use_When_New_User_Is_In_Headquarters()
        {
            var store = new StoreBuilder().Build();
            var headquarters = new StoreBuilder().WithStoreNumber("999").Build();
            var user = new ApplicationUserBuilder().AsCentralUser().WithStoreId(headquarters.Id).Build();
            var asset = new AssetBuilder()
                .WithAssignedStoreId(store.Id)
                .WithAssignedUserId(null)
                .WithAssetStatus(AssetStatus.In_HQ)
                .Build();

            _assetRepository.Seed(asset);
            _storeRepository.Seed(store);
            _storeRepository.Seed(headquarters);
            _userRepository.Seed(user);
            _userAccessScopeResolver.SetGlobalScope();

            var request = CreateValidRequest(assignedStoreId: store.Id, assignedUserId: user.Id) with
            {
                AssetStatus = AssetStatus.In_HQ
            };

            await _handler.HandleAsync(asset.Id, request, CancellationToken.None);

            Assert.AreEqual(user.Id, asset.AssignedUserId);
            Assert.AreEqual(AssetStatus.Used_In_HQ, asset.AssetStatus);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Keep_Requested_Status_When_User_Does_Not_Change()
        {
            var store = new StoreBuilder().Build();
            var user = new ApplicationUserBuilder().WithStoreId(store.Id).Build();
            var asset = new AssetBuilder()
                .WithAssignedStoreId(store.Id)
                .WithAssignedUserId(user.Id)
                .WithAssetStatus(AssetStatus.Used_In_Store)
                .Build();

            _assetRepository.Seed(asset);
            _storeRepository.Seed(store);
            _userRepository.Seed(user);
            _userAccessScopeResolver.SetGlobalScope();

            var request = CreateValidRequest(assignedStoreId: store.Id, assignedUserId: user.Id) with
            {
                AssetStatus = AssetStatus.In_Store
            };

            await _handler.HandleAsync(asset.Id, request, CancellationToken.None);

            Assert.AreEqual(AssetStatus.In_Store, asset.AssetStatus);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Keep_Requested_Status_When_User_Is_Removed()
        {
            var store = new StoreBuilder().Build();
            var user = new ApplicationUserBuilder().WithStoreId(store.Id).Build();
            var asset = new AssetBuilder()
                .WithAssignedStoreId(store.Id)
                .WithAssignedUserId(user.Id)
                .WithAssetStatus(AssetStatus.Used_In_Store)
                .Build();

            _assetRepository.Seed(asset);
            _storeRepository.Seed(store);
            _userRepository.Seed(user);
            _userAccessScopeResolver.SetGlobalScope();

            var request = CreateValidRequest(assignedStoreId: store.Id, assignedUserId: null) with
            {
                AssetStatus = AssetStatus.Used_In_Store
            };

            await _handler.HandleAsync(asset.Id, request, CancellationToken.None);

            Assert.IsNull(asset.AssignedUserId);
            Assert.AreEqual(AssetStatus.Used_In_Store, asset.AssetStatus);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Forward_CancellationToken_For_Global_Scope()
        {
            var store = new StoreBuilder().Build();
            var user = new ApplicationUserBuilder().WithStoreId(store.Id).Build();
            var asset = new AssetBuilder()
                .WithAssignedStoreId(store.Id)
                .Build();

            _assetRepository.Seed(asset);
            _storeRepository.Seed(store);
            _userRepository.Seed(user);

            _userAccessScopeResolver.SetGlobalScope();

            var request = CreateValidRequest(assignedStoreId: store.Id, assignedUserId: user.Id);
            using var cancellationTokenSource = new CancellationTokenSource();
            var cancellationToken = cancellationTokenSource.Token;

            await _handler.HandleAsync(
                asset.Id,
                request,
                cancellationToken);

            Assert.AreEqual(cancellationToken, _userAccessScopeResolver.LastCancellationToken);
            Assert.AreEqual(cancellationToken, _currentApplicationUserResolver.LastCancellationToken);
            Assert.AreEqual(cancellationToken, _assetRepository.LastGetForUpdateByIdCancellationToken);
            Assert.AreEqual(cancellationToken, _storeRepository.LastGetByIdCancellationToken);
            Assert.AreEqual(cancellationToken, _userRepository.LastGetByIdCancellationToken);
            Assert.AreEqual(1, _assetHistoryRepository.AddRangeCallCount);
            Assert.AreEqual(cancellationToken, _assetHistoryRepository.LastAddRangeCancellationToken);
            Assert.AreEqual(cancellationToken, _assetRepository.LastSaveChangesCancellationToken);
        }

        [TestMethod]
        public async Task HandleAsync_Should_Forward_CancellationToken_For_Store_Scope()
        {
            var store = new StoreBuilder().Build();

            var asset = new AssetBuilder()
                .WithAssignedStoreId(store.Id)
                .WithAssignedUserId(null)
                .Build();

            _assetRepository.Seed(asset);
            _storeRepository.Seed(store);

            _userAccessScopeResolver.SetStoreScope(store.Id);

            var request = CreateValidRequest(assignedStoreId: store.Id, assignedUserId: null);
            using var cancellationTokenSource = new CancellationTokenSource();
            var cancellationToken =  cancellationTokenSource.Token;

            await _handler.HandleAsync(
                asset.Id,
                request,
                cancellationToken);

            Assert.AreEqual(cancellationToken, _userAccessScopeResolver.LastCancellationToken);
            Assert.AreEqual(cancellationToken, _currentApplicationUserResolver.LastCancellationToken);
            Assert.AreEqual(cancellationToken, _assetRepository.LastGetByIdAndStoreIdCancellationToken);
            Assert.AreEqual(cancellationToken, _storeRepository.LastGetByIdCancellationToken);
            Assert.AreEqual(1, _assetHistoryRepository.AddRangeCallCount);
            Assert.AreEqual(cancellationToken, _assetHistoryRepository.LastAddRangeCancellationToken);
            Assert.AreEqual(cancellationToken, _assetRepository.LastSaveChangesCancellationToken);
        }

        private AssetModel SeedModel(string manufacturerName, string modelName, AssetType assetType)
        {
            var manufacturer = _catalogRepository.Manufacturers.SingleOrDefault(item => item.Name == manufacturerName)
                ?? _catalogRepository.SeedManufacturer(manufacturerName);

            return _catalogRepository.SeedModel(manufacturer, assetType, modelName);
        }

        private UpdateAssetRequest CreateValidRequest(
            Guid assignedStoreId,
            Guid? assignedUserId = null,
            Guid? assignedVendorId = null)
        {
            return new UpdateAssetRequest(
                AssetName: "HUHQLAP9999",
                AssetType: AssetType.Notebook,
                AssetStatus: AssetStatus.In_HQ,
                AssetModelId: _defaultModel.Id,
                MacAddress: "74:5D:22:3A:76:C7",
                WifiMacAddress: "00:00:00:00:00:00",
                Imei: "123456789123456",
                OperatingSystem: "Windows",
                OperatingSystemVersion: "24H2",
                AssignedStoreId: assignedStoreId,
                AssignedUserId: assignedUserId,
                AssignedVendorId: assignedVendorId,
                RfIdTagId: "RFID-HUHQLAP9999",
                WarrantyEndDate: null);
        }
    }
}