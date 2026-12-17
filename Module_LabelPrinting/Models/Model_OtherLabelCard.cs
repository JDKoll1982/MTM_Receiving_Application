namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>
/// One square card on the Other Labels hub.
/// </summary>
/// <param name="Key">The stable key the hub uses to open the label's page.</param>
/// <param name="Title">The label name shown on the card.</param>
public sealed record Model_OtherLabelCard(string Key, string Title);
