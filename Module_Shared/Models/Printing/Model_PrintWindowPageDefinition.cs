using MTM_Receiving_Application.Module_Shared.Enums;

namespace MTM_Receiving_Application.Module_Shared.Models.Printing;

/// <summary>
/// One page the print window offers: which page it is and the wording the operator reads in the
/// window's own navigation.
/// </summary>
/// <param name="Kind">The page the window shows.</param>
/// <param name="Title">The wording in the window's navigation, for example <c>Print settings</c>.</param>
public sealed record Model_PrintWindowPageDefinition(Enum_PrintWindowPage Kind, string Title)
{
    /// <summary>The wording a page carries when it is shown on its own.</summary>
    /// <param name="kind">The page.</param>
    /// <returns>The page's title.</returns>
    public static string TitleFor(Enum_PrintWindowPage kind) =>
        kind switch
        {
            Enum_PrintWindowPage.Labels => "Labels",
            Enum_PrintWindowPage.MiniLabels => "Mini labels",
            Enum_PrintWindowPage.Cards => "Cards",
            Enum_PrintWindowPage.Settings => "Print settings",
            _ => "Document",
        };
}
