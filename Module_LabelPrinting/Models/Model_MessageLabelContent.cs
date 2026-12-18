namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>
/// One message label: the message lines, the optional box-count and bottom lines, and which label of
/// the run this is.
/// </summary>
/// <param name="Line1">The main message line, or the CO-/WO- number the caption mode detects.</param>
/// <param name="Line2">The optional second line.</param>
/// <param name="BottomLabel">The bottom-right caption, either <c>Attention</c> or <c>PO Number</c>.</param>
/// <param name="BottomText">The bottom-right value: the attention text or the PO number.</param>
/// <param name="VendorName">The vendor resolved for a PO-number bottom line, or empty.</param>
/// <param name="IsBoxCounted">True to show the box-count line for this label.</param>
/// <param name="BoxName">The box name or prefix printed in the box-count line.</param>
/// <param name="LabelNumber">This label's 1-based position in the run.</param>
/// <param name="TotalLabels">How many labels the run prints.</param>
public sealed record Model_MessageLabelContent(
    string Line1,
    string Line2,
    string BottomLabel,
    string BottomText,
    string VendorName,
    bool IsBoxCounted,
    string BoxName,
    int LabelNumber,
    int TotalLabels
);
