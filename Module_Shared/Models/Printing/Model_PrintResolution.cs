using System.Collections.Generic;

namespace MTM_Receiving_Application.Module_Shared.Models.Printing;

/// <summary>
/// What resolving a saved setup against its printer concluded. A resolution that does not apply stops
/// the job so the operator can choose another printer or Favorite Setting.
/// </summary>
/// <param name="Applies">True when the saved printer and Favorite Setting are still available.</param>
/// <param name="FailingSettings">The names of the settings that did not apply, when any.</param>
public sealed record Model_PrintResolution(
    bool Applies,
    IReadOnlyList<string> FailingSettings
);