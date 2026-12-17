namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>
/// One generated rack label and whether its location exists in Infor Visual.
/// </summary>
/// <param name="Location">The canonical location the label will carry.</param>
/// <param name="Exists">True when Infor Visual has a stored location with this id.</param>
public sealed record Model_RackLabelLocationRow(string Location, bool Exists)
{
    /// <summary>The word the generated-label table shows in its Status column.</summary>
    public string StatusText => Exists ? "Found" : "Missing";
}
