namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>
/// One part offered by the autosuggest on the Home Location Label page.
/// </summary>
/// <param name="PartNumber">The part id the operator picks.</param>
/// <param name="Detail">A short second line describing the source, type or description.</param>
/// <param name="IsNonInventoried">True when the part is on the receiving app's non-inventoried list.</param>
/// <param name="StoredHomeLocation">
/// The home location saved on the non-inventoried part, or empty when it has none or came from
/// Infor Visual.
/// </param>
public sealed record Model_HomeLocationPartSuggestion(
    string PartNumber,
    string Detail,
    bool IsNonInventoried,
    string StoredHomeLocation
);
