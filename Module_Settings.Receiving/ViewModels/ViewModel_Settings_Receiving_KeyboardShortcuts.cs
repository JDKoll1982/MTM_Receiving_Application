using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Helpers.UI;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Settings.Core.Helpers;
using MTM_Receiving_Application.Module_Settings.Core.Models;
using MTM_Receiving_Application.Module_Settings.Receiving.Models;
using MTM_Receiving_Application.Module_Shared.ViewModels;

namespace MTM_Receiving_Application.Module_Settings.Receiving.ViewModels;

public sealed partial class ViewModel_Settings_Receiving_KeyboardShortcuts : ViewModel_Shared_Base
{
    private readonly IService_ReceivingShortcuts _receivingShortcuts;

    private bool _isLoading;
    private bool _isPersistingToggle;

    [ObservableProperty]
    public partial Model_KeyboardShortcutBinding ClearLabelDataShortcut { get; set; } = new();

    [ObservableProperty]
    public partial Model_KeyboardShortcutBinding NextStepShortcut { get; set; } = new();

    [ObservableProperty]
    public partial Model_KeyboardShortcutBinding BackStepShortcut { get; set; } = new();

    [ObservableProperty]
    public partial Model_KeyboardShortcutBinding HelpShortcut { get; set; } = new();

    [ObservableProperty]
    public partial bool IsToggleSimpleNavigationEnabled { get; set; } = true;

    [ObservableProperty]
    public partial string NextStepCurrentShortcutText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string BackStepCurrentShortcutText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string SimpleNavigationNoteText { get; set; } = string.Empty;

    /// <summary>
    /// The one print shortcut the operator can use: Ctrl+P runs the same print control the finish page
    /// shows, so it is listed beside the shortcuts that can be reassigned but is not one of them (FR-060).
    /// </summary>
    public string PrintShortcutNoteText { get; } =
        "Ctrl+P prints this receipt's labels from the finish page. It runs the same print action as the print button and cannot be reassigned.";

    public ViewModel_Settings_Receiving_KeyboardShortcuts(
        IService_ReceivingShortcuts receivingShortcuts,
        IService_ErrorHandler errorHandler,
        IService_LoggingUtility logger,
        IService_Notification notificationService
    )
        : base(errorHandler, logger, notificationService)
    {
        _receivingShortcuts =
            receivingShortcuts ?? throw new ArgumentNullException(nameof(receivingShortcuts));
        Title = "Receiving Keyboard Shortcuts";
        _ = LoadShortcutsAsync();
    }

    public IReadOnlyList<Model_Settings_KeyValueOption> AvailableKeys { get; } =
        Helper_Settings_KeyboardShortcutOptions.CommonKeys;

    partial void OnClearLabelDataShortcutChanged(
        Model_KeyboardShortcutBinding oldValue,        Model_KeyboardShortcutBinding newValue
    )
    {
        ReplaceBindingSubscription(oldValue, newValue);
    }

    partial void OnNextStepShortcutChanged(
        Model_KeyboardShortcutBinding oldValue,        Model_KeyboardShortcutBinding newValue
    )
    {
        ReplaceBindingSubscription(oldValue, newValue);
        RefreshNavigationShortcutText();
    }

    partial void OnBackStepShortcutChanged(
        Model_KeyboardShortcutBinding oldValue,        Model_KeyboardShortcutBinding newValue
    )
    {
        ReplaceBindingSubscription(oldValue, newValue);
        RefreshNavigationShortcutText();
    }

    partial void OnHelpShortcutChanged(
        Model_KeyboardShortcutBinding oldValue,        Model_KeyboardShortcutBinding newValue
    )
    {
        ReplaceBindingSubscription(oldValue, newValue);
    }

    partial void OnIsToggleSimpleNavigationEnabledChanged(bool value)
    {
        RefreshNavigationShortcutText();

        if (_isLoading || _isPersistingToggle)
        {
            return;
        }

        _ = PersistToggleSettingAsync(value);
    }

    [RelayCommand]
    private async Task SaveShortcutsAsync()
    {
        try
        {
            IsBusy = true;
            await _receivingShortcuts.SaveShortcutsAsync(CreateShortcutModel());
            ShowStatus("Receiving keyboard shortcuts saved.");
        }
        catch (Exception ex)
        {
            await _errorHandler.HandleErrorAsync(
                "Failed to save receiving keyboard shortcuts.",
                Enum_ErrorSeverity.Error,
                ex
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
        try
        {
            IsBusy = true;
            var defaults = Model_Settings_ReceivingShortcuts.CreateDefault();
            await _receivingShortcuts.SaveShortcutsAsync(defaults);
            ApplyShortcutModel(defaults);
            ShowStatus("Receiving keyboard shortcuts reset to defaults.");
        }
        catch (Exception ex)
        {
            await _errorHandler.HandleErrorAsync(
                "Failed to reset receiving keyboard shortcuts.",
                Enum_ErrorSeverity.Error,
                ex
            );
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task LoadShortcutsAsync()
    {
        try
        {
            _isLoading = true;
            var shortcuts = await _receivingShortcuts.GetShortcutsAsync();
            ApplyShortcutModel(shortcuts ?? Model_Settings_ReceivingShortcuts.CreateDefault());
        }
        catch (Exception ex)
        {
            await _errorHandler.HandleErrorAsync(
                "Failed to load receiving keyboard shortcuts.",
                Enum_ErrorSeverity.Warning,
                ex,
                false
            );
            ApplyShortcutModel(Model_Settings_ReceivingShortcuts.CreateDefault());
        }
        finally
        {
            _isLoading = false;
        }
    }

    private Model_Settings_ReceivingShortcuts CreateShortcutModel() =>
        new()
        {
            ClearLabelDataShortcut = ClearLabelDataShortcut.Clone(),
            NextStepShortcut = NextStepShortcut.Clone(),
            BackStepShortcut = BackStepShortcut.Clone(),
            HelpShortcut = HelpShortcut.Clone(),
            IsToggleSimpleNavigationEnabled = IsToggleSimpleNavigationEnabled,
        };

    private async Task PersistToggleSettingAsync(bool value)
    {
        try
        {
            _isPersistingToggle = true;
            await _receivingShortcuts.SaveToggleSimpleNavigationEnabledAsync(value);
            ShowStatus(
                value
                    ? "Ctrl+T simple navigation toggle enabled."
                    : "Ctrl+T simple navigation toggle disabled."
            );
        }
        catch (Exception ex)
        {
            await _errorHandler.HandleErrorAsync(
                "Failed to save the simple navigation toggle setting.",
                Enum_ErrorSeverity.Warning,
                ex,
                false
            );
        }
        finally
        {
            _isPersistingToggle = false;
        }
    }

    private void ApplyShortcutModel(Model_Settings_ReceivingShortcuts shortcuts)
    {
        _isLoading = true;
        ClearLabelDataShortcut = shortcuts.ClearLabelDataShortcut.Clone();
        NextStepShortcut = shortcuts.NextStepShortcut.Clone();
        BackStepShortcut = shortcuts.BackStepShortcut.Clone();
        HelpShortcut = shortcuts.HelpShortcut.Clone();
        IsToggleSimpleNavigationEnabled = shortcuts.IsToggleSimpleNavigationEnabled;
        RefreshNavigationShortcutText();
        _isLoading = false;
    }

    private void ReplaceBindingSubscription(
        Model_KeyboardShortcutBinding? oldValue,
        Model_KeyboardShortcutBinding? newValue
    )
    {
        if (oldValue != null)
        {
            oldValue.PropertyChanged -= ShortcutBinding_PropertyChanged;
        }

        if (newValue != null)
        {
            newValue.PropertyChanged += ShortcutBinding_PropertyChanged;
        }
    }

    private void ShortcutBinding_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        _ = e;
        RefreshNavigationShortcutText();
    }

    private void RefreshNavigationShortcutText()
    {
        NextStepCurrentShortcutText = Helper_KeyboardShortcuts.ToDisplayText(NextStepShortcut);
        BackStepCurrentShortcutText = Helper_KeyboardShortcuts.ToDisplayText(BackStepShortcut);

        SimpleNavigationNoteText = IsToggleSimpleNavigationEnabled
            ? "When Ctrl+T is active during the workflow, Next Step switches to Right Arrow and Back Step switches to Left Arrow until Ctrl+T is pressed again."
            : "Ctrl+T is disabled, so Next Step and Back Step stay on the configured shortcuts shown above.";
    }
}
