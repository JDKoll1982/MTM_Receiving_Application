using System.Collections.Generic;

namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>The inputs the Non-Inventoried Book modal collects.</summary>
public sealed record Model_PrintLabels_BookInput(
    string CoverTitle,
    bool IncludeCoverPage,
    bool IncludeTableOfContents,
    string TypeFilter,
    string SearchText,
    IReadOnlyCollection<string> SelectedPartIds
);
