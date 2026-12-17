namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>
/// One rack location tag to print.
/// </summary>
/// <param name="Location">The canonical Infor Visual location, for example <c>DC-E1-10</c>.</param>
public sealed record Model_RackLabelContent(string Location);
