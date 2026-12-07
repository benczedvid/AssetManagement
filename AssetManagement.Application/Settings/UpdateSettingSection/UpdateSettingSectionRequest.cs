using System.Text.Json;

namespace AssetManagement.Application.Settings.UpdateSettingSection;

/// <summary>
/// New values of a setting section.
/// </summary>
/// <param name="Version">The version the client loaded; the save is rejected if the settings changed since.</param>
/// <param name="Values">The new values keyed by setting key. Settings that are left out keep their value.</param>
public sealed record UpdateSettingSectionRequest(
    string Version,
    IReadOnlyDictionary<string, JsonElement> Values);
