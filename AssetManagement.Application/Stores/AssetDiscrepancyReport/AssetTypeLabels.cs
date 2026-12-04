using AssetManagement.Domain.Entities.Assets;

namespace AssetManagement.Application.Stores.AssetDiscrepancyReport;

/// <summary>
/// Hungarian asset type names, the same as the client uses.
/// </summary>
internal static class AssetTypeLabels
{
    public static string Get(AssetType assetType) => assetType switch
    {
        AssetType.DesktopComputer => "Asztali számítógép",
        AssetType.Notebook => "Notebook",
        AssetType.ThinClient => "Vékonykliens",
        AssetType.Monitor => "Monitor",
        AssetType.Printer => "Nyomtató",
        AssetType.PDT => "PDT",
        _ => "Ismeretlen"
    };
}
