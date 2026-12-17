namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>One part and its die number printed on a die location label.</summary>
/// <param name="PartNumber">The part number the label prints.</param>
/// <param name="DieNumber">The die (FGT#) assigned to the part.</param>
public sealed record Model_DieLocationEntry(string PartNumber, string DieNumber);
