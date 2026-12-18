namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>The inputs the Stock &amp; Supply Report (Part Dossier) modal collects.</summary>
/// <param name="SearchMode">Location, Part, or LocationRange.</param>
/// <param name="SearchTerm">The term used in Location or Part mode.</param>
/// <param name="RangeStart">The start location in LocationRange mode.</param>
/// <param name="RangeStop">The stop location in LocationRange mode.</param>
/// <param name="HighlightOption">The look-ahead window: 30, 60, 90, or All.</param>
public sealed record Model_PrintLabels_PartDossierInput(
    Enum_PrintLabels_PartDossierSearchMode SearchMode,
    string SearchTerm,
    string RangeStart,
    string RangeStop,
    string HighlightOption
);
