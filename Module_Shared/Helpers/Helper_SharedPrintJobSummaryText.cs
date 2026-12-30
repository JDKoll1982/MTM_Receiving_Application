using System;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_Shared.Helpers;

/// <summary>
/// Renders the one compact line every surface and <c>Test print</c> show before a job is sent: the count,
/// the printer, its Favorite Setting and what that favorite configures.
/// </summary>
public static class Helper_SharedPrintJobSummaryText
{
    /// <summary>Renders a job summary as the one line the operator reads.</summary>
    /// <param name="summary">The job's summary.</param>
    /// <returns>The summary on a single line.</returns>
    public static string Describe(Model_PrintJobSummary summary)
    {
        ArgumentNullException.ThrowIfNull(summary);

        return $"{DescribePages(summary)} · {DescribeDestination(summary)}";
    }

    /// <summary>
    /// Renders where the job goes and in what form for a surface that states the page count somewhere
    /// else, as the preview header does.
    /// </summary>
    /// <param name="summary">The job's summary.</param>
    /// <returns>The destination on a single line.</returns>
    public static string DescribeDestination(Model_PrintJobSummary summary)
    {
        ArgumentNullException.ThrowIfNull(summary);

        var printer = string.IsNullOrWhiteSpace(summary.PrinterName)
            ? "no printer chosen"
            : summary.PrinterName.Trim();
        var favorite = string.IsNullOrWhiteSpace(summary.FavoriteSettingName)
            ? Model_PrinterFavoriteSetting.DefaultSettingName
            : summary.FavoriteSettingName.Trim();
        var details = summary.FavoriteSummary?.Trim();

        return string.IsNullOrWhiteSpace(details)
            ? $"{printer} · {favorite}"
            : $"{printer} · {favorite} · {details}";
    }

    private static string DescribePages(Model_PrintJobSummary summary) =>
        summary.Count == 1 ? "1 page" : $"{summary.Count} pages";
}