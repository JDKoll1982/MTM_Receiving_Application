namespace MTM_Receiving_Application.Module_Shared.Models.Printing;

/// <summary>
/// One choice the print control offers: the ordinary print, the preview, a label the surface prints
/// itself, or the LABELVIEW fallback a label still has.
/// </summary>
/// <param name="Label">The wording the operator sees, exactly as the surface has always shown it.</param>
/// <param name="ActionKey">The stable key the control runs, never the wording.</param>
/// <param name="IsPrimaryAction">True for the one action the button itself performs.</param>
public sealed record Model_PrintControlItem(string Label, string ActionKey, bool IsPrimaryAction);
