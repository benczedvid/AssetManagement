using System.Globalization;
using System.Reflection;
using System.Text.Json;
using AssetManagement.Application.Settings.Definitions;

namespace AssetManagement.Application.Settings.Runtime;

/// <summary>
/// Converts setting values between options properties and their stored (string) form.
/// </summary>
public static class SettingValueConverter
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>
    /// Reads a property of an options instance and returns it in stored form.
    /// </summary>
    public static string? Read(object options, SettingFieldDefinition field)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(field);

        var value = GetProperty(options.GetType(), field.PropertyName).GetValue(options);

        return value switch
        {
            null => null,
            bool boolean => boolean ? "true" : "false",
            int integer => integer.ToString(CultureInfo.InvariantCulture),
            TimeSpan timeSpan => timeSpan.ToString("c", CultureInfo.InvariantCulture),
            string[] list => SerializeList(list),
            string text => text,
            _ => throw new InvalidOperationException($"The type of setting '{field.Key}' is not supported."),
        };
    }

    /// <summary>
    /// Writes a stored value to a property of an options instance.
    /// </summary>
    public static void Write(object options, SettingFieldDefinition field, string? storedValue)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(field);

        var property = GetProperty(options.GetType(), field.PropertyName);
        property.SetValue(options, Parse(property.PropertyType, storedValue, field.Key));
    }

    public static string SerializeList(IEnumerable<string> values) =>
        JsonSerializer.Serialize(values.ToArray(), JsonOptions);

    public static string[] DeserializeList(string? storedValue)
    {
        if (string.IsNullOrWhiteSpace(storedValue))
        {
            return [];
        }

        return JsonSerializer.Deserialize<string[]>(storedValue, JsonOptions) ?? [];
    }

    private static object? Parse(Type propertyType, string? storedValue, string key)
    {
        if (propertyType == typeof(string))
        {
            return storedValue;
        }

        if (propertyType == typeof(string[]))
        {
            return DeserializeList(storedValue);
        }

        if (propertyType == typeof(bool))
        {
            return bool.TryParse(storedValue, out var boolean)
                ? boolean
                : throw new FormatException($"The stored value of setting '{key}' is not a valid boolean.");
        }

        if (propertyType == typeof(int))
        {
            return int.TryParse(storedValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out var integer)
                ? integer
                : throw new FormatException($"The stored value of setting '{key}' is not a valid integer.");
        }

        if (propertyType == typeof(TimeSpan))
        {
            return TimeSpan.TryParse(storedValue, CultureInfo.InvariantCulture, out var timeSpan)
                ? timeSpan
                : throw new FormatException($"The stored value of setting '{key}' is not a valid time span.");
        }

        throw new InvalidOperationException($"The type of setting '{key}' is not supported.");
    }

    private static PropertyInfo GetProperty(Type optionsType, string propertyName) =>
        optionsType.GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"The options type '{optionsType.Name}' has no property '{propertyName}'.");
}
