namespace AssetManagement.Application.Settings.Definitions;

/// <summary>
/// How a setting value is edited, validated and stored.
/// </summary>
public enum SettingValueType
{
    /// <summary>A true/false switch. Stored as <c>true</c> or <c>false</c>.</summary>
    Boolean,

    /// <summary>A whole number. Stored in invariant culture.</summary>
    Integer,

    /// <summary>A single line of free text.</summary>
    Text,

    /// <summary>A single e-mail address (may contain a <c>{0}</c> store number placeholder).</summary>
    EmailAddress,

    /// <summary>A list of e-mail addresses. Stored as a JSON array.</summary>
    EmailAddressList,

    /// <summary>A list of short texts. Stored as a JSON array.</summary>
    TextList,

    /// <summary>An absolute http or https URL.</summary>
    Url,

    /// <summary>A time zone identifier.</summary>
    TimeZone,

    /// <summary>
    /// A simplified schedule (time of day and days of the week).
    /// Stored as a Quartz cron expression.
    /// </summary>
    Schedule,

    /// <summary>An interval edited in minutes. Stored as a <see cref="TimeSpan"/>.</summary>
    IntervalMinutes,
}
