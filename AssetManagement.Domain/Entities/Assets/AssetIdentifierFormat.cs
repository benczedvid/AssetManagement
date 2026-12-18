using System.Text.RegularExpressions;
using AssetManagement.Domain.Entities.Assets.Exceptions;

namespace AssetManagement.Domain.Entities.Assets;

/// <summary>
/// Validates and normalizes the hardware identifiers of an asset.
/// </summary>
public static partial class AssetIdentifierFormat
{
    /// <summary>
    /// The stored MAC address format: six upper-case hexadecimal pairs separated by colons.
    /// </summary>
    public const string MacAddressPattern = "^([0-9A-F]{2}:){5}[0-9A-F]{2}$";

    /// <summary>
    /// The stored IMEI format: exactly 15 digits.
    /// </summary>
    public const string ImeiPattern = "^[0-9]{15}$";

    /// <summary>
    /// Validates a MAC address and returns it as <c>AA:BB:CC:DD:EE:FF</c>.
    /// Lower-case letters and the <c>-</c> separator are accepted and normalized.
    /// </summary>
    /// <returns><see langword="null"/> when <paramref name="value"/> is <see langword="null"/>.</returns>
    public static string? NormalizeMacAddress(string? value, string parameterName, string fieldLabel)
    {
        if (value is null)
        {
            return null;
        }

        var normalized = value.Trim().ToUpperInvariant().Replace('-', ':');

        if (!MacAddressRegex().IsMatch(normalized))
        {
            throw new InvalidAssetIdentifierFormatException(
                $"A(z) {fieldLabel} formátuma nem megfelelő. Példa: AA:BB:CC:DD:EE:FF",
                parameterName);
        }

        return normalized;
    }

    /// <summary>
    /// Validates an IMEI and returns it without surrounding whitespace.
    /// </summary>
    /// <returns><see langword="null"/> when <paramref name="value"/> is <see langword="null"/>.</returns>
    public static string? NormalizeImei(string? value, string parameterName)
    {
        if (value is null)
        {
            return null;
        }

        var normalized = value.Trim();

        if (!ImeiRegex().IsMatch(normalized))
        {
            throw new InvalidAssetIdentifierFormatException(
                "Az IMEI pontosan 15 számjegyből állhat.",
                parameterName);
        }

        return normalized;
    }

    [GeneratedRegex(MacAddressPattern, RegexOptions.CultureInvariant)]
    private static partial Regex MacAddressRegex();

    [GeneratedRegex(ImeiPattern, RegexOptions.CultureInvariant)]
    private static partial Regex ImeiRegex();
}
