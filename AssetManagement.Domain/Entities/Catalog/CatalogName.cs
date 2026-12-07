using System.Text.RegularExpressions;

namespace AssetManagement.Domain.Entities.Catalog;

/// <summary>
/// Normalizes manufacturer and model names: trims them and collapses repeated whitespace.
/// </summary>
public static partial class CatalogName
{
    public static string Normalize(string name, int maxLength, string parameterName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name, parameterName);

        var normalized = RepeatedWhitespace().Replace(name.Trim(), " ");

        if (normalized.Length > maxLength)
        {
            throw new ArgumentException($"The name cannot be longer than {maxLength} characters.", parameterName);
        }

        return normalized;
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex RepeatedWhitespace();
}
