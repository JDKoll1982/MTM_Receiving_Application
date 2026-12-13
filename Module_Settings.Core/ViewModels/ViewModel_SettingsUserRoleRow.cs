using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using MTM_Receiving_Application.Module_Core.Models.Systems;

namespace MTM_Receiving_Application.Module_Settings.Core.ViewModels;

/// <summary>
/// Row state for the Users and Privileges settings page.
/// </summary>
public partial class ViewModel_SettingsUserRoleRow : ObservableObject
{
    public required Model_User User { get; init; }

    [ObservableProperty]
    public partial string CurrentRoleName { get; set; } = "User";

    [ObservableProperty]
    public partial string SelectedRoleName { get; set; } = "User";

    [ObservableProperty]
    public partial bool CanEditRole { get; set; }

    public ObservableCollection<string> AvailableRoleNames { get; } = new();

    public string CurrentRoleDisplayName => $"Privilege: {CurrentRoleName}";

    public bool HasPendingRoleChange =>
        string.Equals(CurrentRoleName, SelectedRoleName, System.StringComparison.OrdinalIgnoreCase)
            is false;

    partial void OnSelectedRoleNameChanged(string value)
    {
        OnPropertyChanged(nameof(HasPendingRoleChange));
    }

    partial void OnCurrentRoleNameChanged(string value)
    {
        OnPropertyChanged(nameof(HasPendingRoleChange));
        OnPropertyChanged(nameof(CurrentRoleDisplayName));
    }
}
