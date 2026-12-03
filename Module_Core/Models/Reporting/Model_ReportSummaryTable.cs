using System.Collections.ObjectModel;

namespace MTM_Receiving_Application.Module_Core.Models.Reporting;

public class Model_ReportSummaryTable
{
    public string ModuleName { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public ObservableCollection<Model_ReportSummaryColumn> Columns { get; set; } = [];

    public ObservableCollection<Model_ReportSummaryTableRow> Rows { get; set; } = [];

    /// <summary>
    /// KPI cards that replace the dense summary table for modules whose totals read better as
    /// headline numbers, such as receiving weight by part-prefix category.
    /// </summary>
    public ObservableCollection<Model_ReportSummaryCard> Cards { get; set; } = [];

    /// <summary>
    /// One-line totals shown under the summary table, such as "665 units / 13 skids".
    /// </summary>
    public string TotalsText { get; set; } = string.Empty;

    public double TableWidth { get; set; }
}
