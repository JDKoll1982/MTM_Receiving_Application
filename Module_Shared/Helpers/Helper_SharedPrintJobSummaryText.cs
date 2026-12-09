using System;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_Shared.Helpers;

/// <summary>
/// Renders the one compact line every surface and <c>Test print</c> show before a job is sent: the count,
/// the printer, the paper, the orientation and the copies (FR-066).
/// </summary>
public static class Helper_SharedPrintJobSummaryText
{
    /// <summary>Renders a job summary as the one line the operator reads.</summary>
    /// <param name="summary">The job's summary.</param>
    /// <returns>The summary on a single line.</returns>
    public static string Describe(Model_PrintJobSummary summary)
    {
        ArgumentNullException.ThrowIfNull(summary);

        return $"{DescribePages(summary)} · {DescribeDestination(summary, "landscape", "portrait")}";
    }

    /// <summary>
    /// Renders where the job goes and in what form — the printer, the paper, the orientation and the
    /// copies — for a surface that states the page count somewhere else, as the preview header does.
    /// </summary>
    /// <param name="summary">The job's summary.</param>
    /// <returns>The destination on a single line, with the orientation named as a heading.</returns>
    public static string DescribeDestination(Model_PrintJobSummary summary) =>
        DescribeDestination(summary, "Landscape", "Portrait");

    private static string DescribePages(Model_PrintJobSummary summary) =>
        summary.Count == 1 ? "1 page" : $"{summary.Count} pages";

    private static string DescribeDestination(
        Model_PrintJobSummary summary,
        string landscape,
        string portrait
    )
    {
        ArgumentNullException.ThrowIfNull(summary);

        var printer = string.IsNullOrWhiteSpace(summary.PrinterName)
            ? "no printer chosen"
            : summary.PrinterName.Trim();
        var paper = string.IsNullOrWhiteSpace(summary.PaperName)
            ? "printer's own paper"
            : summary.PaperName.Trim();
        var orientation = summary.Landscape ? landscape : portrait;
        var copies = summary.Copies == 1 ? "1 copy" : $"{summary.Copies} copies";

        return $"{printer} · {paper} · {orientation} · {copies}";
    }
}
