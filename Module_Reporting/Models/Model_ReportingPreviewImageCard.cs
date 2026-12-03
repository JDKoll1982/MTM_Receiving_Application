using System.Collections.ObjectModel;

namespace MTM_Receiving_Application.Module_Reporting.Models;

/// <summary>
/// One image card on the report PDF: a part photo plus the column values for that part.
/// </summary>
public class Model_ReportingPreviewImageCard
{
    public string ImagePath { get; set; } = string.Empty;

    public ObservableCollection<Model_ReportingPreviewImageField> Fields { get; } = [];
}
