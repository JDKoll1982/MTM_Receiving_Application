using System.Collections.Generic;
using Material.Icons;
using MTM_Receiving_Application.Module_Core.Models.Enums;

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
)
{
    /// <summary>The authored title for a rich tooltip, or <c>null</c> for a compact one.</summary>
    public string? Title { get; init; }

    /// <summary>The optional footer shown below a rich tooltip's body.</summary>
    public string? Footer { get; init; }

    /// <summary>The authored icon for a rich tooltip, or <c>null</c> for a compact one.</summary>
    public MaterialIconKind? IconKind { get; init; }

    /// <summary>The authored severity that chooses the accent color and icon tone.</summary>
    public Enum_HelpSeverity Severity { get; init; } = Enum_HelpSeverity.Info;
}
