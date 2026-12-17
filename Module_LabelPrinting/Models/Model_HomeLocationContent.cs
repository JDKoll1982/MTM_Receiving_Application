namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>One home location label: a part number and the location it belongs in.</summary>
/// <param name="PartNumber">The part id printed under PART NUMBER.</param>
/// <param name="Location">The home location printed under LOCATION.</param>
public sealed record Model_HomeLocationContent(string PartNumber, string Location);
