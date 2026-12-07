using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using Windows.UI;

namespace MTM_Receiving_Application.Module_Core.Helpers.UI;

/// <summary>
/// Picks the mark and the brush for the master label dialog's status line.
/// </summary>
/// <remarks>
/// The status line carries one glyph and one colour for five states, so the choice is made here
/// rather than in five near-identical XAML blocks. These are static functions because a dialog's
/// content template cannot host a converter resource for <c>x:Bind</c>.
/// </remarks>
public static class Helper_MasterLabelStatus
{
    /// <summary>
    /// Gets the Segoe glyph for a status tone.
    /// </summary>
    /// <param name="status">The tone the view model reports.</param>
    /// <returns>The glyph to draw.</returns>
    public static string GlyphFor(Enum_MasterLabelStatus status) =>
        status switch
        {
            Enum_MasterLabelStatus.Success => "\uE930",
            Enum_MasterLabelStatus.Warning => "\uE7BA",
            Enum_MasterLabelStatus.Failure => "\uEA39",
            _ => "\uE946",
        };

    /// <summary>
    /// Gets the brush for a status tone: green for success, amber for a refusal, red for a failure,
    /// the accent for a hint, and the ordinary text colour otherwise.
    /// </summary>
    /// <param name="status">The tone the view model reports.</param>
    /// <returns>The brush to draw the glyph with.</returns>
    public static Brush BrushFor(Enum_MasterLabelStatus status) =>
        status switch
        {
            Enum_MasterLabelStatus.Success => Resolve(
                "ShellSuccessBrush",
                Color.FromArgb(255, 0x0F, 0x7B, 0x0F)
            ),
            Enum_MasterLabelStatus.Warning => Resolve(
                "SystemFillColorCautionBrush",
                Color.FromArgb(255, 0x9D, 0x5D, 0x00)
            ),
            Enum_MasterLabelStatus.Failure => Resolve(
                "SystemFillColorCriticalBrush",
                Color.FromArgb(255, 0xC4, 0x2B, 0x1C)
            ),
            Enum_MasterLabelStatus.Guidance => Resolve(
                "AccentTextFillColorPrimaryBrush",
                Color.FromArgb(255, 0x00, 0x5F, 0xB8)
            ),
            _ => Resolve(
                "TextFillColorSecondaryBrush",
                Color.FromArgb(255, 0x5D, 0x5D, 0x5D)
            ),
        };

    private static Brush Resolve(string key, Color fallback)
    {
        if (
            Application.Current?.Resources is { } resources
            && resources.TryGetValue(key, out var resolved)
            && resolved is Brush brush
        )
        {
            return brush;
        }

        return new SolidColorBrush(fallback);
    }
}
