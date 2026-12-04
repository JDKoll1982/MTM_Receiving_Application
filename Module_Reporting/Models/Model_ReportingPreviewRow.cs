using System.Collections.ObjectModel;

namespace MTM_Receiving_Application.Module_Reporting.Models;

public class Model_ReportingPreviewRow
{
    public ObservableCollection<Model_ReportingPreviewCell> Cells { get; set; } = [];

    /// <summary>
    /// True on every second row, so the report table can shade alternate lines.
    /// </summary>
    public bool IsAlternating { get; set; }

    /// <summary>
    /// True when this row starts a new PO (or other grouping) block, so the PDF can draw a
    /// divider above it.
    /// </summary>
    public bool StartsNewGroup { get; set; }
}