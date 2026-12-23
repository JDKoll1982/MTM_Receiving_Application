using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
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
using MTM_Receiving_Application.Module_ShipRec_Tools.Contracts;

namespace MTM_Receiving_Application.Module_Receiving.ViewModels;
public partial class ViewModel_Receiving_Review : ViewModel_Shared_Base
{
    private readonly IService_ReceivingWorkflow _workflowService;
    private readonly IService_Help _helpService;
    private readonly IService_ReceivingSettings _receivingSettings;
    private readonly IService_Tool_LotMarking _lotMarking;

/// <summary>
/// What the results page says about the lot shape treatment: the labels on this receipt whose part
/// number is on the enabled list, so each printed tag still needs its colored symbol added over it.
/// </summary>
public ObservableCollection<Model_ReceivingLotMarkingNeed> LotMarkingNeeds { get; } = [];

/// <summary>True when at least one label on the receipt carries a lot symbol.</summary>
public bool HasLotMarkingNeeds => LotMarkingNeeds.Count > 0;

/// <summary>
/// Which labels carry a symbol, grouped by part and lot so the card reads at a glance. The card's
/// title says what to do with them and the count says how many, so this stays to naming them.
/// </summary>
public string LotMarkingNeedsText => Helper_ReceivingLotMarkingNeeds.Summarize(LotMarkingNeeds);

/// <summary>
/// True when the entry on show gets the lot shape and color treatment, which is when its part number is
/// on the enabled list. A part that is not on that list never receives a marking, so the two marking
/// cards are left off the form rather than shown blank.
/// </summary>
public bool ShowsHeatMarkingCards =>
    CurrentEntry is Model_ReceivingLoad entry
    && Helper_ReceivingLotMarkingNeeds.NeedsMarking(LotMarkingNeeds, entry.PartID);

partial void OnCurrentEntryChanged(Model_ReceivingLoad? value)
{
    _ = value;
    OnPropertyChanged(nameof(ShowsHeatMarkingCards));
}

    [ObservableProperty]
    public partial ObservableCollection<Model_ReceivingLoad> Loads { get; set; } = new();

    /// <summary>
    /// The receipt's distinct lot markings, one entry per unique shape and color pair, shape
    /// first. Empty when no line on the receipt carries a marking.
    /// </summary>
    [ObservableProperty]
    public partial ObservableCollection<string> ReceiptLotMarkings { get; set; } = new();

    [ObservableProperty]
    public partial bool IsSingleView { get; set; } = true; // Default to single entry view

    [ObservableProperty]
    public partial int CurrentEntryIndex { get; set; } = 0;

    [ObservableProperty]
    public partial Model_ReceivingLoad? CurrentEntry { get; set; }

    // UI Text Properties (Loaded from Settings)
    [ObservableProperty]
    public partial string ReviewEntryLabelText { get; set; } = "Entry";

    [ObservableProperty]
    public partial string ReviewOfLabelText { get; set; } = "of";

    [ObservableProperty]
    public partial string ReviewLoadNumberText { get; set; } = "Load Number";

    [ObservableProperty]
    public partial string ReviewPurchaseOrderNumberText { get; set; } = "Purchase Order Number";

    [ObservableProperty]
    public partial string ReviewPartIdText { get; set; } = "Part ID";

    [ObservableProperty]
    public partial string ReviewRemainingQuantityText { get; set; } = "Remaining Quantity";

    [ObservableProperty]
    public partial string ReviewWeightQuantityText { get; set; } = "Weight/Quantity";

    [ObservableProperty]
    public partial string ReviewHeatLotNumberText { get; set; } = "Heat/Lot Number";

    [ObservableProperty]
    public partial string ReviewHeatShapeText { get; set; } = "Shape";

    [ObservableProperty]
    public partial string ReviewHeatColorText { get; set; } = "Color";

    [ObservableProperty]
    public partial string ReviewLocationText { get; set; } = "Location";

    [ObservableProperty]
    public partial string ReviewPackagesPerLoadText { get; set; } = "Packages Per Load";

    [ObservableProperty]
    public partial string ReviewPackageTypeText { get; set; } = "Package Type";

    [ObservableProperty]
    public partial string ReviewPreviousLabelText { get; set; } = "Previous";

    [ObservableProperty]
    public partial string ReviewNextLabelText { get; set; } = "Next";

    [ObservableProperty]
    public partial string ReviewTableViewLabelText { get; set; } = "Table View";

    [ObservableProperty]
    public partial string ReviewSingleViewLabelText { get; set; } = "Single View";

    [ObservableProperty]
    public partial string ReviewSaveToDatabaseText { get; set; } = "Save to Database";

    [ObservableProperty]
    public partial string ReviewColumnLoadNumberText { get; set; } = "Load #";

    [ObservableProperty]
    public partial string ReviewColumnPoNumberText { get; set; } = "PO Number";

    [ObservableProperty]
    public partial string ReviewColumnPartIdText { get; set; } = "Part ID";

    [ObservableProperty]
    public partial string ReviewColumnRemainingQtyText { get; set; } = "Remaining Qty";

    [ObservableProperty]
    public partial string ReviewColumnWeightQtyText { get; set; } = "Weight/Qty";

    [ObservableProperty]
    public partial string ReviewColumnHeatLotText { get; set; } = "Heat/Lot #";

    [ObservableProperty]
    public partial string ReviewColumnHeatShapeText { get; set; } = "Shape";

    [ObservableProperty]
    public partial string ReviewColumnHeatColorText { get; set; } = "Color";

    [ObservableProperty]
    public partial string ReviewColumnLocationText { get; set; } = "Location";

    [ObservableProperty]
    public partial string ReviewColumnPkgsText { get; set; } = "Pkgs";

    [ObservableProperty]
    public partial string ReviewColumnPkgTypeText { get; set; } = "Pkg Type";

    // Accessibility Properties
    [ObservableProperty]
    public partial string ReviewPreviousEntryAccessibilityName { get; set; } = "Previous Entry";

    [ObservableProperty]
    public partial string ReviewNextEntryAccessibilityName { get; set; } = "Next Entry";

    [ObservableProperty]
    public partial string ReviewSwitchToTableAccessibilityName { get; set; } = "Switch to Table View";

    [ObservableProperty]
    public partial string ReviewSwitchToSingleAccessibilityName { get; set; } = "Switch to Single View";

    [ObservableProperty]
    public partial string ReviewEntriesTableAccessibilityName { get; set; } = "Receiving Entries Table";

    [ObservableProperty]
    public partial string ReviewSaveToDatabaseAccessibilityName { get; set; } = "Save to Database";

    /// <summary>
    /// Display index (1-based) for UI
    /// </summary>
    public int DisplayIndex => CurrentEntryIndex + 1;

    /// <summary>
    /// The review counter in words, so the entry position reads the same in every theme and is
    /// announced to assistive technology without relying on colour.
    /// </summary>
    public string ReviewCounterStatusText =>
        $"{ReviewEntryLabelText} {DisplayIndex} {ReviewOfLabelText} {Loads.Count}";

    partial void OnLoadsChanged(ObservableCollection<Model_ReceivingLoad> value)
    {
        _ = value;
        OnPropertyChanged(nameof(ReviewCounterStatusText));
    }

    partial void OnReviewEntryLabelTextChanged(string value)
    {
        _ = value;
        OnPropertyChanged(nameof(ReviewCounterStatusText));
    }

    partial void OnReviewOfLabelTextChanged(string value)
    {
        _ = value;
        OnPropertyChanged(nameof(ReviewCounterStatusText));
    }

    /// <summary>
    /// Indicates if the Previous button should be enabled
    /// </summary>
    public bool CanGoBack => CurrentEntryIndex > 0;

    /// <summary>
    /// Indicates if the Next button should be enabled
    /// </summary>
    public bool CanGoNext => Loads.Count > 0 && CurrentEntryIndex < Loads.Count - 1;

    /// <summary>
    /// Inverse of IsSingleView for binding table view visibility
    /// </summary>
    public bool IsTableView => !IsSingleView;

    public ViewModel_Receiving_Review(
        IService_ReceivingWorkflow workflowService,
        IService_ReceivingValidation validationService,
        IService_Help helpService,
        IService_Window windowService,
        IService_ReceivingSettings receivingSettings,
        IService_Tool_LotMarking lotMarking,
        IService_ErrorHandler errorHandler,
        IService_LoggingUtility logger,
        IService_Notification notificationService
    )
        : base(errorHandler, logger, notificationService)
    {
        _workflowService = workflowService;
        ArgumentNullException.ThrowIfNull(validationService);
        _helpService = helpService;
        ArgumentNullException.ThrowIfNull(windowService);
        _receivingSettings = receivingSettings;
        _lotMarking = lotMarking ?? throw new ArgumentNullException(nameof(lotMarking));

        Activate();

        _ = LoadUITextAsync();
    }

    private async Task LoadUITextAsync()
    {
        try
        {
            ReviewEntryLabelText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.ReviewEntryLabel
            );
            ReviewOfLabelText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.ReviewOfLabel
            );
            ReviewLoadNumberText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.ReviewLoadNumber
            );
            ReviewPurchaseOrderNumberText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.ReviewPurchaseOrderNumber
            );
            ReviewPartIdText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.ReviewPartId
            );
            ReviewRemainingQuantityText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.ReviewRemainingQuantity
            );
            ReviewWeightQuantityText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.ReviewWeightQuantity
            );
            ReviewHeatLotNumberText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.ReviewHeatLotNumber
            );
            ReviewPackagesPerLoadText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.ReviewPackagesPerLoad
            );
            ReviewPackageTypeText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.ReviewPackageType
            );
            ReviewPreviousLabelText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.ReviewPreviousLabel
            );
            ReviewNextLabelText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.ReviewNextLabel
            );
            ReviewTableViewLabelText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.ReviewTableViewLabel
            );
            ReviewSingleViewLabelText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.ReviewSingleViewLabel
            );
            ReviewSaveToDatabaseText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.ReviewSaveToDatabase
            );

            ReviewColumnLoadNumberText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.ReviewColumnLoadNumber
            );
            ReviewColumnPoNumberText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.ReviewColumnPoNumber
            );
            ReviewColumnPartIdText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.ReviewColumnPartId
            );
            ReviewColumnRemainingQtyText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.ReviewColumnRemainingQty
            );
            ReviewColumnWeightQtyText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.ReviewColumnWeightQty
            );
            ReviewColumnHeatLotText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.ReviewColumnHeatLot
            );
            ReviewColumnPkgsText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.ReviewColumnPkgs
            );
            ReviewColumnPkgTypeText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.ReviewColumnPkgType
            );
            ReviewPreviousEntryAccessibilityName = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.Accessibility.ReviewPreviousEntry
            );
            ReviewNextEntryAccessibilityName = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.Accessibility.ReviewNextEntry
            );
            ReviewSwitchToTableAccessibilityName = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.Accessibility.ReviewSwitchToTable
            );
            ReviewSwitchToSingleAccessibilityName = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.Accessibility.ReviewSwitchToSingle
            );
            ReviewEntriesTableAccessibilityName = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.Accessibility.ReviewEntriesTable
            );
            ReviewSaveToDatabaseAccessibilityName = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.Accessibility.ReviewSaveToDatabase
            );

            _logger.LogInfo("Review UI text loaded from settings successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error loading Review UI text from settings: {ex.Message}", ex);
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

    private void OnStepChanged(object? sender, System.EventArgs e)
    {
        if (_workflowService.CurrentStep == Enum_ReceivingWorkflowStep.Review)
        {
            _ = OnNavigatedToAsync();
            return;
        }

    }

    public async Task OnNavigatedToAsync()
    {
        IEnumerable<Model_ReceivingLoad> sessionLoads = _workflowService.CurrentSession is null
            ? new List<Model_ReceivingLoad>()
            : _workflowService.CurrentSession.Loads;
        Loads = new ObservableCollection<Model_ReceivingLoad>(sessionLoads);
        ReceiptLotMarkings = BuildReceiptLotMarkings(Loads);

        // Set current entry to first load if available
        if (Loads.Count > 0)
        {
            CurrentEntryIndex = 0;
            CurrentEntry = Loads[0];
        }

        IsSingleView = !await _receivingSettings.GetBoolAsync(
            ReceivingSettingsKeys.BusinessRules.ShowReviewTableByDefault
        );

        await RefreshLotMarkingNeedsAsync();

        OnPropertyChanged(nameof(CanGoBack));
        OnPropertyChanged(nameof(CanGoNext));
        OnPropertyChanged(nameof(DisplayIndex));
        OnPropertyChanged(nameof(ReviewCounterStatusText));
        OnPropertyChanged(nameof(IsTableView));
    }

    /// <summary>
    /// Rebuilds the list of labels on this receipt whose part number is on the enabled list, so the page
    /// can say which printed tags still need their colored symbol. A read that fails leaves the card
    /// hidden rather than guessing: a wrong reminder would send the operator looking for a tag that
    /// needs nothing.
    /// </summary>
    private async Task RefreshLotMarkingNeedsAsync()
    {
        LotMarkingNeeds.Clear();

        try
        {
            foreach (var need in await Helper_ReceivingLotMarkingNeeds.BuildAsync(_lotMarking, Loads))
            {
                LotMarkingNeeds.Add(need);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                $"Receiving: the lot marking part list could not be read, so no symbol card is shown. {ex.Message}"
            );
            LotMarkingNeeds.Clear();
        }

        NotifyLotMarkingNeeds();
    }

    private void NotifyLotMarkingNeeds()
    {
        OnPropertyChanged(nameof(HasLotMarkingNeeds));
        OnPropertyChanged(nameof(LotMarkingNeedsText));
        OnPropertyChanged(nameof(ShowsHeatMarkingCards));
    }

    /// <summary>
    /// Builds the receipt's distinct lot markings. A line missing either half of its marking is
    /// skipped, so an unmarked receipt yields nothing and the header stays as it is today.
    /// </summary>
    private static ObservableCollection<string> BuildReceiptLotMarkings(
        IEnumerable<Model_ReceivingLoad> loads
    )
    {
        var markings = new List<string>();

        foreach (var load in loads)
        {
            if (
                string.IsNullOrWhiteSpace(load.HeatShapeCode)
                || string.IsNullOrWhiteSpace(load.HeatColorCode)
            )
            {
                continue;
            }

            var marking = $"{load.HeatShapeCode} {load.HeatColorCode}";
            if (!markings.Contains(marking))
            {
                markings.Add(marking);
            }
        }

        return new ObservableCollection<string>(markings);
    }

    [RelayCommand]
    private void PreviousEntry()
    {
        if (CurrentEntryIndex > 0)
        {
            CurrentEntryIndex--;
            CurrentEntry = Loads[CurrentEntryIndex];
            OnPropertyChanged(nameof(CanGoBack));
            OnPropertyChanged(nameof(CanGoNext));
            OnPropertyChanged(nameof(DisplayIndex));
            OnPropertyChanged(nameof(ReviewCounterStatusText));
        }
    }

    [RelayCommand]
    private void NextEntry()
    {
        if (CurrentEntryIndex < Loads.Count - 1)
        {
            CurrentEntryIndex++;
            CurrentEntry = Loads[CurrentEntryIndex];
            OnPropertyChanged(nameof(CanGoBack));
            OnPropertyChanged(nameof(CanGoNext));
            OnPropertyChanged(nameof(DisplayIndex));
            OnPropertyChanged(nameof(ReviewCounterStatusText));
        }
    }

    [RelayCommand]
    private void SwitchToTableView()
    {
        IsSingleView = false;
        OnPropertyChanged(nameof(IsTableView));
    }

    [RelayCommand]
    private void SwitchToSingleView()
    {
        IsSingleView = true;
        OnPropertyChanged(nameof(IsTableView));
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        // Trigger the save workflow
        // This moves to "Saving" step
        await _workflowService.AdvanceToNextStepAsync();
    }

    public void HandleCascadingUpdate(Model_ReceivingLoad changedLoad, string propertyName)
    {
        if (changedLoad == null)
        {
            return;
        }

        // Logic for cascading updates
        // If user changes a value in row X, should it update X+1, X+2...?
        // Spec says: "Review Grid with Cascading Updates"
        // Usually this means if I change Heat# on Load 1, it might ask to update others,
        // or if I change PO# it updates all for that part?

        // T044 says: "cascading update logic for Part# and PO#"

        var index = Loads.IndexOf(changedLoad);
        if (index < 0)
        {
            return;
        }

        if (propertyName == nameof(Model_ReceivingLoad.PoNumber))
        {
            // Update all subsequent loads? Or all loads for this part?
            // If we are reviewing the current session, and it's a single part (US1),
            // changing PO probably implies changing it for all loads of this part.
            foreach (var load in Loads)
            {
                if (load != changedLoad)
                {
                    load.PoNumber = changedLoad.PoNumber;
                }
            }
        }
        else if (propertyName == nameof(Model_ReceivingLoad.PartID))
        {
            // If PartID changes, we might need to re-validate or update description?
            // For now, let's assume we update all loads to match if it's the same "group".
            foreach (var load in Loads)
            {
                if (load != changedLoad)
                {
                    load.PartID = changedLoad.PartID;
                }
            }
        }
        // Add other cascading logic if needed (e.g. Heat Number cascading downwards)
    }

    /// <summary>
    /// Shows contextual help for review grid
    /// </summary>
    [RelayCommand]
    private async Task ShowHelpAsync()
    {
        await _helpService.ShowHelpAsync("Receiving.Review");
    }

    #region Help Content Helpers

    public string GetTooltip(string key) => _helpService.GetTooltip(key);

    public string GetPlaceholder(string key) => _helpService.GetPlaceholder(key);

    public string GetTip(string key) => _helpService.GetTip(key);

    #endregion
}
