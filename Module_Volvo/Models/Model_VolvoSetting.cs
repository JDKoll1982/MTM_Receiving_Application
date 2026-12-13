using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace MTM_Receiving_Application.Module_Volvo.Models;

/// <summary>
/// Represents a configurable setting for the Volvo module
/// Database Table: settings_module_volvo
/// </summary>
public partial class Model_VolvoSetting : ObservableObject
{
    [ObservableProperty]
    public partial string SettingKey { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string SettingValue { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string SettingType { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Category { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? Description { get; set; }

    [ObservableProperty]
    public partial string DefaultValue { get; set; } = string.Empty;

    [ObservableProperty]
    public partial int? MinValue { get; set; }

    [ObservableProperty]
    public partial int? MaxValue { get; set; }

    [ObservableProperty]
    public partial DateTime ModifiedDate { get; set; } = DateTime.Now;

    [ObservableProperty]
    public partial string? ModifiedBy { get; set; }
}
