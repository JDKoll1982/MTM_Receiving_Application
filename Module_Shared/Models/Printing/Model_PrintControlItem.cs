using MTM_Receiving_Application.Module_Shared.Enums;

namespace MTM_Receiving_Application.Module_Shared.Models.Printing;

/// <summary>
/// One choice the print control offers: the ordinary print, a label the surface prints itself, or the
/// LABELVIEW fallback a label still has.
/// </summary>
/// <param name="Label">The wording the operator sees on the button, exactly as the surface has always shown it.</param>
/// <param name="ActionKey">The stable key the control runs, never the wording.</param>
/// <param name="IsPrimaryAction">True for the one action the surface's own print does.</param>
/// <param name="IsFallback">
/// True for a choice that leaves the application, such as the LABELVIEW path a label still has. A
/// fallback is shown below the job's own actions, so it is never mistaken for the ordinary print.
/// </param>
public sealed record Model_PrintControlItem(
    string Label,
    string ActionKey,
    bool IsPrimaryAction,
    bool IsFallback = false
);
