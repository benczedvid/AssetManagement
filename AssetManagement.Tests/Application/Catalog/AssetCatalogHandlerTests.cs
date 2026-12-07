using AssetManagement.Application.Catalog;
using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Tests.Fakes;

namespace AssetManagement.Tests.Application.Catalog;

[TestClass]
public sealed class AssetCatalogHandlerTests
{
    private FakeAssetCatalogRepository _repository = null!;
    private AssetCatalogCommandHandler _commands = null!;
    private AssetCatalogQueryHandler _queries = null!;
    private AssetModelResolver _resolver = null!;

    [TestInitialize]
    public void Initialize()
    {
        _repository = new FakeAssetCatalogRepository();
        _commands = new AssetCatalogCommandHandler(_repository);
        _queries = new AssetCatalogQueryHandler(_repository);
        _resolver = new AssetModelResolver(_repository);
    }

    [TestMethod]
    public async Task GetManufacturers_For_Category_Should_Return_Only_Manufacturers_With_Active_Model_In_It()
    {
        var hp = _repository.SeedManufacturer("HP");
        var dell = _repository.SeedManufacturer("Dell");
        var lenovo = _repository.SeedManufacturer("Lenovo");
        var archived = _repository.SeedManufacturer("Fujitsu", isActive: false);
        _repository.SeedModel(hp, AssetType.Notebook, "EliteBook 840 G10");
        _repository.SeedModel(dell, AssetType.Monitor, "P2422H");
        _repository.SeedModel(lenovo, AssetType.Notebook, "ThinkPad T14", isActive: false);
        _repository.SeedModel(archived, AssetType.Notebook, "Lifebook");

        var result = await _queries.GetManufacturersAsync(AssetType.Notebook, includeArchived: false);

        CollectionAssert.AreEqual(new[] { "HP" }, result.Select(item => item.Name).ToArray());
    }

    [TestMethod]
    public async Task GetManufacturers_With_Archived_Should_Return_All()
    {
        _repository.SeedManufacturer("HP");
        _repository.SeedManufacturer("Fujitsu", isActive: false);

        var result = await _queries.GetManufacturersAsync(null, includeArchived: true);

        Assert.HasCount(2, result);
    }

    [TestMethod]
    public async Task GetModels_Should_Filter_By_Category_And_Manufacturer()
    {
        var hp = _repository.SeedManufacturer("HP");
        var dell = _repository.SeedManufacturer("Dell");
        _repository.SeedModel(hp, AssetType.Notebook, "EliteBook 840 G10");
        _repository.SeedModel(hp, AssetType.Notebook, "ProBook 450 G10");
        _repository.SeedModel(hp, AssetType.Monitor, "E24 G5");
        _repository.SeedModel(hp, AssetType.Notebook, "EliteBook 840 G5", isActive: false);
        _repository.SeedModel(dell, AssetType.Notebook, "Latitude 5440");

        var result = await _queries.GetModelsAsync(AssetType.Notebook, hp.Id, includeArchived: false);

        CollectionAssert.AreEqual(
            new[] { "EliteBook 840 G10", "ProBook 450 G10" },
            result.Select(item => item.Name).ToArray());
    }

    [TestMethod]
    public async Task GetModels_Should_Reject_Unknown_Category()
    {
        await Assert.ThrowsExactlyAsync<ArgumentException>(
            () => _queries.GetModelsAsync(AssetType.Unknown, null, includeArchived: false));
    }

    [TestMethod]
    public async Task CreateManufacturer_Should_Reject_Name_That_Differs_Only_In_Case()
    {
        _repository.SeedManufacturer("HP");

        await Assert.ThrowsExactlyAsync<AssetCatalogConflictException>(
            () => _commands.CreateManufacturerAsync(new SaveManufacturerRequest("  hp ")));
        Assert.HasCount(1, _repository.Manufacturers);
    }

    [TestMethod]
    public async Task CreateManufacturer_Should_Save_New_Manufacturer()
    {
        var result = await _commands.CreateManufacturerAsync(new SaveManufacturerRequest("Zebra"));

        Assert.AreEqual("Zebra", result.Name);
        Assert.IsTrue(result.IsActive);
        Assert.AreEqual(1, _repository.SaveChangesCallCount);
    }

    [TestMethod]
    public async Task RenameManufacturer_Should_Refresh_Asset_Names()
    {
        var hp = _repository.SeedManufacturer("Hp");

        var result = await _commands.RenameManufacturerAsync(hp.Id, new SaveManufacturerRequest("HP"));

        Assert.AreEqual("HP", result.Name);
        CollectionAssert.AreEqual(new (Guid?, Guid?)[] { (hp.Id, null) }, _repository.RefreshCalls);
    }

    [TestMethod]
    public async Task RenameManufacturer_Should_Throw_When_Not_Found()
    {
        await Assert.ThrowsExactlyAsync<ManufacturerNotFoundException>(
            () => _commands.RenameManufacturerAsync(Guid.NewGuid(), new SaveManufacturerRequest("HP")));
    }

    [TestMethod]
    public async Task ArchiveManufacturer_Should_Deactivate_It()
    {
        var hp = _repository.SeedManufacturer("HP");

        var result = await _commands.SetManufacturerActiveAsync(hp.Id, isActive: false);

        Assert.IsFalse(result.IsActive);
    }

    [TestMethod]
    public async Task CreateModel_Should_Reject_Duplicate_Name_Within_Manufacturer()
    {
        var hp = _repository.SeedManufacturer("HP");
        _repository.SeedModel(hp, AssetType.Notebook, "EliteBook 840 G10");

        await Assert.ThrowsExactlyAsync<AssetCatalogConflictException>(
            () => _commands.CreateModelAsync(new CreateAssetModelRequest(hp.Id, AssetType.Monitor, "elitebook 840 g10")));
    }

    [TestMethod]
    public async Task CreateModel_Should_Allow_Same_Name_At_Another_Manufacturer()
    {
        var hp = _repository.SeedManufacturer("HP");
        var dell = _repository.SeedManufacturer("Dell");
        _repository.SeedModel(hp, AssetType.Monitor, "24");

        var result = await _commands.CreateModelAsync(new CreateAssetModelRequest(dell.Id, AssetType.Monitor, "24"));

        Assert.AreEqual(dell.Id, result.ManufacturerId);
        Assert.AreEqual(AssetType.Monitor, result.AssetType);
    }

    [TestMethod]
    public async Task CreateModel_Should_Reject_Archived_Manufacturer()
    {
        var fujitsu = _repository.SeedManufacturer("Fujitsu", isActive: false);

        await Assert.ThrowsExactlyAsync<AssetCatalogConflictException>(
            () => _commands.CreateModelAsync(new CreateAssetModelRequest(fujitsu.Id, AssetType.Notebook, "Lifebook")));
    }

    [TestMethod]
    public async Task UpdateModel_Should_Not_Change_Category_While_Assets_Use_It()
    {
        var hp = _repository.SeedManufacturer("HP");
        var model = _repository.SeedModel(hp, AssetType.Notebook, "EliteBook 840 G10");
        _repository.AssetCounts[model.Id] = 3;

        await Assert.ThrowsExactlyAsync<AssetCatalogConflictException>(
            () => _commands.UpdateModelAsync(model.Id, new UpdateAssetModelRequest(AssetType.Monitor, "EliteBook 840 G10")));
        Assert.AreEqual(AssetType.Notebook, model.AssetType);
    }

    [TestMethod]
    public async Task UpdateModel_Should_Change_Category_Of_Unused_Model_And_Refresh_Names_On_Rename()
    {
        var hp = _repository.SeedManufacturer("HP");
        var model = _repository.SeedModel(hp, AssetType.Notebook, "E24 G5");

        var result = await _commands.UpdateModelAsync(model.Id, new UpdateAssetModelRequest(AssetType.Monitor, "E24 G5 FHD"));

        Assert.AreEqual(AssetType.Monitor, result.AssetType);
        Assert.AreEqual("E24 G5 FHD", result.Name);
        CollectionAssert.AreEqual(new (Guid?, Guid?)[] { (null, model.Id) }, _repository.RefreshCalls);
    }

    [TestMethod]
    public async Task Resolver_Should_Reject_Model_Of_Another_Category()
    {
        var model = _repository.SeedModel(_repository.SeedManufacturer("Dell"), AssetType.Monitor, "P2422H");

        await Assert.ThrowsExactlyAsync<AssetModelNotSelectableException>(
            () => _resolver.ResolveAsync(model.Id, AssetType.Notebook, currentModelId: null));
    }

    [TestMethod]
    public async Task Resolver_Should_Reject_Archived_Model_For_New_Choice_But_Keep_Current_One()
    {
        var model = _repository.SeedModel(_repository.SeedManufacturer("HP"), AssetType.Notebook, "EliteBook 840 G5", isActive: false);

        await Assert.ThrowsExactlyAsync<AssetModelNotSelectableException>(
            () => _resolver.ResolveAsync(model.Id, AssetType.Notebook, currentModelId: null));

        var kept = await _resolver.ResolveAsync(model.Id, AssetType.Notebook, currentModelId: model.Id);
        Assert.AreSame(model, kept);
    }

    [TestMethod]
    public async Task Resolver_Should_Throw_When_Model_Does_Not_Exist()
    {
        await Assert.ThrowsExactlyAsync<AssetModelNotFoundException>(
            () => _resolver.ResolveAsync(Guid.NewGuid(), AssetType.Notebook, currentModelId: null));
    }
}
