using CommunityToolkit.Mvvm.ComponentModel;

namespace MTM_Receiving_Application.Module_Core.Models.Core;

/// <summary>
/// Shared keyboard shortcut definition used by workflow views and settings pages.
/// </summary>
public partial class Model_KeyboardShortcutBinding : ObservableObject
{
    [ObservableProperty]
    public partial string Key { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsCtrlEnabled { get; set; }

    [ObservableProperty]
    public partial bool IsShiftEnabled { get; set; }

    [ObservableProperty]
    public partial bool IsAltEnabled { get; set; }

    [ObservableProperty]
    public partial bool IsWindowsEnabled { get; set; }

    /// <summary>
    /// Creates a deep copy so callers can safely edit settings without mutating shared instances.
    /// </summary>
    /// <returns>A copied shortcut binding.</returns>
    public Model_KeyboardShortcutBinding Clone() =>
        new()
        {
            Key = Key,
            IsCtrlEnabled = IsCtrlEnabled,
            IsShiftEnabled = IsShiftEnabled,
            IsAltEnabled = IsAltEnabled,
            IsWindowsEnabled = IsWindowsEnabled,
        };
}
