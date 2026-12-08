namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>
/// The sheet a label prints on, in millimetres. The receiving label is 11 x 8.5 inches landscape.
/// </summary>
/// <param name="WidthMillimeters">Printable width across the sheet.</param>
/// <param name="HeightMillimeters">Printable height down the sheet.</param>
public sealed record Model_LabelPage(double WidthMillimeters, double HeightMillimeters);
