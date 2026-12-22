using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using Windows.UI;

namespace MTM_Receiving_Application.Module_Core.Helpers.UI;

/// <summary>
/// Picks the shell action bar's accent brush for a position.
/// </summary>
/// <remarks>
/// The bar colours a position by what it does rather than where it sits, so the choice is made
/// here and the views keep only the state. These are static functions because a window's XAML
/// cannot host a converter resource for <c>x:Bind</c>, and they run on the UI thread, which is
/// where a brush has to be made.
/// </remarks>
public static class Helper_ShellBrush
{
    private static Brush? s_modeAccent;

    /// <summary>
    /// Records the active module's accent so the mode chips can mark the current mode in the
    /// module's own colour instead of a fixed green. The shell sets this from
    /// <c>MainWindow.ApplyHeaderAccent</c>; null restores the default "this mode is on" hue.
    /// </summary>
    /// <param name="accent">The module's highlight brush, or null when the page has no module accent.</param>
    public static void SetModeAccent(Brush? accent) => s_modeAccent = accent;

    /// <summary>
    /// Gets the brush for an action position: green for a save, red for a way out, and the
    /// ordinary text colour otherwise.
    /// </summary>
    /// <param name="kind">What the position is for.</param>
    /// <returns>The brush to draw that position with.</returns>
    public static Brush ForActionKind(Enum_ShellActionKind kind) =>
        kind switch
        {
            Enum_ShellActionKind.Save => Success(),
            Enum_ShellActionKind.Back => Danger(),
            _ => PrimaryText(),
        };

    /// <summary>
    /// Gets the brush for a destructive action: the danger colour while it can be used, and the ordinary
    /// disabled text colour while it cannot, so a button that is switched off does not still shout red.
    /// </summary>
    /// <param name="isEnabled">True when the action can be used.</param>
    /// <returns>The brush to draw the action with.</returns>
    public static Brush DangerAction(bool isEnabled) => isEnabled ? Danger() : DisabledText();

    /// <summary>
    /// Gets the text brush for an entry-mode control, in the module accent while that mode is the
    /// active one.
    /// </summary>
    /// <param name="isActive">True when the operator is working in this mode.</param>
    /// <returns>The brush to draw the mode's label with.</returns>
    public static Brush ModeText(bool isActive) => isActive ? ModeAccent() : PrimaryText();

    /// <summary>
    /// Gets the border brush for an entry-mode control: the module accent while the mode is active,
    /// otherwise the theme card stroke, so every chip reads as the same pill.
    /// </summary>
    /// <param name="isActive">True when the operator is working in this mode.</param>
    /// <returns>The brush to draw the chip's outline with.</returns>
    public static Brush ModeBorder(bool isActive) =>
        isActive
            ? ModeAccent()
            : Resolve("CardStrokeColorDefaultBrush", Color.FromArgb(255, 0x3A, 0x3A, 0x3A));

    /// <summary>
    /// Gets the fill for an entry-mode control: a subtle tint while the mode is active, otherwise
    /// the ordinary card surface, so the active chip reads as pressed without losing its outline.
    /// </summary>
    /// <param name="isActive">True when the operator is working in this mode.</param>
    /// <returns>The brush to fill the mode's chip with.</returns>
    public static Brush ModeBackground(bool isActive) =>
        isActive
            ? Resolve("SubtleFillColorSecondaryBrush", Color.FromArgb(255, 0x2D, 0x2D, 0x2D))
            : Resolve("CardBackgroundFillColorDefaultBrush", Color.FromArgb(255, 0x28, 0x28, 0x28));

    /// <summary>
    /// Gets the brush for the active-mode mark that sits along the top edge of a chip.
    /// </summary>
    /// <param name="isActive">True when the operator is working in this mode.</param>
    /// <returns>The accent brush while active, transparent otherwise.</returns>
    public static Brush ModeIndicator(bool isActive) =>
        isActive ? ModeAccent() : new SolidColorBrush(Colors.Transparent);

    private static Brush ModeAccent() => s_modeAccent ?? Success();

    private static Brush Success() =>
        Resolve("ShellSuccessBrush", Color.FromArgb(255, 0x0F, 0x7B, 0x0F));

    private static Brush Danger() =>
        Resolve("ShellDangerBrush", Color.FromArgb(255, 0xC4, 0x2B, 0x1C));

    private static Brush PrimaryText() =>
        Resolve("TextFillColorPrimaryBrush", Color.FromArgb(255, 0xFF, 0xFF, 0xFF));

    private static Brush DisabledText() =>
        Resolve("TextFillColorDisabledBrush", Color.FromArgb(255, 0x5D, 0x5D, 0x5D));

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
