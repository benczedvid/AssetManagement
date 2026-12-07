using AssetManagement.Application.Settings.Models;

namespace AssetManagement.Application.Settings.GetSettingSection;

public sealed class GetSettingSectionHandler
{
    private readonly SettingSectionResponseBuilder _builder;

    public GetSettingSectionHandler(SettingSectionResponseBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        _builder = builder;
    }

    public Task<SettingSectionResponse> HandleAsync(string sectionName, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sectionName);

        return _builder.BuildAsync(sectionName, cancellationToken);
    }
}
