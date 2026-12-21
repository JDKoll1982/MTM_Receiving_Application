using System.Collections.Generic;

namespace MTM_Receiving_Application.Module_Shared.Services;

/// <summary>
/// The text and metadata a tooltip resolves to before its custom chrome is built.
/// </summary>
/// <param name="Text">The sentence the tooltip shows.</param>
/// <param name="AssociatedFiles">Where the tooltip's state lives, shown by developer tooling.</param>
/// <param name="IsDeveloperMode">Whether the signed-in user holds the Developer role.</param>
public sealed record Model_TooltipPresentation(
    string Text,
    IReadOnlyList<string> AssociatedFiles,
    bool IsDeveloperMode
);
