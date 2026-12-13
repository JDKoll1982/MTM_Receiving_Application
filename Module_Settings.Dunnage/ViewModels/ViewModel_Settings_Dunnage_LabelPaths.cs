using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Dunnage.Contracts;
using MTM_Receiving_Application.Module_Shared.ViewModels;

namespace MTM_Receiving_Application.Module_Settings.Dunnage.ViewModels;

public partial class ViewModel_Settings_Dunnage_LabelPaths : ViewModel_Shared_Base
{
    private readonly IService_DunnageUserLabelSettings _userLabelSettings;
    private readonly IService_LabelViewLauncher _labelViewLauncher;

    [ObservableProperty]
    public partial string DunnageLabelPath { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string MasterLabelPath { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string MiniDunnageLabelPath { get; set; } = string.Empty;

    public ViewModel_Settings_Dunnage_LabelPaths(
        IService_DunnageUserLabelSettings userLabelSettings,
        IService_LabelViewLauncher labelViewLauncher,
        IService_ErrorHandler errorHandler,
        IService_LoggingUtility logger,
        IService_Notification notificationService
    )
        : base(errorHandler, logger, notificationService)
    {
        _userLabelSettings =
            userLabelSettings ?? throw new ArgumentNullException(nameof(userLabelSettings));
        _labelViewLauncher =
            labelViewLauncher ?? throw new ArgumentNullException(nameof(labelViewLauncher));
        StatusMessage = "Loading settings...";
        Title = "Non-Inventoried Label Paths";
        _ = LoadSettingsAsync();
    }

    [RelayCommand]
    private async Task OpenFolderAsync(string? configuredPath)
    {
        var result = await _labelViewLauncher.OpenFolderForPathAsync(configuredPath);
        if (!result.IsSuccess)
        {
            await _errorHandler.HandleDaoErrorAsync(result, nameof(OpenFolderAsync));
            return;
        }

        StatusMessage = "Opened File Explorer for the current path.";
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (IsBusy)
        {
            return;
        }

        if (!ValidateLabelPath(DunnageLabelPath, "Non-Inventoried Label"))
        {
            return;
        }

        if (!ValidateLabelPath(MasterLabelPath, "Master Label"))
        {
            return;
        }

        if (!ValidateLabelPath(MiniDunnageLabelPath, "Mini Non-Inventoried Label"))
        {
            return;
        }

        try
        {
            IsBusy = true;
            await _userLabelSettings.SaveDunnageLabelPathAsync(DunnageLabelPath ?? string.Empty);
            await _userLabelSettings.SaveMasterLabelPathAsync(MasterLabelPath ?? string.Empty);
            await _userLabelSettings.SaveMiniDunnageLabelPathAsync(
                MiniDunnageLabelPath ?? string.Empty
            );
            StatusMessage = "non-inventoried label paths saved.";
        }
        catch (Exception ex)
        {
            _errorHandler.HandleException(
                ex,
                Enum_ErrorSeverity.Medium,
                nameof(SaveAsync),
                nameof(ViewModel_Settings_Dunnage_LabelPaths)
            );
            StatusMessage = "Failed to save non-inventoried label path.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task LoadSettingsAsync()
    {
        try
        {
            IsBusy = true;
            DunnageLabelPath = await _userLabelSettings.GetDunnageLabelPathAsync();
            MasterLabelPath = await _userLabelSettings.GetMasterLabelPathAsync();
            StatusMessage = "non-inventoried label path loaded.";
            MiniDunnageLabelPath = await _userLabelSettings.GetMiniDunnageLabelPathAsync();
            StatusMessage = "non-inventoried label paths loaded.";
        }
        catch (Exception ex)
        {
            _errorHandler.HandleException(
                ex,
                Enum_ErrorSeverity.Medium,
                nameof(LoadSettingsAsync),
                nameof(ViewModel_Settings_Dunnage_LabelPaths)
            );
            StatusMessage = "Failed to load non-inventoried label path.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool ValidateLabelPath(string labelPath, string labelName)
    {
        if (string.IsNullOrWhiteSpace(labelPath))
        {
            return true;
        }

        if (_labelViewLauncher.IsLabelFilePathValid(labelPath))
        {
            return true;
        }

        StatusMessage = $"{labelName} must point to an existing .lbl file.";
        return false;
    }
}
