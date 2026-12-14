using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using MTM_Receiving_Application.Module_Core.Behaviors;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.Settings;
using MTM_Receiving_Application.Module_Shared.ViewModels;
using System.Text.Json;
using System.Diagnostics;
using MTM_Receiving_Application.Module_Receiving.Data;
using MTM_Receiving_Application.Module_Core.Helpers.Database;

namespace MTM_Receiving_Application.Module_Receiving.ViewModels;
public partial class ViewModel_Receiving_HeatLot : ViewModel_Receiving_StepBase
{
    private readonly IService_MySQL_ReceivingVendorVariable _vendorVariableService;
    private readonly IService_ReceivingWorkflow _workflowService;
    private readonly IService_Help _helpService;
    private readonly IService_ReceivingSettings _receivingSettings;

    [ObservableProperty]
    public partial ObservableCollection<Model_ReceivingLoad> Loads { get; set; } = new();

    // UI Text Properties (Loaded from Settings)
    [ObservableProperty]
    public partial string HeatLotHeaderText { get; set; } = "Load Entries";

    [ObservableProperty]
    public partial string HeatLotAutoFillText { get; set; } = "Auto-Fill";

    [ObservableProperty]
    public partial string HeatLotAutoFillTooltipText { get; set; } = "Fill blank heat numbers from rows above";

    [ObservableProperty]
    public partial string HeatLotLoadPrefixText { get; set; } = "Load #{0}";

    [ObservableProperty]
    public partial string HeatLotFieldHeaderText { get; set; } = "Heat/Lot Number (Optional)";

    [ObservableProperty]
    public partial string HeatLotFieldPlaceholderText { get; set; } = "Enter Heat or Lot Number";

    [ObservableProperty]
    public partial ObservableCollection<string> HeatLotPresetFillers { get; set; } = new();

    [ObservableProperty]
    public partial string SelectedHeatLotPresetFiller { get; set; } = string.Empty;

    [ObservableProperty]
    public partial Visibility UserSetVariableFieldVisibility { get; set; } = Visibility.Collapsed;

    [ObservableProperty]
    public partial string UserSetVariableFieldHeaderText { get; set; } = "User Set Variable";

    [ObservableProperty]
    public partial string UserSetVariableFieldPlaceholderText { get; set; } = "Enter variable value";

    [ObservableProperty]
    public partial string UserSetVariableAccessibilityName { get; set; } = "User Set Variable";

    private Model_ReceivingVendorVariableMapping? _activeVendorVariableMapping;

    // Accessibility Properties
    [ObservableProperty]
    public partial string HeatLotAccessibilityName { get; set; } = "Heat Lot Number";

    private string _currentPartId = string.Empty;

    public string CurrentPartId
    {
        get => _currentPartId;
        private set => SetProperty(ref _currentPartId, value);
    }

    private string _currentPartDescription = string.Empty;

    public string CurrentPartDescription
    {
        get => _currentPartDescription;
        private set => SetProperty(ref _currentPartDescription, value);
    }

    private string _currentPoNumber = string.Empty;

    /// <summary>
    /// PO number for the current guided entry, shown in the step card identity row.
    /// </summary>
    public string CurrentPoNumber
    {
        get => _currentPoNumber;
        private set
        {
            if (SetProperty(ref _currentPoNumber, value))
            {
                OnPropertyChanged(nameof(HasPoNumber));
            }
        }
    }

    /// <summary>True when a PO number exists, which drives the PO segment's visibility.</summary>
    public bool HasPoNumber => !string.IsNullOrWhiteSpace(CurrentPoNumber);

    public ViewModel_Receiving_HeatLot(
        IService_ReceivingWorkflow workflowService,
        IService_ReceivingValidation validationService,
        IService_Help helpService,
        IService_ReceivingSettings receivingSettings,
        IService_ErrorHandler errorHandler,
        IService_LoggingUtility logger,
        IService_Notification notificationService,
        IService_MySQL_ReceivingVendorVariable vendorVariableService
    )
        : base(errorHandler, logger, notificationService)
    {
        ArgumentNullException.ThrowIfNull(validationService);
        _workflowService = workflowService;
        _helpService = helpService;
        _receivingSettings = receivingSettings;
        _vendorVariableService = vendorVariableService ?? throw new ArgumentNullException(nameof(vendorVariableService));

        Activate();

        _ = LoadUITextAsync();
    }

    private async Task LoadUITextAsync()
    {
        try
        {
            HeatLotHeaderText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.HeatLotHeader
            );
            HeatLotAutoFillText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.HeatLotAutoFill
            );
            HeatLotAutoFillTooltipText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.HeatLotAutoFillTooltip
            );
            HeatLotLoadPrefixText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.HeatLotLoadPrefix
            );
            HeatLotFieldHeaderText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.HeatLotFieldHeader
            );
            HeatLotFieldPlaceholderText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.HeatLotFieldPlaceholder
            );
            HeatLotAccessibilityName = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.Accessibility.HeatLotNumber
            );

            await LoadHeatLotPresetFillersAsync();

            _logger.LogInfo("Heat/Lot UI text loaded from settings successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error loading Heat/Lot UI text from settings: {ex.Message}", ex);
        }
    }

    public string FormatHeatLotLoadLabel(int loadNumber)
    {
        return string.Format(HeatLotLoadPrefixText, loadNumber);
    }

    private async Task LoadHeatLotPresetFillersAsync(string? preferredSelection = null)
    {
        try
        {
            var presetFillersJson = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.HeatLotPresetFillers
            );

            ShowPresetFillers(
                DeserializeHeatLotPresetFillers(presetFillersJson),
                preferredSelection
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(
                $"Error loading Heat/Lot preset fillers from settings: {ex.Message}",
                ex
            );

            ShowPresetFillers(GetDefaultHeatLotPresetFillers(), preferredSelection);
        }
    }

    /// <summary>
    /// Replaces the list and picks the entry the operator had, or the first one when that entry is gone.
    /// </summary>
    private void ShowPresetFillers(IEnumerable<string> presets, string? preferredSelection)
    {
        var names = presets.ToList();

        Behavior_TextBoxCharacterCasing.RegisterHeatLotPresetFillers(names);
        HeatLotPresetFillers = new ObservableCollection<string>(names);
        SelectedHeatLotPresetFiller =
            names.FirstOrDefault(name =>
                string.Equals(name, preferredSelection, StringComparison.OrdinalIgnoreCase)
            ) ?? names.FirstOrDefault() ?? string.Empty;
    }

    /// <summary>Listens for workflow step changes while the hosting page is loaded.</summary>
    public void Activate()
    {
        _workflowService.StepChanged -= OnStepChanged;
        _workflowService.StepChanged += OnStepChanged;
    }

    /// <summary>Stops listening when the hosting page unloads.</summary>
    public void Deactivate()
    {
        _workflowService.StepChanged -= OnStepChanged;
    }

    private void OnStepChanged(object? sender, System.EventArgs e)
    {
        if (_workflowService.CurrentStep == Enum_ReceivingWorkflowStep.HeatLotEntry)
        {
            _ = OnNavigatedToAsync();
        }
    }

    [RelayCommand]
    private void ApplyHeatLotPreset()
    {
        if (string.IsNullOrWhiteSpace(SelectedHeatLotPresetFiller))
        {
            return;
        }

        foreach (var load in Loads)
        {
            load.HeatLotNumber = SelectedHeatLotPresetFiller;
        }
    }

    /// <summary>
    /// Saves the name in the box as a preset everyone on this site gets. The list is one system-scoped
    /// setting rather than a per-user one: the words the material handlers write on a heat tag are the
    /// same for everybody, and a name added at one terminal has to be there at the next.
    /// </summary>
    [RelayCommand]
    private async Task AddHeatLotPresetAsync()
    {
        var name = SelectedHeatLotPresetFiller?.Trim() ?? string.Empty;

        if (name.Length == 0)
        {
            ShowStatus("Type the preset name in the box first, then add it.");
            return;
        }

        var known = HeatLotPresetFillers.FirstOrDefault(preset =>
            string.Equals(preset, name, StringComparison.OrdinalIgnoreCase)
        );

        if (known is not null)
        {
            // Already a preset: select the stored spelling instead of saving a second copy.
            SelectedHeatLotPresetFiller = known;
            ShowStatus($"'{known}' is already a preset.");
            return;
        }

        try
        {
            var names = HeatLotPresetFillers.Append(name).ToList();

            await _receivingSettings.SaveStringAsync(
                ReceivingSettingsKeys.UiText.HeatLotPresetFillers,
                JsonSerializer.Serialize(names)
            );

            // The save reports only that it was called, so the list is read back: what the page shows is
            // what the next terminal will load, not what this page hoped it stored.
            var stored = DeserializeHeatLotPresetFillers(
                    await _receivingSettings.GetStringAsync(
                        ReceivingSettingsKeys.UiText.HeatLotPresetFillers
                    )
                )
                .ToList();

            if (!stored.Any(preset => string.Equals(preset, name, StringComparison.OrdinalIgnoreCase)))
            {
                _logger.LogError(
                    $"The heat/lot preset '{name}' was not stored, so the saved list was left as it was."
                );
                ShowStatus($"'{name}' could not be saved as a preset.", InfoBarSeverity.Error);
                return;
            }

            ShowPresetFillers(stored, name);
            ShowStatus($"'{name}' was added to the preset fillers.", InfoBarSeverity.Success);
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error saving the heat/lot preset '{name}': {ex.Message}", ex);
            ShowStatus($"'{name}' could not be saved as a preset.", InfoBarSeverity.Error);
        }
    }

    public async Task OnNavigatedToAsync()
    {
        IEnumerable<Model_ReceivingLoad> sessionLoads = _workflowService.CurrentSession is null
            ? new List<Model_ReceivingLoad>()
            : _workflowService.CurrentSession.Loads;
        Loads = new ObservableCollection<Model_ReceivingLoad>(sessionLoads);
        RefreshReceiptLotMarkings(Loads);

        RefreshCurrentPartInfo();

        // The presets are site-wide, so a name another terminal added has to be in the list when this
        // page is entered, not only when the application started.
        await LoadHeatLotPresetFillersAsync(SelectedHeatLotPresetFiller);

        await RefreshVendorVariableFieldAsync();

        await Task.CompletedTask;
    }

    [RelayCommand]
    private void AutoFill()
    {
        // Fill down logic:
        // Iterate through loads. If a load has a blank HeatLotNumber,
        // copy it from the previous load (if available).
        for (int i = 1; i < Loads.Count; i++)
        {
            var currentLoad = Loads[i];
            var prevLoad = Loads[i - 1];

            if (
                string.IsNullOrWhiteSpace(currentLoad.HeatLotNumber)
                && !string.IsNullOrWhiteSpace(prevLoad.HeatLotNumber)
            )
            {
                currentLoad.HeatLotNumber = prevLoad.HeatLotNumber;
            }
        }
    }

    [RelayCommand]
    private Task ValidateAndContinueAsync()
    {
        // Set "Not Entered" for any blank heat/lot fields before advancing
        PrepareHeatLotFields();

        // Validation logic is handled by Service_ReceivingWorkflow when advancing
        return Task.CompletedTask;
    }

    /// <summary>
    /// Ensures all heat/lot fields have a value. Sets "Nothing Entered" for blank fields.
    /// </summary>
    private void PrepareHeatLotFields()
    {
        foreach (var load in Loads)
        {
            if (string.IsNullOrWhiteSpace(load.HeatLotNumber))
            {
                load.HeatLotNumber = "Nothing Entered";
            }
        }
    }

    private void RefreshCurrentPartInfo()
    {
        CurrentPartId = _workflowService.CurrentPart?.PartID?.Trim() ?? string.Empty;
        CurrentPartDescription = _workflowService.CurrentPart?.Description?.Trim() ?? string.Empty;
        CurrentPoNumber = _workflowService.CurrentPONumber?.Trim() ?? string.Empty;
    }

    private static IEnumerable<string> DeserializeHeatLotPresetFillers(string json)
    {
        try
        {
            var fillers = string.IsNullOrWhiteSpace(json)
                ? GetDefaultHeatLotPresetFillers()
                : JsonSerializer.Deserialize<string[]>(json) ?? GetDefaultHeatLotPresetFillers();

            return fillers.Where(static item => string.IsNullOrWhiteSpace(item) is false).Select(
                item => item.Trim()
            );
        }
        catch
        {
            return GetDefaultHeatLotPresetFillers();
        }
    }

    private static IReadOnlyList<string> GetDefaultHeatLotPresetFillers()
    {
        return
        (string[])[
            "Refer to Vendor Tag",
            "N/A",
            "Old Coil",
            "Old Flatstock",
            "Old Product",
        ];
    }

    private async Task RefreshVendorVariableFieldAsync()
    {
        try
        {
            var currentVendorName = _workflowService.CurrentPOVendor;
            if (string.IsNullOrWhiteSpace(currentVendorName))
            {
                _activeVendorVariableMapping = null;
            }
            else
            {
                #if DEBUG
                Debug.WriteLine($"[ViewModel_Receiving_HeatLot] RefreshVendorVariableFieldAsync: querying service for vendor='{currentVendorName.Trim()}'");
                #endif
                var mappingResult = await _vendorVariableService.GetMappingByVendorAsync(currentVendorName.Trim());
                if (mappingResult.IsSuccess)
                {
                    _activeVendorVariableMapping = mappingResult.Data;
                }
                else
                {
                    _logger.LogError($"Unable to load vendor mapping from DB for '{currentVendorName}': {mappingResult.ErrorMessage}");
                    #if DEBUG
                    Debug.WriteLine($"[ViewModel_Receiving_HeatLot] Service error: {mappingResult.ErrorMessage}");
                    #endif
                    _activeVendorVariableMapping = null;
                }
            }

            if (_activeVendorVariableMapping is null)
            {
                UserSetVariableFieldVisibility = Visibility.Collapsed;
                UserSetVariableFieldHeaderText = "User Set Variable";
                UserSetVariableFieldPlaceholderText = "Enter variable value";
                UserSetVariableAccessibilityName = "User Set Variable";

                foreach (var load in Loads)
                {
                    load.UserSetCustomerName = currentVendorName ?? string.Empty;
                    load.UserSetVariable = string.Empty;
                    load.UserSetVariableFieldVisibility = Visibility.Collapsed;
                    load.UserSetVariableFieldHeaderText = "User Set Variable";
                    load.UserSetVariableFieldPlaceholderText = "Enter variable value";
                    load.UserSetVariableAccessibilityName = "User Set Variable";
                }

                return;
            }

            UserSetVariableFieldVisibility = Visibility.Visible;
            UserSetVariableFieldHeaderText = _activeVendorVariableMapping.VariableName;
            UserSetVariableFieldPlaceholderText =
                $"Enter {_activeVendorVariableMapping.VariableName}";
            UserSetVariableAccessibilityName = _activeVendorVariableMapping.VariableName;

            foreach (var load in Loads)
            {
                if (
                    string.Equals(
                        load.UserSetCustomerName,
                        currentVendorName,
                        StringComparison.OrdinalIgnoreCase
                    )
                    is false
                )
                {
                    load.UserSetVariable = string.Empty;
                }

                load.UserSetCustomerName = currentVendorName ?? string.Empty;
                load.UserSetVariableFieldVisibility = Visibility.Visible;
                load.UserSetVariableFieldHeaderText = _activeVendorVariableMapping.VariableName;
                load.UserSetVariableFieldPlaceholderText =
                    $"Enter {_activeVendorVariableMapping.VariableName}";
                load.UserSetVariableAccessibilityName =
                    _activeVendorVariableMapping.VariableName;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error loading vendor variable mapping: {ex.Message}", ex);
            UserSetVariableFieldVisibility = Visibility.Collapsed;
            UserSetVariableFieldHeaderText = "User Set Variable";
            UserSetVariableFieldPlaceholderText = "Enter variable value";
            UserSetVariableAccessibilityName = "User Set Variable";
        }
    }

    /// <summary>
    /// Shows contextual help for heat/lot entry
    /// </summary>
    [RelayCommand]
    private async Task ShowHelpAsync()
    {
        await _helpService.ShowHelpAsync("Receiving.HeatLot");
    }

    #region Help Content Helpers

    public string GetTooltip(string key) => _helpService.GetTooltip(key);

    public string GetPlaceholder(string key) => _helpService.GetPlaceholder(key);

    public string GetTip(string key) => _helpService.GetTip(key);

    #endregion
}
