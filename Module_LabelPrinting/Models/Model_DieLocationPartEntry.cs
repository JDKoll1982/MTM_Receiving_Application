namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>
/// One validated part/die/location mapping ready to be grouped onto a die location label.
/// </summary>
/// <param name="PartNumber">The part number from Infor Visual.</param>
/// <param name="DieNumber">The associated die (FGT#) from Infor Visual.</param>
/// <param name="Location">The canonical die location from Infor Visual.</param>
public sealed record Model_DieLocationPartEntry(
    string PartNumber,
    string DieNumber,
    string Location
);
