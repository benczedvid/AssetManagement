using AssetManagement.Application.Settings.GetSettingSection;
using AssetManagement.Application.Settings.Models;

namespace AssetManagement.Application.Settings.GetSettingSections;

public sealed class GetSettingSectionsHandler
{
    private readonly SettingSectionResponseBuilder _builder;

    public GetSettingSectionsHandler(SettingSectionResponseBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        _builder = builder;
    }

    public Task<IReadOnlyList<SettingSectionSummaryResponse>> HandleAsync(CancellationToken cancellationToken) =>
        _builder.BuildSummariesAsync(cancellationToken);
}
