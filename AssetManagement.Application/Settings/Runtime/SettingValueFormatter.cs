using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using AssetManagement.Application.Settings.Definitions;
using AssetManagement.Application.Settings.Models;

namespace AssetManagement.Application.Settings.Runtime;

/// <summary>
/// Turns stored setting values into API values and readable texts.
/// </summary>
public static class SettingValueFormatter
{
    private const string Empty = "(üres)";

    public static object? ToApiValue(SettingFieldDefinition field, string? storedValue) =>
        field.Type switch
        {
            SettingValueType.Boolean => bool.TryParse(storedValue, out var boolean) && boolean,
            SettingValueType.Integer => int.TryParse(storedValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out var integer) ? integer : 0,
            SettingValueType.EmailAddressList or SettingValueType.TextList => SettingValueConverter.DeserializeList(storedValue),
            SettingValueType.IntervalMinutes => TimeSpan.TryParse(storedValue, CultureInfo.InvariantCulture, out var interval) ? (int)interval.TotalMinutes : 0,
            SettingValueType.Schedule => ToScheduleValue(storedValue),
            _ => storedValue,
        };

    public static ScheduleValue ToScheduleValue(string? cronExpression)
    {
        var schedule = SimpleSchedule.TryParseCron(cronExpression);

        return schedule is null
            ? new ScheduleValue(null, [], cronExpression, SimpleSchedule.DescribeCron(cronExpression))
            : new ScheduleValue(
                schedule.Time.ToString("HH:mm", CultureInfo.InvariantCulture),
                schedule.Days.Select(ToCronDayName).ToArray(),
                null,
                schedule.Describe());
    }

    public static string ToDisplayText(SettingFieldDefinition field, string? storedValue)
    {
        switch (field.Type)
        {
            case SettingValueType.Boolean:
                return bool.TryParse(storedValue, out var boolean) && boolean ? "Igen" : "Nem";

            case SettingValueType.EmailAddressList:
            case SettingValueType.TextList:
                var list = SettingValueConverter.DeserializeList(storedValue);
                return list.Length == 0 ? Empty : string.Join(", ", list);

            case SettingValueType.Schedule:
                return SimpleSchedule.DescribeCron(storedValue);

            case SettingValueType.IntervalMinutes:
                return TimeSpan.TryParse(storedValue, CultureInfo.InvariantCulture, out var interval)
                    ? $"{(int)interval.TotalMinutes} perc"
                    : storedValue ?? Empty;

            default:
                return string.IsNullOrEmpty(storedValue) ? Empty : storedValue;
        }
    }

    /// <summary>
    /// A short fingerprint of the current values, used to detect concurrent edits.
    /// </summary>
    public static string ComputeVersion(IReadOnlyDictionary<string, string?> values)
    {
        var builder = new StringBuilder();

        foreach (var (key, value) in values.OrderBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase))
        {
            builder.Append(key).Append('=').Append(value ?? "\u0000").Append('\n');
        }

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString()));

        return Convert.ToHexString(hash, 0, 8);
    }

    public static string ToCronDayName(DayOfWeek day) => day.ToString()[..3].ToUpperInvariant();
}
