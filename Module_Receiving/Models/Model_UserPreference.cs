using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace MTM_Receiving_Application.Module_Receiving.Models;

public partial class Model_UserPreference : ObservableObject
{
    /// <summary>Unique identifier (auto-increment)</summary>
    [ObservableProperty]
    public partial int PreferenceId { get; set; }

    /// <summary>Username (Windows username or PIN-authenticated user)</summary>
    [ObservableProperty]
    public partial string Username { get; set; } = string.Empty;

    /// <summary>Preferred package type: "Package" or "Pallet"</summary>
    [ObservableProperty]
    public partial string PreferredPackageType { get; set; } = "Package";

    /// <summary>Timestamp when preference was last updated</summary>
    [ObservableProperty]
    public partial DateTime LastUpdated { get; set; }

    /// <summary>Workstation identifier (for shared terminals)</summary>
    [ObservableProperty]
    public partial string Workstation { get; set; } = string.Empty;

    /// <summary>Default general mode</summary>
    [ObservableProperty]
    public partial string? DefaultMode { get; set; }

    /// <summary>Default receiving workflow mode</summary>
    [ObservableProperty]
    public partial string? DefaultReceivingMode { get; set; }

    /// <summary>Default dunnage workflow mode</summary>
    [ObservableProperty]
    public partial string? DefaultDunnageMode { get; set; }
}
