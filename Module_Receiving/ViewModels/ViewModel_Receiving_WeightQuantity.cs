using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Helpers;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.Settings;
using MTM_Receiving_Application.Module_Shared.ViewModels;

namespace MTM_Receiving_Application.Module_Receiving.ViewModels;
public partial class ViewModel_Receiving_WeightQuantity : ViewModel_Receiving_StepBase
{
    private readonly IService_ReceivingWorkflow _workflowService;
    private readonly IService_ReceivingValidation _validationService;
    private readonly IService_Help _helpService;
    private readonly IService_ReceivingSettings _receivingSettings;

    [ObservableProperty]
    public partial ObservableCollection<Model_ReceivingLoad> Loads { get; set; } = new();

    [ObservableProperty]
    public partial string WarningMessage { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool HasWarning { get; set; }

    public const string CurrentTotalWarningText =
        "Remember to validate Current Total to your Packing Slip!";

    public const string CurrentTotalMatchedText =
        "Correct value entered — Current Total matches the receiver.";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CurrentTotalReminderText))]
    public partial bool IsReceiverQuantityMatched { get; set; }

    public string CurrentTotalReminderText =>
        IsReceiverQuantityMatched ? CurrentTotalMatchedText : CurrentTotalWarningText;

    private string _currentTotal = string.Empty;
    private bool _animationsEnabled = true;

    public string CurrentTotal
    {
        get => _currentTotal;
        private set
        {
            if (_currentTotal == value)
            {
                return;
            }

            _currentTotal = value;
            OnPropertyChanged(nameof(CurrentTotal));
        }
    }

    /// <summary>
    /// Mirrors the system animation setting. When disabled the total stays readable as a static value.
    /// </summary>
    public bool AnimationsEnabled
    {
        get => _animationsEnabled;
        set
        {
            if (_animationsEnabled == value)
            {
                return;
            }

            _animationsEnabled = value;
            OnPropertyChanged(nameof(AnimationsEnabled));
            OnPropertyChanged(nameof(ShowStaticCurrentTotal));
        }
    }

    public bool ShowStaticCurrentTotal => !_animationsEnabled;

    /// <summary>Raised once per total change that should play the short reminder cue.</summary>
    public event EventHandler? CurrentTotalCueRequested;

    /// <summary>Raised when the workflow moves off this step so a running cue can stop.</summary>
    public event EventHandler? StepHidden;

    [ObservableProperty]
    public partial string CurrentPartId { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string CurrentPartDescription { get; set; } = string.Empty;

    /// <summary>
    /// PO number for the current guided entry, shown in the step card identity row.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPoNumber))]
    public partial string CurrentPoNumber { get; set; } = string.Empty;

    /// <summary>True when a PO number exists, which drives the PO segment's visibility.</summary>
    public bool HasPoNumber => !string.IsNullOrWhiteSpace(CurrentPoNumber);

    [ObservableProperty]
    public partial int CurrentNumberOfLoads { get; set; }

    // UI Text Properties (Loaded from Settings)
    [ObservableProperty]
    public partial string WeightQuantityHeaderText { get; set; } = "Weight/Quantity";

    [ObservableProperty]
    public partial string WeightQuantityPlaceholderText { get; set; } = "Enter whole number";

    [ObservableProperty]
    public partial string WeightQuantityAutoFillText { get; set; } = "Auto Fill";

    // Accessibility Properties
    [ObservableProperty]
    public partial string WeightQuantityAccessibilityName { get; set; } = "Weight Quantity";

    public ViewModel_Receiving_WeightQuantity(
        IService_ReceivingWorkflow workflowService,
        IService_ReceivingValidation validationService,
        IService_Help helpService,
        IService_ReceivingSettings receivingSettings,
        IService_ErrorHandler errorHandler,
        IService_LoggingUtility logger,
        IService_Notification notificationService
    )
        : base(errorHandler, logger, notificationService)
    {
        _workflowService = workflowService;
        _validationService = validationService;
        _helpService = helpService;
        _receivingSettings = receivingSettings;

        Activate();

        _ = LoadUITextAsync();
    }

    private async Task LoadUITextAsync()
    {
        try
        {
            WeightQuantityHeaderText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.WeightQuantityHeader
            );
            WeightQuantityPlaceholderText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.WeightQuantityPlaceholder
            );
            WeightQuantityAccessibilityName = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.Accessibility.WeightQuantityInput
            );

            _logger.LogInfo("Weight/Quantity UI text loaded from settings successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(
                $"Error loading Weight/Quantity UI text from settings: {ex.Message}",
                ex
            );
        }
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

    private void OnStepChanged(object? sender, EventArgs e)
    {
        if (_workflowService.CurrentStep == Enum_ReceivingWorkflowStep.WeightQuantityEntry)
        {
            _ = OnNavigatedToAsync();
            return;
        }

        StepHidden?.Invoke(this, EventArgs.Empty);
    }

    public async Task OnNavigatedToAsync()
    {
        UpdateHeaderInfo();
        // Refresh loads from session
        IEnumerable<Model_ReceivingLoad> sessionLoads = _workflowService.CurrentSession is null
            ? new List<Model_ReceivingLoad>()
            : _workflowService.CurrentSession.Loads;
        Loads = new ObservableCollection<Model_ReceivingLoad>(sessionLoads);
        RefreshReceiptLotMarkings(Loads);

        UpdateCurrentTotal();
        await CheckSameDayReceivingAsync();
    }

    /// <summary>
    /// Refreshes header values for part and load counts.
    /// </summary>
    private void UpdateHeaderInfo()
    {
        var part = _workflowService.CurrentPart;
        CurrentPartId = part?.PartID ?? string.Empty;
        CurrentPartDescription = part?.Description ?? string.Empty;
        CurrentPoNumber = _workflowService.CurrentPONumber?.Trim() ?? string.Empty;
        CurrentNumberOfLoads = _workflowService.NumberOfLoads;
    }

    private async Task CheckSameDayReceivingAsync()
    {
        HasWarning = false;
        WarningMessage = string.Empty;

        if (_workflowService.CurrentSession.IsNonPO)
        {
            return;
        }

        var poNumber = _workflowService.CurrentPONumber;
        var partId = _workflowService.CurrentPart?.PartID;

        if (string.IsNullOrEmpty(poNumber) || string.IsNullOrEmpty(partId))
        {
            return;
        }

        try
        {
            var totalWeight = Loads.Sum(static load => load.WeightQuantity);
            var validation = await _validationService.CheckSameDayReceivingAsync(
                poNumber,
                partId,
                totalWeight
            );
            if (
                validation.Severity == Enum_ValidationSeverity.Warning
                && string.IsNullOrWhiteSpace(validation.Message) is false
            )
            {
                HasWarning = true;
                WarningMessage = validation.Message;
            }
        }
        catch (Exception ex)
        {
            await _errorHandler.LogErrorAsync(
                "Failed to check same-day receiving",
                Enum_ErrorSeverity.Warning,
                ex
            );
        }
    }

    [RelayCommand]
    private async Task ValidateAndContinueAsync()
    {
        foreach (var load in Loads)
        {
            var result = await _validationService.ValidateWeightQuantityAsync(
                load.WeightQuantity
            );
            if (!result.IsValid)
            {
                await _errorHandler.HandleErrorAsync(
                    "There is a Load with a Weight Quantity error.",
                    Enum_ErrorSeverity.Warning
                );
                return;
            }
        }

        if (!_workflowService.CurrentSession.IsNonPO && _workflowService.CurrentPart != null)
        {
            var totalWeight = Loads.Sum(l => l.WeightQuantity);
            var validation = await _validationService.ValidateAgainstPOQuantityAsync(
                totalWeight,
                _workflowService.CurrentPart.QtyOrdered,
                _workflowService.CurrentPart.PartID
            );

            if (
                validation.Severity == Enum_ValidationSeverity.Warning
                && string.IsNullOrWhiteSpace(validation.Message) is false
            )
            {
                WarningMessage = validation.Message;
                HasWarning = true;
            }
        }

        UpdateCurrentTotal();
    }

    private void HookLoadTracking(ObservableCollection<Model_ReceivingLoad> loads)
    {
        ArgumentNullException.ThrowIfNull(loads);

        loads.CollectionChanged += Loads_CollectionChanged;

        foreach (var load in loads)
        {
            load.PropertyChanged += Load_PropertyChanged;
        }

        UpdateCurrentTotal();
    }

    private void UnhookLoadTracking(ObservableCollection<Model_ReceivingLoad> loads)
    {
        ArgumentNullException.ThrowIfNull(loads);

        loads.CollectionChanged -= Loads_CollectionChanged;

        foreach (var load in loads)
        {
            load.PropertyChanged -= Load_PropertyChanged;
        }
    }

    partial void OnLoadsChanging(
        ObservableCollection<Model_ReceivingLoad> oldValue,        ObservableCollection<Model_ReceivingLoad> newValue
    )
    {
        if (oldValue is not null)
        {
            UnhookLoadTracking(oldValue);
        }
    }

    partial void OnLoadsChanged(ObservableCollection<Model_ReceivingLoad> value)
    {
        HookLoadTracking(value);
    }

    private void Loads_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.OldItems is not null)
        {
            foreach (Model_ReceivingLoad load in e.OldItems)
            {
                load.PropertyChanged -= Load_PropertyChanged;
            }
        }

        if (e.NewItems is not null)
        {
            foreach (Model_ReceivingLoad load in e.NewItems)
            {
                load.PropertyChanged += Load_PropertyChanged;
            }
        }

        UpdateCurrentTotal();
    }

    private void Load_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is not Model_ReceivingLoad)
        {
            return;
        }

        UpdateCurrentTotal();
    }

    private void UpdateCurrentTotal()
    {
        var totalValue = Loads.Sum(load => load.WeightQuantity);
        var nextTotal = totalValue.ToString("N2");
        UpdateReceiverQuantityMatch(totalValue);

        if (string.Equals(_currentTotal, nextTotal, StringComparison.Ordinal))
        {
            return;
        }

        CurrentTotal = nextTotal;
        if (ShowStaticCurrentTotal)
        {
            return;
        }

        CurrentTotalCueRequested?.Invoke(this, EventArgs.Empty);
    }

    private void UpdateReceiverQuantityMatch(decimal totalValue)
    {
        var isMatched =
            _workflowService.IsByReceiverFlow
            && _workflowService.SelectedReceiver is { } receiver
            && Loads.Count > 0
            && totalValue == receiver.QtyReceived;

        IsReceiverQuantityMatched = isMatched;
    }

    [RelayCommand]
    private void AutoFill()
    {
        Helper_ReceivingAutoFill.AutoFillWeightQuantity(Loads);
    }

    /// <summary>
    /// Shows contextual help for weight/quantity entry
    /// </summary>
    [RelayCommand]
    private async Task ShowHelpAsync()
    {
        await _helpService.ShowHelpAsync("Receiving.WeightQuantity");
    }

    #region Help Content Helpers

    public string GetTooltip(string key) => _helpService.GetTooltip(key);

    public string GetPlaceholder(string key) => _helpService.GetPlaceholder(key);

    public string GetTip(string key) => _helpService.GetTip(key);

    #endregion
}
