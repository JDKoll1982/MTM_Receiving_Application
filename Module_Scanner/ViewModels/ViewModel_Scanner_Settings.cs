using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Scanner.Contracts;
using MTM_Receiving_Application.Module_Scanner.Models;
using MTM_Receiving_Application.Module_Shared.ViewModels;

namespace MTM_Receiving_Application.Module_Scanner.ViewModels;

/// <summary>
/// ViewModel for the scanner Settings page (sending profiles).
/// </summary>
public partial class ViewModel_Scanner_Settings : ViewModel_Shared_Base
{
    private readonly IService_ScannerNavigation _navigationService;
    private readonly IService_ScannerWorkflow _workflowService;

    [ObservableProperty]
    public partial ObservableCollection<Model_ScannerProfile> Profiles { get; set; } = [];

    [ObservableProperty]
    public partial Model_ScannerProfile? SelectedProfile { get; set; }

    [ObservableProperty]
    public partial string OwnerUserId { get; set; } = Environment.UserName;

    [ObservableProperty]
    public partial string ProfileName { get; set; } = "Default";

    [ObservableProperty]
    public partial string TargetExecutableName { get; set; } = "VMINVENT.exe";

    [ObservableProperty]
    public partial string AppWindowTitle { get; set; } = "Inventory Transfers";

    [ObservableProperty]
    public partial string TargetChildWindowTitle { get; set; } = "Inventory Transfers";

    [ObservableProperty]
    public partial string AppWindowClass { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string FromWarehouseDefault { get; set; } = "002";

    [ObservableProperty]
    public partial string ToWarehouseDefault { get; set; } = "002";

    [ObservableProperty]
    public partial bool RequireExactTitleMatch { get; set; }

    [ObservableProperty]
    public partial double ActivationDelayMs { get; set; } = 250;

    [ObservableProperty]
    public partial double DelayBetweenFieldsMs { get; set; } = 50;

    [ObservableProperty]
    public partial double PauseAfterItemMs { get; set; } = 150;

    [ObservableProperty]
    public partial double PopupTimeoutMs { get; set; } = 1500;

    [ObservableProperty]
    public partial double PopupCloseTimeoutMs { get; set; } = 1500;

    [ObservableProperty]
    public partial string SendShortcutChord { get; set; } = "Ctrl+Alt+M";

    [ObservableProperty]
    public partial bool AllowAdvancedTiming { get; set; }

    public ViewModel_Scanner_Settings(
        IService_ScannerNavigation navigationService,
        IService_ScannerWorkflow workflowService,
        IService_ErrorHandler errorHandler,
        IService_LoggingUtility logger,
        IService_Notification notificationService
    )
        : base(errorHandler, logger, notificationService)
    {
        ArgumentNullException.ThrowIfNull(navigationService);
        ArgumentNullException.ThrowIfNull(workflowService);
        _navigationService = navigationService;
        _workflowService = workflowService;
    }

    [RelayCommand]
    private void NavigateToWorkbench()
    {
        _navigationService.ShowWorkbench();
    }

    [RelayCommand]
    private void NavigateToSettings()
    {
        _navigationService.ShowSettings();
    }

    [RelayCommand]
    public async Task LoadProfilesAsync()
    {
        IsBusy = true;
        try
        {
            var result = await _workflowService.GetProfilesAsync(OwnerUserId);
            if (!result.Success || result.Data is null)
            {
                ShowStatus(
                    string.IsNullOrWhiteSpace(result.ErrorMessage)
                        ? "Unable to load Transaction Assistant profiles."
                        : result.ErrorMessage,
                    InfoBarSeverity.Error
                );
                return;
            }

            Profiles = [.. result.Data
                .OrderByDescending(profile => profile.IsDefaultForUser)
                .ThenBy(profile => profile.ProfileName)];

            SelectedProfile = Profiles.FirstOrDefault();
            if (SelectedProfile is not null)
            {
                ApplyProfileToEditor(SelectedProfile);
            }

            ShowStatus($"Loaded {Profiles.Count} Transaction Assistant profiles.", InfoBarSeverity.Success);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task SaveProfileAsync()
    {
        if (string.IsNullOrWhiteSpace(TargetExecutableName))
        {
            ShowStatus("Target executable name is required.", InfoBarSeverity.Warning);
            return;
        }

        if (string.IsNullOrWhiteSpace(TargetChildWindowTitle))
        {
            ShowStatus("Target child screen title is required.", InfoBarSeverity.Warning);
            return;
        }

        var normalizedProfileName = ProfileName.Trim();
        var duplicateProfileExists = Profiles.Any(profile =>
            string.Equals(profile.ProfileName, normalizedProfileName, StringComparison.OrdinalIgnoreCase)
            && (SelectedProfile is null || profile.ProfileId != SelectedProfile.ProfileId));

        if (duplicateProfileExists)
        {
            ShowStatus("A profile with this name already exists.", InfoBarSeverity.Warning);
            return;
        }

        var profile = new Model_ScannerProfile
        {
            ProfileId = SelectedProfile?.ProfileId ?? Guid.NewGuid(),
            OwnerUserId = OwnerUserId,
            ProfileName = normalizedProfileName,
            IsDefaultForUser = SelectedProfile?.IsDefaultForUser ?? Profiles.Count == 0,
            TargetExecutableName = TargetExecutableName.Trim(),
            AppWindowTitle = AppWindowTitle.Trim(),
            TargetChildWindowTitle = TargetChildWindowTitle.Trim(),
            AppWindowClass = AppWindowClass.Trim(),
            RequireExactTitleMatch = RequireExactTitleMatch,
            FromWarehouseDefault = FromWarehouseDefault.Trim(),
            ToWarehouseDefault = ToWarehouseDefault.Trim(),
            ActivationDelayMs = Convert.ToInt32(ActivationDelayMs),
            DelayBetweenFieldsMs = Convert.ToInt32(DelayBetweenFieldsMs),
            PauseAfterItemMs = Convert.ToInt32(PauseAfterItemMs),
            PopupTimeoutMs = Convert.ToInt32(PopupTimeoutMs),
            PopupCloseTimeoutMs = Convert.ToInt32(PopupCloseTimeoutMs),
            SendShortcutChord = SendShortcutChord.Trim(),
            AllowAdvancedTiming = AllowAdvancedTiming,
        };

        var result = await _workflowService.SaveProfileAsync(profile);
        if (!result.Success || result.Data is null)
        {
            ShowStatus(
                string.IsNullOrWhiteSpace(result.ErrorMessage)
                    ? "Unable to save Transaction Assistant profile."
                    : result.ErrorMessage,
                InfoBarSeverity.Error
            );
            return;
        }

        await LoadProfilesAsync();
        ShowStatus("Transaction Assistant profile saved.", InfoBarSeverity.Success);
    }

    [RelayCommand]
    private async Task DeleteProfileAsync()
    {
        if (SelectedProfile is null)
        {
            ShowStatus("Select a profile before deleting.", InfoBarSeverity.Warning);
            return;
        }

        var result = await _workflowService.DeleteProfileAsync(
            SelectedProfile.ProfileId,
            OwnerUserId
        );
        if (!result.Success)
        {
            ShowStatus(
                string.IsNullOrWhiteSpace(result.ErrorMessage)
                    ? "Unable to delete Transaction Assistant profile."
                    : result.ErrorMessage,
                InfoBarSeverity.Error
            );
            return;
        }

        SelectedProfile = null;
        await LoadProfilesAsync();
        ShowStatus("Transaction Assistant profile deleted.", InfoBarSeverity.Success);
    }

    [RelayCommand]
    private async Task SetDefaultProfileAsync()
    {
        if (SelectedProfile is null)
        {
            ShowStatus("Select a profile before setting it as default.", InfoBarSeverity.Warning);
            return;
        }

        var result = await _workflowService.SetDefaultProfileAsync(
            SelectedProfile.ProfileId,
            OwnerUserId
        );
        if (!result.Success)
        {
            ShowStatus(
                string.IsNullOrWhiteSpace(result.ErrorMessage)
                    ? "Unable to set the default Transaction Assistant profile."
                    : result.ErrorMessage,
                InfoBarSeverity.Error
            );
            return;
        }

        await LoadProfilesAsync();
        ShowStatus("Default Transaction Assistant profile updated.", InfoBarSeverity.Success);
    }

    partial void OnSelectedProfileChanged(Model_ScannerProfile? value)
    {
        if (value is not null)
        {
            ApplyProfileToEditor(value);
        }
    }

    private void ApplyProfileToEditor(Model_ScannerProfile profile)
    {
        ProfileName = profile.ProfileName;
        TargetExecutableName = profile.TargetExecutableName;
        AppWindowTitle = profile.AppWindowTitle;
        TargetChildWindowTitle = profile.TargetChildWindowTitle;
        AppWindowClass = profile.AppWindowClass;
        RequireExactTitleMatch = profile.RequireExactTitleMatch;
        FromWarehouseDefault = profile.FromWarehouseDefault;
        ToWarehouseDefault = profile.ToWarehouseDefault;
        ActivationDelayMs = profile.ActivationDelayMs;
        DelayBetweenFieldsMs = profile.DelayBetweenFieldsMs;
        PauseAfterItemMs = profile.PauseAfterItemMs;
        PopupTimeoutMs = profile.PopupTimeoutMs;
        PopupCloseTimeoutMs = profile.PopupCloseTimeoutMs;
        SendShortcutChord = profile.SendShortcutChord;
        AllowAdvancedTiming = profile.AllowAdvancedTiming;
    }
}
