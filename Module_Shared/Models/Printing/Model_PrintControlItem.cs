using MTM_Receiving_Application.Module_Shared.Enums;

namespace MTM_Receiving_Application.Module_Shared.Models.Printing;

/// <summary>
/// One choice the print control offers: the ordinary print, the preview, a label the surface prints
/// itself, or the LABELVIEW fallback a label still has.
/// </summary>
/// <param name="Label">The wording the operator sees, exactly as the surface has always shown it.</param>
/// <param name="ActionKey">The stable key the control runs, never the wording.</param>
/// <param name="IsPrimaryAction">True for the one action the button itself performs.</param>
/// <param name="OpensPage">
/// The print window page this choice is about, when it prints a different kind of thing from the page
/// the operator is on. A surface that prints mini labels from a label page says so here, and the choice
/// shows that page instead of sending the job blind.
/// </param>
/// <param name="IsFallback">
/// True for a choice that leaves the application, such as the LABELVIEW path a label still has. A
/// fallback is shown below the job's own actions, so it is never mistaken for the ordinary print.
/// </param>
public sealed record Model_PrintControlItem(
    string Label,
    string ActionKey,
    bool IsPrimaryAction,
    Enum_PrintWindowPage? OpensPage = null,
    bool IsFallback = false
);
