using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Dunnage.Contracts;
using MTM_Receiving_Application.Module_Dunnage.Settings;
using MTM_Receiving_Application.Module_Shared.ViewModels;

namespace MTM_Receiving_Application.Module_Settings.Dunnage.ViewModels;

public sealed partial class ViewModel_Settings_Dunnage_UiUx : ViewModel_Shared_Base
{
    private readonly IService_DunnageSettings _dunnageSettings;

    [ObservableProperty]
    public partial bool EnableTypeImages { get; set; } = true;

    [ObservableProperty]
    public partial bool EnablePartImages { get; set; } = true;

    [ObservableProperty]
    public partial int DefaultThumbnailSize { get; set; } = 96;

    [ObservableProperty]
    public partial int MaximumImageFileSizeKb { get; set; } = 512;

    [ObservableProperty]
    public partial string DefaultVisualSource { get; set; } = "Part , Type then Icon";

    public ViewModel_Settings_Dunnage_UiUx(
        IService_DunnageSettings dunnageSettings,
        IService_ErrorHandler errorHandler,
        IService_LoggingUtility logger,
        IService_Notification notificationService
    )
        : base(errorHandler, logger, notificationService)
    {
        _dunnageSettings =
            dunnageSettings ?? throw new ArgumentNullException(nameof(dunnageSettings));
        Title = "Non-Inventoried Labels UI/UX";
        _ = LoadAsync();
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        try
        {
            IsBusy = true;
            await _dunnageSettings.SaveStringAsync(
                DunnageSettingsKeys.UiUx.EnableTypeImages,
                EnableTypeImages.ToString()
            );
            await _dunnageSettings.SaveStringAsync(
                DunnageSettingsKeys.UiUx.EnablePartImages,
                EnablePartImages.ToString()
            );
            await _dunnageSettings.SaveStringAsync(
                DunnageSettingsKeys.UiUx.DefaultThumbnailSize,
                DefaultThumbnailSize.ToString()
            );
            await _dunnageSettings.SaveStringAsync(
                DunnageSettingsKeys.UiUx.MaximumImageFileSizeKb,
                MaximumImageFileSizeKb.ToString()
            );
            await _dunnageSettings.SaveStringAsync(
                DunnageSettingsKeys.UiUx.DefaultVisualSource,
                DefaultVisualSource
            );
            ShowStatus("Non-Inventoried Labels UI/UX settings saved.", InfoBarSeverity.Success);
        }
        catch (Exception ex)
        {
            await _errorHandler.HandleErrorAsync(
                "Failed to save Non-Inventoried Labels UI/UX settings.",
                Enum_ErrorSeverity.Error,
                ex,
                true
            );
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ResetAsync()
    {
        await LoadAsync();
        ShowStatus("Non-Inventoried Labels UI/UX settings reset to current defaults.", InfoBarSeverity.Success);
    }

    private async Task LoadAsync()
    {
        try
        {
            EnableTypeImages = await _dunnageSettings.GetBoolAsync(
                DunnageSettingsKeys.UiUx.EnableTypeImages
            );
            EnablePartImages = await _dunnageSettings.GetBoolAsync(
                DunnageSettingsKeys.UiUx.EnablePartImages
            );
            DefaultThumbnailSize = await _dunnageSettings.GetIntAsync(
                DunnageSettingsKeys.UiUx.DefaultThumbnailSize
            );
            MaximumImageFileSizeKb = await _dunnageSettings.GetIntAsync(
                DunnageSettingsKeys.UiUx.MaximumImageFileSizeKb
            );
            DefaultVisualSource = await _dunnageSettings.GetStringAsync(
                DunnageSettingsKeys.UiUx.DefaultVisualSource
            );

            if (DefaultThumbnailSize <= 0)
            {
                DefaultThumbnailSize = 96;
            }

            if (MaximumImageFileSizeKb <= 0)
            {
                MaximumImageFileSizeKb = 512;
            }

            if (string.IsNullOrWhiteSpace(DefaultVisualSource))
            {
                DefaultVisualSource = "Part , Type then Icon";
            }
        }
        catch (Exception ex)
        {
            await _errorHandler.HandleErrorAsync(
                "Failed to load Non-Inventoried Labels UI/UX settings.",
                Enum_ErrorSeverity.Error,
                ex,
                true
            );
        }
    }
}
