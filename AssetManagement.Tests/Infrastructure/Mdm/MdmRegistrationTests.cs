using AssetManagement.Application.Common.Interfaces.Mdm;
using AssetManagement.Infrastructure;
using AssetManagement.Infrastructure.Mdm.Intune;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AssetManagement.Tests.Infrastructure.Mdm;

[TestClass]
public sealed class MdmRegistrationTests
{
    [TestMethod]
    public void AddInfrastructure_Should_Register_Intune_By_Default()
    {
        using var provider = BuildServices(new Dictionary<string, string?>());

        var mdmProvider = provider.GetRequiredService<IMdmProvider>();

        Assert.IsInstanceOfType<IntuneMdmProvider>(mdmProvider);
        Assert.AreEqual("Intune", mdmProvider.Name);
        Assert.IsTrue(mdmProvider.IsEnabled);
    }

    [TestMethod]
    public void AddInfrastructure_Should_Register_A_Disabled_Provider_When_Provider_Is_None()
    {
        using var provider = BuildServices(new Dictionary<string, string?> { ["Mdm:Provider"] = "None" });

        var mdmProvider = provider.GetRequiredService<IMdmProvider>();

        Assert.IsFalse(mdmProvider.IsEnabled);
    }

    [TestMethod]
    public void AddInfrastructure_Should_Throw_For_An_Unknown_Provider()
    {
        Assert.ThrowsExactly<InvalidOperationException>(() =>
            BuildServices(new Dictionary<string, string?> { ["Mdm:Provider"] = "Soti" }));
    }

    private static ServiceProvider BuildServices(Dictionary<string, string?> values)
    {
        values["ConnectionStrings:AssetManagementDatabase"] = "Server=unused;Database=unused;";
        values["MicrosoftGraphEmail:TenantId"] = "00000000-0000-0000-0000-000000000001";
        values["MicrosoftGraphEmail:ClientId"] = "00000000-0000-0000-0000-000000000002";
        values["MicrosoftGraphEmail:ClientSecret"] = "secret";
        values["MicrosoftGraphEmail:SendUserPrincipalName"] = "test@example.com";

        var configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddInfrastructure(configuration);

        return services.BuildServiceProvider();
    }
}
