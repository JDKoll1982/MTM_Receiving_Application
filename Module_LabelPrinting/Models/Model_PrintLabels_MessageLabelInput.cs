namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>The inputs the Message Label modal collects.</summary>
/// <param name="Line1">The main message line, or the CO-/WO- number.</param>
/// <param name="Line2">The optional second line.</param>
/// <param name="BottomLabel">The bottom-right caption: <c>Attention</c> or <c>PO Number</c>.</param>
/// <param name="BottomText">The bottom-right value: the attention text or the PO number.</param>
/// <param name="LabelCount">How many labels to print.</param>
/// <param name="IsBoxCounted">True to print the box-count line on every label.</param>
/// <param name="BoxName">The box name or prefix used by the box-count line.</param>
public sealed record Model_PrintLabels_MessageLabelInput(
    string Line1,
    string Line2,
    string BottomLabel,
    string BottomText,
    int LabelCount,
    bool IsBoxCounted,
    string BoxName
);
