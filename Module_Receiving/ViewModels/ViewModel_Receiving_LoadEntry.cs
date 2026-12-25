using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Contracts.ViewModels;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Helpers;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.Settings;
using MTM_Receiving_Application.Module_Shared.ViewModels;

namespace MTM_Receiving_Application.Module_Receiving.ViewModels;
public partial class ViewModel_Receiving_LoadEntry : ViewModel_Receiving_StepBase, IResettableViewModel
{
    private readonly IService_ReceivingWorkflow _workflowService;
    private readonly IService_ReceivingValidation _validationService;
    private readonly IService_InforVisual _inforVisualService;
    private readonly IService_Help _helpService;
    private readonly IService_ViewModelRegistry _viewModelRegistry;
    private readonly IService_ReceivingSettings _receivingSettings;
    private readonly IService_ReceivingLocationReconciliation _locationReconciliationService;

    // Bumped by every new request and by leaving the step, so a late result is discarded before it
    // touches the recommendations (FR-022).
    private int _recommendationVersion;

    [ObservableProperty]
    public partial int NumberOfLoads { get; set; } = 1;

    [ObservableProperty]
    public partial string SelectedPartId { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPartDescription))]
    public partial string SelectedPartDescription { get; set; } = string.Empty;

    /// <summary>
    /// PO number for the current guided entry, shown in the step card identity row. Kept
    /// separate from the part fields so non-PO receiving can hide the segment cleanly.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPoNumber))]
    public partial string CurrentPoNumber { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Location { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(QtyRemainingOnLineDisplay))]
    public partial decimal QtyRemainingOnLine { get; set; }

    [ObservableProperty]
    public partial bool ShowQtyRemainingOnLine { get; set; }

    [ObservableProperty]
    public partial bool IsMockLocationMode { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasRecommendedLocations))]
    public partial ObservableCollection<Model_ReceivingRecommendedLocation> RecommendedLocations { get; set; } = new();

    [ObservableProperty]
    public partial bool IsRecommendedLocationsLoading { get; set; }

    [ObservableProperty]
    public partial string RecommendedLocationsMessage { get; set; } = "Current stock recommendations appear after a guided part is selected.";

    /// <summary>True when the last recommendation read failed, so the view offers an inline retry (FR-023).</summary>
    [ObservableProperty]
    public partial bool IsRecommendedLocationsRetryAvailable { get; set; }

    // UI Text Properties (Loaded from Settings)
    [ObservableProperty]
    public partial string LoadEntryHeaderText { get; set; } = "Number of Labels (1-99)";

    [ObservableProperty]
    public partial string LoadEntryInstructionText { get; set; } = "Enter the total number of skids/loads for this part.";

    [ObservableProperty]
    public partial string LoadEntryLocationHeaderText { get; set; } = "Location (Optional)";

    [ObservableProperty]
    public partial string LoadEntryLocationInstructionText { get; set; } = "Leave blank to save as Nothing Entered.";

    [ObservableProperty]
    public partial string QtyRemainingOnLineLabelText { get; set; } = "Qty Remaining on Line";

    // Accessibility Properties
    [ObservableProperty]
    public partial string NumberOfLoadsAccessibilityName { get; set; } = "Number of Labels";

    public ObservableCollection<string> PresetLocations { get; } = new();

    public bool IsLiveLocationMode => !IsMockLocationMode;

    public bool HasRecommendedLocations => RecommendedLocations.Count > 0;

    /// <summary>True when a PO number exists, which drives the PO segment's visibility.</summary>
    public bool HasPoNumber => !string.IsNullOrWhiteSpace(CurrentPoNumber);

    /// <summary>True when the selected part has a description, which drives the metadata strip tail.</summary>
    public bool HasPartDescription => !string.IsNullOrWhiteSpace(SelectedPartDescription);

    /// <summary>
    /// The remaining quantity as the readout shows it: up to two decimal places, trailing zeros
    /// trimmed. A display only, never an input.
    /// </summary>
    public string QtyRemainingOnLineDisplay => QtyRemainingOnLine.ToString("0.##");

    public ViewModel_Receiving_LoadEntry(
        IService_ReceivingWorkflow workflowService,
        IService_ReceivingValidation validationService,
        IService_InforVisual inforVisualService,
        IService_ReceivingLocationReconciliation locationReconciliationService,
        IService_Help helpService,
        IService_ReceivingSettings receivingSettings,
        IService_ErrorHandler errorHandler,
        IService_LoggingUtility logger,
        IService_ViewModelRegistry viewModelRegistry,
        IService_Notification notificationService
    )
        : base(errorHandler, logger, notificationService)
    {
        _workflowService = workflowService;
        _validationService = validationService;
        _inforVisualService = inforVisualService;
        _locationReconciliationService = locationReconciliationService;
        _helpService = helpService;
        _receivingSettings = receivingSettings;
        _viewModelRegistry = viewModelRegistry;
        IsMockLocationMode = _validationService.UseMockLocationList;

        foreach (var presetLocation in _validationService.PresetLocations)
        {
            PresetLocations.Add(presetLocation);
        }

        Activate();
        _viewModelRegistry.Register(this);

        _ = LoadUITextAsync();
    }

    private async Task LoadUITextAsync()
    {
        try
        {
            LoadEntryHeaderText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.LoadEntryHeader
            );
            LoadEntryInstructionText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.LoadEntryInstruction
            );
            NumberOfLoadsAccessibilityName = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.Accessibility.LoadEntryNumberOfLoads
            );
            QtyRemainingOnLineLabelText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.ReceiverSelection.QtyRemainingOnLineLabel
            );
            _logger.LogInfo("Load Entry UI text loaded from settings successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(
                $"Error loading Load Entry UI text from settings: {ex.Message}",
                ex
            );
        }
    }

    public void ResetToDefaults()
    {
        NumberOfLoads = 1;
        SelectedPartId = string.Empty;
        SelectedPartDescription = string.Empty;
        CurrentPoNumber = string.Empty;
        Location = string.Empty;
        QtyRemainingOnLine = 0m;
        ShowQtyRemainingOnLine = false;
        InvalidateRecommendedLocationsRead();
        RecommendedLocations = new ObservableCollection<Model_ReceivingRecommendedLocation>();
        RecommendedLocationsMessage =
            "Current stock recommendations appear after a guided part is selected.";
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
        InvalidateRecommendedLocationsRead();
    }

    private void OnStepChanged(object? sender, System.EventArgs e)
    {
        if (_workflowService.CurrentStep == Enum_ReceivingWorkflowStep.LoadEntry)
        {
            CurrentPoNumber = _workflowService.CurrentPONumber?.Trim() ?? string.Empty;
            NumberOfLoads = _workflowService.NumberOfLoads;
            var part = _workflowService.CurrentPart;
            if (part is not null)
            {
                UpdatePartInfo(part.PartID, part.Description);
            }
            else
            {
                SelectedPartId = string.Empty;
                SelectedPartDescription = string.Empty;
            }

            Location = _workflowService.CurrentLocation;
            QtyRemainingOnLine = _workflowService.CurrentReceiverRemainingQty;
            ShowQtyRemainingOnLine = _workflowService.IsByReceiverFlow;
            RefreshReceiptLotMarkings(_workflowService.CurrentSession?.Loads);
            _ = RefreshRecommendedLocationsAsync();
            return;
        }

        InvalidateRecommendedLocationsRead();
    }

    /// <summary>
    /// Reads the recommended locations for the current part. The read is versioned: a result whose
    /// request was superseded or abandoned is discarded, the previous choices are cleared while the
    /// read runs, and the loading indicator belongs to the request that is still current (FR-022).
    /// A failure surfaces an inline retry and never leaves an unobserved exception (FR-023).
    /// </summary>
    public async Task RefreshRecommendedLocationsAsync()
    {
        var version = ++_recommendationVersion;
        IsRecommendedLocationsRetryAvailable = false;
        RecommendedLocations = new ObservableCollection<Model_ReceivingRecommendedLocation>();

        var part = _workflowService.CurrentPart;
        if (part is null)
        {
            IsRecommendedLocationsLoading = false;
            RecommendedLocationsMessage =
                "Current stock recommendations appear after a guided part is selected.";
            return;
        }

        IsRecommendedLocationsLoading = true;
        RecommendedLocationsMessage = "Looking up current stock locations...";

        try
        {
            if (string.IsNullOrWhiteSpace(_workflowService.CurrentPONumber))
            {
                var currentStockResult =
                    await _inforVisualService.GetMaterialAvailabilityCurrentStockAsync(
                        null,
                        part.PartID,
                        "002"
                    );

                if (version != _recommendationVersion)
                {
                    return;
                }

                if (!currentStockResult.IsSuccess || currentStockResult.Data is null)
                {
                    await ShowRecommendedLocationsFailureAsync(
                        version,
                        currentStockResult.ErrorMessage,
                        currentStockResult.Exception
                    );
                    return;
                }

                ApplyPartStockRecommendations(currentStockResult.Data);
                return;
            }

            var recommendationResult =
                await _locationReconciliationService.GetRecommendedLocationsAsync(
                    _workflowService.CurrentPONumber,
                    part.PartID,
                    part.POLineNumber,
                    DateTime.Today
                );

            if (version != _recommendationVersion)
            {
                return;
            }

            if (!recommendationResult.IsSuccess || recommendationResult.Data is null)
            {
                await ShowRecommendedLocationsFailureAsync(
                    version,
                    recommendationResult.ErrorMessage,
                    recommendationResult.Exception
                );
                return;
            }

            RecommendedLocations = new ObservableCollection<Model_ReceivingRecommendedLocation>(
                recommendationResult.Data
            );
            RecommendedLocationsMessage = BuildFoundMessage(RecommendedLocations.Count);
        }
        catch (Exception ex)
        {
            if (version != _recommendationVersion)
            {
                return;
            }

            await ShowRecommendedLocationsFailureAsync(version, ex.Message, ex);
        }
        finally
        {
            if (version == _recommendationVersion)
            {
                IsRecommendedLocationsLoading = false;
            }
        }
    }

    /// <summary>Retries the recommendation read after a failure (FR-023).</summary>
    [RelayCommand]
    private Task RetryRecommendedLocationsAsync() => RefreshRecommendedLocationsAsync();

    /// <summary>
    /// Abandons the read in flight, so a result that still arrives can neither apply nor keep the
    /// loading indicator alive (FR-022).
    /// </summary>
    private void InvalidateRecommendedLocationsRead()
    {
        _recommendationVersion++;
        IsRecommendedLocationsLoading = false;
        IsRecommendedLocationsRetryAvailable = false;
    }

    private void ApplyPartStockRecommendations(
        IEnumerable<Model_InforVisualMaterialLocationRow> stockRows
    )
    {
        var recommendedFromPartInventory = stockRows
            .Where(stockRow =>
                string.IsNullOrWhiteSpace(stockRow.LocationId) is false && stockRow.Quantity > 0
            )
            .GroupBy(
                stockRow => $"{stockRow.WarehouseCode.Trim()}|{stockRow.LocationId.Trim()}",
                StringComparer.OrdinalIgnoreCase
            )
            .Select(group =>
            {
                var sample = group.First();
                return new Model_ReceivingRecommendedLocation
                {
                    WarehouseId = sample.WarehouseCode?.Trim() ?? string.Empty,
                    LocationId = sample.LocationId?.Trim() ?? string.Empty,
                    QuantityOnHand = group.Sum(stockRow => stockRow.Quantity),
                    ReasonText = "current stock for selected part",
                };
            })
            .OrderByDescending(location => location.QuantityOnHand)
            .ThenBy(location => location.DisplayLocation, StringComparer.OrdinalIgnoreCase)
            .ToList();

        RecommendedLocations = new ObservableCollection<Model_ReceivingRecommendedLocation>(
            recommendedFromPartInventory
        );
        RecommendedLocationsMessage = BuildFoundMessage(RecommendedLocations.Count);
    }

    private static string BuildFoundMessage(int count) =>
        count == 0
            ? "No recommended locations with positive on-hand quantity were found."
            : $"{count} recommended location(s) found from current stock inventory.";

    private async Task ShowRecommendedLocationsFailureAsync(
        int version,
        string? detail,
        Exception? exception
    )
    {
        if (exception is not null)
        {
            _logger.LogError($"Error loading recommended locations: {exception.Message}", exception);
        }

        var incident = await Helper_Receiving_OperatorMessage.DescribeFailureAsync(
            _errorHandler,
            "Recommended locations could not be loaded. Select Retry.",
            exception,
            canRetry: true,
            detail
        );

        if (version != _recommendationVersion)
        {
            return;
        }

        RecommendedLocations = new ObservableCollection<Model_ReceivingRecommendedLocation>();
        RecommendedLocationsMessage = incident.OperatorMessage;
        IsRecommendedLocationsRetryAvailable = true;
    }

    [RelayCommand]
    private async Task CreateLoadsAsync()
    {
        var validationResult = await _validationService.ValidateNumberOfLoadsAsync(
            NumberOfLoads
        );
        if (!validationResult.IsValid)
        {
            await _errorHandler.HandleErrorAsync(
                validationResult.Message,
                Enum_ErrorSeverity.Warning
            );
            return;
        }

        // Sync with service
        _workflowService.NumberOfLoads = NumberOfLoads;
    }

    partial void OnNumberOfLoadsChanged(int value)
    {
        _workflowService.NumberOfLoads = value;
    }

    partial void OnLocationChanged(string value)
    {
        _workflowService.CurrentLocation = value?.Trim() ?? string.Empty;
    }

    public void UpdatePartInfo(string partId, string description)
    {
        SelectedPartId = partId;
        SelectedPartDescription = description;
    }

    public async Task<Model_ReceivingValidationResult> ValidateLocationAsync()
    {
        var validation = await _validationService.ValidateLocationAsync(Location);
        if (validation.IsValid)
        {
            Location = Location?.Trim() ?? string.Empty;
            return validation;
        }

        return validation;
    }

    public async Task<
        Model_Dao_Result<List<Model_FuzzySearchResult>>
    > GetLocationSuggestionsAsync(string warehouseCode = "002")
    {
        if (string.IsNullOrWhiteSpace(Location))
        {
            return Model_Dao_Result_Factory.Success(new List<Model_FuzzySearchResult>());
        }

        if (IsMockLocationMode)
        {
            var normalizedSearch = NormalizeLocationForMatch(Location);
            var locationSuggestions = PresetLocations
                .Where(presetLocation =>
                {
                    var normalizedPreset = NormalizeLocationForMatch(presetLocation);
                    return normalizedPreset.Contains(
                        normalizedSearch,
                        StringComparison.OrdinalIgnoreCase
                    );
                })
                .OrderByDescending(presetLocation =>
                    presetLocation.StartsWith(
                        Location.Trim(),
                        StringComparison.OrdinalIgnoreCase
                    )
                )
                .ThenBy(presetLocation => presetLocation, StringComparer.OrdinalIgnoreCase)
                .Select(presetLocation => new Model_FuzzySearchResult
                {
                    Key = presetLocation,
                    Label = presetLocation,
                    Detail = "Preset mock location",
                })
                .ToList();

            return Model_Dao_Result_Factory.Success(locationSuggestions);
        }

        var fuzzyResult = await _inforVisualService.FuzzySearchLocationsAsync(
            Location.Trim(),
            warehouseCode
        );
        if (!fuzzyResult.IsSuccess || fuzzyResult.Data is null)
        {
            return fuzzyResult;
        }

        var suggestions = fuzzyResult
            .Data.Where(static result => string.IsNullOrWhiteSpace(result.Label) is false)
            .GroupBy(static result => result.Label.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(static group => group.First())
            .ToList();

        return Model_Dao_Result_Factory.Success(suggestions);
    }

    [RelayCommand]
    private void ApplyRecommendedLocation(
        Model_ReceivingRecommendedLocation? recommendedLocation
    )
    {
        if (
            recommendedLocation is null
            || string.IsNullOrWhiteSpace(recommendedLocation.LocationId)
        )
        {
            return;
        }

        Location = recommendedLocation.LocationId.Trim();
        ShowStatus($"Location set to {Location} from recommended locations.");
    }

    private static string NormalizeLocationForMatch(string? location)
    {
        return new string(
            (location ?? string.Empty)
                .Where(char.IsLetterOrDigit)
                .Select(char.ToUpperInvariant)
                .ToArray()
        );
    }

    /// <summary>
    /// Shows contextual help for load entry
    /// </summary>
    [RelayCommand]
    private async Task ShowHelpAsync()
    {
        await _helpService.ShowHelpAsync("Receiving.LoadEntry");
    }

    #region Help Content Helpers

    public string GetTooltip(string key) => _helpService.GetTooltip(key);

    public string GetPlaceholder(string key) => _helpService.GetPlaceholder(key);

    public string GetTip(string key) => _helpService.GetTip(key);

    #endregion
}
