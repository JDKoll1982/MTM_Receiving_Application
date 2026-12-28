namespace MTM_Receiving_Application.Module_Shared.Models.Printing;

/// <summary>
/// What one installed printer reports about itself: whether it still exists and the area it can mark.
/// </summary>
/// <param name="PrinterName">The printer as the driver names it.</param>
/// <param name="IsValid">True when the printer still exists on this machine.</param>
/// <param name="PrintableAreaWidthMm">The width the printer can mark, in millimetres; 0 when it did not report one.</param>
/// <param name="PrintableAreaHeightMm">The height the printer can mark, in millimetres; 0 when it did not report one.</param>
public sealed record Model_PrinterCapabilities(
    string PrinterName,
    bool IsValid,
    float PrintableAreaWidthMm = 0f,
    float PrintableAreaHeightMm = 0f
);