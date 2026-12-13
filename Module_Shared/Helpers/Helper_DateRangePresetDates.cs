using System;
using System.Collections.Generic;

namespace MTM_Receiving_Application.Module_Shared.Helpers;

/// <summary>
/// The quick picks the shared date-range flyout offers, and the days each one covers. They are resolved
/// here rather than inside the control so the rule stays one rule: a pick always fills both ends and can
/// never leave a range open, which is what a page reading rows by date needs.
/// </summary>
public static class Helper_DateRangePresetDates
{
    /// <summary>The day itself, at both ends.</summary>
    public const string Today = "Today";

    /// <summary>The day before, at both ends.</summary>
    public const string Yesterday = "Yesterday";

    /// <summary>The current week, Sunday through Saturday.</summary>
    public const string Week = "Week";

    /// <summary>The current calendar quarter, first day through last.</summary>
    public const string Quarter = "Quarter";

    /// <summary>The widest span a page reads by default: the last twelve months.</summary>
    public const string All = "All";

    /// <summary>Every pick, in the order the flyout shows them.</summary>
    public static IReadOnlyList<string> Keys { get; } = (string[])[Today, Yesterday, Week, Quarter, All];

    /// <summary>
    /// The first and last day a pick covers, both inclusive, read against the day it is asked about. An
    /// unknown pick resolves to the widest span rather than to nothing, so a stale key can never widen a
    /// page's query by accident.
    /// </summary>
    /// <param name="preset">One of <see cref="Today"/>, <see cref="Yesterday"/>, <see cref="Week"/>,
    /// <see cref="Quarter"/> or <see cref="All"/>.</param>
    /// <param name="today">The day the operator is looking at.</param>
    public static (DateTime Start, DateTime End) Resolve(string? preset, DateTime today)
    {
        var day = today.Date;
        var quarterStart = new DateTime(day.Year, ((day.Month - 1) / 3) * 3 + 1, 1);

        return preset switch
        {
            Today => (day, day),
            Yesterday => (day.AddDays(-1), day.AddDays(-1)),
            Week => (WeekStart(day), WeekStart(day).AddDays(6)),
            Quarter => (quarterStart, quarterStart.AddMonths(3).AddDays(-1)),
            _ => (day.AddYears(-1), day),
        };
    }

    private static DateTime WeekStart(DateTime day) => day.AddDays(-(int)day.DayOfWeek);
}
