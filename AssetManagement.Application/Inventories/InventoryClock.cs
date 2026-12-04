namespace AssetManagement.Application.Inventories;

/// <summary>
/// Converts UTC times to local dates for due dates.
/// </summary>
internal static class InventoryClock
{
    public static DateOnly Today(DateTime utcNow, string timeZoneId) => ToLocalDate(utcNow, timeZoneId);

    public static DateOnly ToLocalDate(DateTime utcDateTime, string timeZoneId)
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(string.IsNullOrWhiteSpace(timeZoneId) ? "Europe/Budapest" : timeZoneId);
        var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utcDateTime, DateTimeKind.Utc), timeZone);

        return DateOnly.FromDateTime(local);
    }
}
