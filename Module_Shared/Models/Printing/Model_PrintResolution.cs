using System.Collections.Generic;

namespace MTM_Receiving_Application.Module_Shared.Models.Printing;

/// <summary>
/// What resolving a saved setup against a printer concluded. A resolution that does not apply stops
/// the job, so the saved values are kept as a recoverable backup and the operator chooses between
/// reconfiguring and the printer's defaults.
/// </summary>
/// <param name="Applies">True when the saved setup applies to the printer as it is now.</param>
/// <param name="FailingSettings">The names of the settings that did not apply, when any.</param>
/// <param name="PaperName">The paper that was resolved, or <c>null</c> when none applied.</param>
/// <param name="PaperSourceName">The tray that was resolved, or <c>null</c> when none applied.</param>
/// <param name="DevModeApplied">True when the saved driver settings block was applied to the job.</param>
public sealed record Model_PrintResolution(
    bool Applies,
    IReadOnlyList<string> FailingSettings,
    string? PaperName = null,
    string? PaperSourceName = null,
    bool DevModeApplied = false
);
