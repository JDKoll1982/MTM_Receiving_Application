namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>
/// A part number resolved against the receiving app's non-inventoried parts list and Infor Visual.
/// </summary>
/// <param name="PartNumber">The part id as stored by the source that owns it.</param>
/// <param name="IsNonInventoried">True when the non-inventoried parts list owns the part.</param>
/// <param name="StoredHomeLocation">
/// The non-inventoried part's saved home location, already normalised, or empty when it has none or the
/// part came from Infor Visual.
/// </param>
public sealed record Model_HomeLocationPartResolution(
    string PartNumber,
    bool IsNonInventoried,
    string StoredHomeLocation
);
