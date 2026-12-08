using System;

namespace MTM_Receiving_Application.Module_Shared.Models.Printing;

/// <summary>
/// What came back from the print preview: whether anything was sent, and the settings the operator
/// chose on the way, so they can be kept with this output.
/// </summary>
/// <param name="WasPrinted">True when the operator printed from the preview.</param>
/// <param name="Choice">The printer and settings used, or <c>null</c> when nothing was printed.</param>
/// <param name="Error">Why the print failed, when it did.</param>
public sealed record Model_PrintPreviewOutcome(
    bool WasPrinted,
    Model_PrintDialogChoice? Choice,
    string? Error
);
