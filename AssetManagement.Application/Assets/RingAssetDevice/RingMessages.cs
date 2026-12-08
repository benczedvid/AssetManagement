using AssetManagement.Application.Common.Interfaces.Mdm;

namespace AssetManagement.Application.Assets.RingAssetDevice;

/// <summary>
/// The user-facing messages of the ring outcomes.
/// </summary>
internal static class RingMessages
{
    public const string NotConfigured = "Az MDM integráció nincs beállítva, ezért az eszköz nem csöngethető.";

    public const string DeviceNotFound =
        "Az eszköz nem található az MDM rendszerben (gyári szám és IMEI alapján sem).";

    public static string Sent(string? deviceName) =>
        string.IsNullOrWhiteSpace(deviceName)
            ? "A csöngetés elküldve. Az eszköz a parancs megérkezésekor szólal meg."
            : $"A csöngetés elküldve a(z) {deviceName} eszköznek. Az eszköz a parancs megérkezésekor szólal meg.";

    public static string NotSupported(MdmRingAvailability availability) => availability switch
    {
        MdmRingAvailability.UnsupportedPlatform =>
            "Ez az eszköz nem csöngethető: az MDM rendszer ezen a platformon (pl. Windows) nem támogatja a csöngetést.",
        MdmRingAvailability.NotCorporateOwned =>
            "Ez az eszköz nem csöngethető: csak céges tulajdonú eszköz csöngethető.",
        MdmRingAvailability.NotSupervised =>
            "Ez az eszköz nem csöngethető: iOS/iPadOS eszköz csak felügyelt (supervised) módban csöngethető.",
        MdmRingAvailability.LostModeRequired =>
            "Ez az eszköz csak elveszett módban (Lost Mode) csöngethető. Kapcsold be az Intune-ban, majd próbáld újra.",
        _ => "Ez az eszköz nem csöngethető."
    };

    public static string Failed(int? statusCode) => statusCode switch
    {
        401 or 403 =>
            "Az MDM rendszer elutasította a kérést. Ellenőrizni kell az alkalmazás jogosultságait.",
        429 =>
            "Az MDM rendszer túl sok kérést kapott. Próbáld újra néhány perc múlva.",
        null =>
            "Az MDM rendszer nem érhető el. Próbáld újra később.",
        _ =>
            $"Az MDM rendszer hibát jelzett (HTTP {statusCode}). Próbáld újra később."
    };
}
