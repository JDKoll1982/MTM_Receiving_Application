using System.Globalization;

namespace MTM_Receiving_Application.Module_Core.Models.Reporting;

/// <summary>
/// One KPI card shown above a report summary, such as a receiving weight category or a grand
/// total.
/// </summary>
public class Model_ReportSummaryCard
{
    public string Label { get; set; } = string.Empty;

    public string Value { get; set; } = string.Empty;

    public string Detail { get; set; } = string.Empty;

    /// <summary>Segoe Fluent glyph shown on the tile, chosen from the category label.</summary>
    public string Glyph { get; set; } = "\uE9D9";

    public bool IsGrandTotal { get; set; }

    public static string FormatNumber(decimal value) =>
        value.ToString("#,##0.##", CultureInfo.InvariantCulture);

    public static string FormatCount(int value) =>
        value.ToString("#,##0", CultureInfo.InvariantCulture);
}
