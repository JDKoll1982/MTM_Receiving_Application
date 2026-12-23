using System.Collections.Generic;

namespace MTM_Receiving_Application.Module_Shared.Models.Printing;

/// <summary>
/// What one installed printer reports: whether it still exists, the paper and trays it offers, and
/// whether it can print in colour. This is the only authority on whether a saved paper or tray is
/// usable.
/// </summary>
/// <param name="PrinterName">The printer as the driver names it.</param>
/// <param name="IsValid">True when the printer still exists on this machine.</param>
/// <param name="PaperSizes">The paper names the printer offers, in the order the driver reports them.</param>
/// <param name="PaperSources">The tray names the printer offers, in the order the driver reports them.</param>
/// <param name="SupportsColor">True when the printer offers colour.</param>
/// <param name="PrintableAreaWidthMm">The width the printer can mark, in millimetres; 0 when it did not report one.</param>
/// <param name="PrintableAreaHeightMm">The height the printer can mark, in millimetres; 0 when it did not report one.</param>
/// <param name="PaperTypes">The paper types the driver offers, in the order the driver reports them.</param>
public sealed record Model_PrinterCapabilities(
    string PrinterName,
    bool IsValid,
    IReadOnlyList<string> PaperSizes,
    IReadOnlyList<string> PaperSources,
    bool SupportsColor,
    float PrintableAreaWidthMm = 0f,
    float PrintableAreaHeightMm = 0f,
    IReadOnlyList<Model_PrinterPaperType>? PaperTypes = null
);
