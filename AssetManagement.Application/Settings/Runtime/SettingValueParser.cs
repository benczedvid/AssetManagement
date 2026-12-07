using System.Text.Json;
using System.Text.RegularExpressions;
using AssetManagement.Application.Settings.Definitions;

namespace AssetManagement.Application.Settings.Runtime;

/// <summary>
/// Validates a value sent by the client and converts it to its stored form.
/// </summary>
public static partial class SettingValueParser
{
    private const int MaxTextLength = 500;
    private const int MaxListLength = 50;
    private const int MaxIntervalMinutes = 24 * 60;

    private static readonly Dictionary<string, DayOfWeek> DaysByName = new(StringComparer.OrdinalIgnoreCase)
    {
        ["MON"] = DayOfWeek.Monday,
        ["TUE"] = DayOfWeek.Tuesday,
        ["WED"] = DayOfWeek.Wednesday,
        ["THU"] = DayOfWeek.Thursday,
        ["FRI"] = DayOfWeek.Friday,
        ["SAT"] = DayOfWeek.Saturday,
        ["SUN"] = DayOfWeek.Sunday,
    };

    /// <summary>
    /// Converts <paramref name="value"/> to its stored form.
    /// </summary>
    /// <param name="field">The setting.</param>
    /// <param name="value">The value sent by the client.</param>
    /// <param name="currentStoredValue">The current value; a custom schedule may only be kept, not set.</param>
    /// <param name="storedValue">The value to store.</param>
    /// <param name="error">A Hungarian error message, if the value is invalid.</param>
    public static bool TryParse(
        SettingFieldDefinition field,
        JsonElement value,
        string? currentStoredValue,
        out string? storedValue,
        out string? error)
    {
        ArgumentNullException.ThrowIfNull(field);

        storedValue = null;
        error = null;

        switch (field.Type)
        {
            case SettingValueType.Boolean:
                if (value.ValueKind is JsonValueKind.True or JsonValueKind.False)
                {
                    storedValue = value.GetBoolean() ? "true" : "false";
                    return true;
                }

                error = "Igen/nem értéket kell megadni.";
                return false;

            case SettingValueType.Integer:
                if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var integer))
                {
                    storedValue = integer.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    return true;
                }

                error = "Egész számot kell megadni.";
                return false;

            case SettingValueType.IntervalMinutes:
                if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var minutes) && minutes is >= 1 and <= MaxIntervalMinutes)
                {
                    storedValue = TimeSpan.FromMinutes(minutes).ToString("c", System.Globalization.CultureInfo.InvariantCulture);
                    return true;
                }

                error = $"1 és {MaxIntervalMinutes} közötti percet kell megadni.";
                return false;

            case SettingValueType.Text:
                return TryParseText(value, out storedValue, out error);

            case SettingValueType.EmailAddress:
                if (!TryParseText(value, out storedValue, out error))
                {
                    return false;
                }

                if (storedValue is not null && !IsEmailAddress(storedValue))
                {
                    error = $"Érvénytelen e-mail-cím: {storedValue}";
                    return false;
                }

                return true;

            case SettingValueType.Url:
                if (!TryParseText(value, out storedValue, out error))
                {
                    return false;
                }

                if (storedValue is not null
                    && !(Uri.TryCreate(storedValue, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)))
                {
                    error = "Teljes http vagy https címet kell megadni.";
                    return false;
                }

                return true;

            case SettingValueType.TimeZone:
                if (value.ValueKind == JsonValueKind.String
                    && TimeZoneInfo.TryFindSystemTimeZoneById(value.GetString()!.Trim(), out _))
                {
                    storedValue = value.GetString()!.Trim();
                    return true;
                }

                error = "Ismeretlen időzóna.";
                return false;

            case SettingValueType.TextList:
            case SettingValueType.EmailAddressList:
                return TryParseList(value, field.Type == SettingValueType.EmailAddressList, out storedValue, out error);

            case SettingValueType.Schedule:
                return TryParseSchedule(value, currentStoredValue, out storedValue, out error);

            default:
                error = "Nem támogatott beállítás.";
                return false;
        }
    }

    private static bool TryParseText(JsonElement value, out string? storedValue, out string? error)
    {
        storedValue = null;
        error = null;

        if (value.ValueKind == JsonValueKind.Null)
        {
            return true;
        }

        if (value.ValueKind != JsonValueKind.String)
        {
            error = "Szöveget kell megadni.";
            return false;
        }

        var text = value.GetString()!.Trim();

        if (text.Length > MaxTextLength)
        {
            error = $"Legfeljebb {MaxTextLength} karakter adható meg.";
            return false;
        }

        storedValue = text.Length == 0 ? null : text;
        return true;
    }

    private static bool TryParseList(JsonElement value, bool emailAddresses, out string? storedValue, out string? error)
    {
        storedValue = null;
        error = null;

        if (value.ValueKind != JsonValueKind.Array)
        {
            error = "Listát kell megadni.";
            return false;
        }

        var items = new List<string>();

        foreach (var item in value.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.String)
            {
                error = "A lista csak szöveget tartalmazhat.";
                return false;
            }

            var text = item.GetString()!.Trim();

            if (text.Length == 0)
            {
                continue;
            }

            if (text.Length > MaxTextLength)
            {
                error = $"Egy elem legfeljebb {MaxTextLength} karakter lehet.";
                return false;
            }

            if (emailAddresses && !IsEmailAddress(text))
            {
                error = $"Érvénytelen e-mail-cím: {text}";
                return false;
            }

            if (!items.Contains(text, StringComparer.OrdinalIgnoreCase))
            {
                items.Add(text);
            }
        }

        if (items.Count > MaxListLength)
        {
            error = $"Legfeljebb {MaxListLength} elem adható meg.";
            return false;
        }

        storedValue = SettingValueConverter.SerializeList(items);
        return true;
    }

    private static bool TryParseSchedule(JsonElement value, string? currentStoredValue, out string? storedValue, out string? error)
    {
        storedValue = null;
        error = null;

        if (value.ValueKind != JsonValueKind.Object)
        {
            error = "Ütemezést kell megadni.";
            return false;
        }

        var hasTime = value.TryGetProperty("time", out var timeElement) && timeElement.ValueKind == JsonValueKind.String;

        if (!hasTime)
        {
            // A custom (non-simplified) schedule can be kept as it is, but cannot be set from the UI.
            if (value.TryGetProperty("customCron", out var customElement)
                && customElement.ValueKind == JsonValueKind.String
                && string.Equals(customElement.GetString(), currentStoredValue, StringComparison.Ordinal))
            {
                storedValue = currentStoredValue;
                return true;
            }

            error = "Meg kell adni az időpontot.";
            return false;
        }

        if (!TimeOnly.TryParseExact(timeElement.GetString(), "HH:mm", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var time))
        {
            error = "Az időpontot ÓÓ:PP formában kell megadni.";
            return false;
        }

        var days = new List<DayOfWeek>();

        if (value.TryGetProperty("days", out var daysElement) && daysElement.ValueKind == JsonValueKind.Array)
        {
            foreach (var day in daysElement.EnumerateArray())
            {
                if (day.ValueKind != JsonValueKind.String || !DaysByName.TryGetValue(day.GetString()!, out var dayOfWeek))
                {
                    error = "Ismeretlen nap.";
                    return false;
                }

                days.Add(dayOfWeek);
            }
        }

        if (days.Count == 0)
        {
            error = "Legalább egy napot ki kell választani.";
            return false;
        }

        storedValue = SimpleSchedule.Create(time, days).ToCronExpression();
        return true;
    }

    private static bool IsEmailAddress(string value) => EmailPattern().IsMatch(value);

    // Addresses may contain the {0} store number placeholder, for example prak_{0}_sm@praktiker.hu.
    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EmailPattern();
}
