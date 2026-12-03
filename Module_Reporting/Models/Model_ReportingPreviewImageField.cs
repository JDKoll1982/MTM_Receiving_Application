namespace MTM_Receiving_Application.Module_Reporting.Models;

/// <summary>
/// One label/value pair shown under the photo on a report PDF image card.
/// </summary>
public class Model_ReportingPreviewImageField
{
    public string Header { get; set; } = string.Empty;

    public string Value { get; set; } = string.Empty;

    public bool IsNumeric { get; set; }
}
