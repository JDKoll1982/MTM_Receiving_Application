using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace MTM_Receiving_Application.Module_Settings.Dunnage.Models;

public partial class Model_Settings_Dunnage_WaitlistNameRow : ObservableObject
{
    public int Id { get; init; }

    public string Category { get; init; } = string.Empty;

    public string PartId { get; init; } = string.Empty;

    public bool OriginalWaitlistItem { get; init; }

    public string OriginalWaitlistName { get; init; } = string.Empty;

    [ObservableProperty]
    public partial bool WaitlistItem { get; set; }

    [ObservableProperty]
    public partial string WaitlistName { get; set; } = string.Empty;

    public bool IsDirty =>
        WaitlistItem != OriginalWaitlistItem
        || string.Equals(
            WaitlistName?.Trim() ?? string.Empty,
            OriginalWaitlistName,
            StringComparison.Ordinal
        ) is false;
}
