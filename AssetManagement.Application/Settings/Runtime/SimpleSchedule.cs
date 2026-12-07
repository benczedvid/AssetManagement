using System.Globalization;
using System.Text.RegularExpressions;

namespace AssetManagement.Application.Settings.Runtime;

/// <summary>
/// A simplified schedule: a time of day on selected days of the week.
/// </summary>
/// <remarks>
/// It is converted to and from a Quartz cron expression
/// (<c>second minute hour day-of-month month day-of-week</c>).
/// Cron expressions that cannot be expressed this way (for example
/// "every 5 minutes") are reported as custom schedules.
/// </remarks>
public sealed partial record SimpleSchedule(TimeOnly Time, IReadOnlyList<DayOfWeek> Days)
{
    private static readonly DayOfWeek[] WeekOrder =
    [
        DayOfWeek.Monday,
        DayOfWeek.Tuesday,
        DayOfWeek.Wednesday,
        DayOfWeek.Thursday,
        DayOfWeek.Friday,
        DayOfWeek.Saturday,
        DayOfWeek.Sunday,
    ];

    private static readonly Dictionary<string, DayOfWeek> DaysByCronName = new(StringComparer.OrdinalIgnoreCase)
    {
        ["MON"] = DayOfWeek.Monday,
        ["TUE"] = DayOfWeek.Tuesday,
        ["WED"] = DayOfWeek.Wednesday,
        ["THU"] = DayOfWeek.Thursday,
        ["FRI"] = DayOfWeek.Friday,
        ["SAT"] = DayOfWeek.Saturday,
        ["SUN"] = DayOfWeek.Sunday,
    };

    private static readonly Dictionary<DayOfWeek, string> HungarianDayNames = new()
    {
        [DayOfWeek.Monday] = "hétfő",
        [DayOfWeek.Tuesday] = "kedd",
        [DayOfWeek.Wednesday] = "szerda",
        [DayOfWeek.Thursday] = "csütörtök",
        [DayOfWeek.Friday] = "péntek",
        [DayOfWeek.Saturday] = "szombat",
        [DayOfWeek.Sunday] = "vasárnap",
    };

    private static readonly Dictionary<DayOfWeek, string> WeeklyNames = new()
    {
        [DayOfWeek.Monday] = "Hétfőnként",
        [DayOfWeek.Tuesday] = "Keddenként",
        [DayOfWeek.Wednesday] = "Szerdánként",
        [DayOfWeek.Thursday] = "Csütörtökönként",
        [DayOfWeek.Friday] = "Péntekenként",
        [DayOfWeek.Saturday] = "Szombatonként",
        [DayOfWeek.Sunday] = "Vasárnaponként",
    };

    public bool IsDaily => Days.Count == WeekOrder.Length;

    public static SimpleSchedule Create(TimeOnly time, IEnumerable<DayOfWeek> days)
    {
        ArgumentNullException.ThrowIfNull(days);

        var orderedDays = WeekOrder.Where(days.Contains).ToArray();

        if (orderedDays.Length == 0)
        {
            throw new ArgumentException("At least one day must be selected.", nameof(days));
        }

        return new SimpleSchedule(new TimeOnly(time.Hour, time.Minute), orderedDays);
    }

    /// <summary>
    /// Parses a cron expression of the form <c>0 m h ? * days</c>.
    /// Returns <see langword="null"/> for any other (custom) expression.
    /// </summary>
    public static SimpleSchedule? TryParseCron(string? cronExpression)
    {
        if (string.IsNullOrWhiteSpace(cronExpression))
        {
            return null;
        }

        var match = SimpleCronPattern().Match(cronExpression.Trim());

        if (!match.Success)
        {
            return null;
        }

        var minute = int.Parse(match.Groups["minute"].Value, CultureInfo.InvariantCulture);
        var hour = int.Parse(match.Groups["hour"].Value, CultureInfo.InvariantCulture);

        if (minute > 59 || hour > 23)
        {
            return null;
        }

        var daysPart = match.Groups["days"].Value;
        DayOfWeek[] days;

        if (daysPart == "*")
        {
            days = WeekOrder;
        }
        else
        {
            var names = daysPart.Split(',');

            if (!names.All(DaysByCronName.ContainsKey))
            {
                return null;
            }

            days = names.Select(name => DaysByCronName[name]).Distinct().ToArray();
        }

        return Create(new TimeOnly(hour, minute), days);
    }

    public string ToCronExpression()
    {
        var days = IsDaily
            ? "*"
            : string.Join(',', Days.Select(day => day.ToString()[..3].ToUpperInvariant()));

        return string.Create(CultureInfo.InvariantCulture, $"0 {Time.Minute} {Time.Hour} ? * {days}");
    }

    /// <summary>
    /// A short Hungarian description, for example "Naponta 07:00" or "Hétfőnként 07:00".
    /// </summary>
    public string Describe()
    {
        var time = Time.ToString("HH:mm", CultureInfo.InvariantCulture);

        if (IsDaily)
        {
            return $"Naponta {time}";
        }

        if (Days.Count == 5 && !Days.Contains(DayOfWeek.Saturday) && !Days.Contains(DayOfWeek.Sunday))
        {
            return $"Hétköznap {time}";
        }

        if (Days.Count == 1)
        {
            return $"{WeeklyNames[Days[0]]} {time}";
        }

        var dayList = string.Join(", ", Days.Select(day => HungarianDayNames[day]));

        return $"{char.ToUpperInvariant(dayList[0])}{dayList[1..]} {time}";
    }

    /// <summary>
    /// Describes any cron expression: simple ones in words, custom ones as they are.
    /// </summary>
    public static string DescribeCron(string? cronExpression) =>
        TryParseCron(cronExpression)?.Describe()
            ?? (string.IsNullOrWhiteSpace(cronExpression) ? "Nincs megadva" : $"Egyedi ütemezés ({cronExpression})");

    [GeneratedRegex(@"^0 (?<minute>\d{1,2}) (?<hour>\d{1,2}) \? \* (?<days>\*|[A-Za-z]{3}(,[A-Za-z]{3})*)$")]
    private static partial Regex SimpleCronPattern();
}
