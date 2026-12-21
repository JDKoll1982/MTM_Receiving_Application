using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Shared.Services;

namespace MTM_Receiving_Application.Module_Shared.Contracts;

/// <summary>
/// Builds the application's shared custom tooltip: a themed card instead of the platform default,
/// with text resolved through the help service.
/// </summary>
public interface IService_SharedTooltip
{
    /// <summary>Resolves the text and metadata a tooltip presents before its chrome is built.</summary>
    /// <param name="resourceKey">
    /// Help-service tooltip key (for example <c>Button.Refresh</c>), or blank when the tooltip echoes a
    /// value instead.
    /// </param>
    /// <param name="associatedFiles">Where the tooltip's state lives, shown by developer tooling.</param>
    /// <param name="fallbackText">Text used when no key is set or the key resolves to nothing.</param>
    /// <returns>The resolved presentation.</returns>
    Model_TooltipPresentation ResolvePresentation(
        string? resourceKey,
        IEnumerable<string>? associatedFiles = null,
        string? fallbackText = null
    );

    /// <summary>Builds the styled tooltip for the given key or fallback text.</summary>
    /// <param name="resourceKey">Help-service tooltip key, or blank for a value-echo tooltip.</param>
    /// <param name="associatedFiles">Where the tooltip's state lives, shown by developer tooling.</param>
    /// <param name="fallbackText">Text used when no key is set or the key resolves to nothing.</param>
    /// <returns>A tooltip ready to attach to an element.</returns>
    ToolTip CreateTooltip(
        string? resourceKey,
        IEnumerable<string>? associatedFiles = null,
        string? fallbackText = null
    );

    /// <summary>Attaches the styled tooltip to an element.</summary>
    /// <param name="element">The element that shows the tooltip.</param>
    /// <param name="resourceKey">Help-service tooltip key, or blank for a value-echo tooltip.</param>
    /// <param name="associatedFiles">Where the tooltip's state lives, shown by developer tooling.</param>
    /// <param name="fallbackText">Text used when no key is set or the key resolves to nothing.</param>
    void ApplyToElement(
        FrameworkElement element,
        string? resourceKey,
        IEnumerable<string>? associatedFiles = null,
        string? fallbackText = null
    );
}
