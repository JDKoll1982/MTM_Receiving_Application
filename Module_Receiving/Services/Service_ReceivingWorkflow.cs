using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Helpers.Events;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;
using MTM_Receiving_Application.Module_Core.Models.Systems;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Helpers;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;

namespace MTM_Receiving_Application.Module_Receiving.Services;
/// <summary>
/// Service for orchestrating the receiving workflow state machine.
/// Manages step transitions, validation gates, and session state.
/// </summary>
public class Service_ReceivingWorkflow : IService_ReceivingWorkflow
{
    private const string SaveInProgressOperatorAction =
        "A save is already running. Wait for it to finish, then select Save again.";
    private const string SaveNotSubmittedOperatorAction =
        "The receipt was not saved. Correct the highlighted details and select Save again.";
    private const string SaveCancelledOperatorAction =
        "The save was cancelled before the receipt was written. Select Save again when ready.";
    private const string SaveUnexpectedFailureOperatorAction =
        "The save did not complete. Select Retry.";
    private const string ReconcileFailureOperatorAction =
        "Could not check the stored receipts. Select Retry.";

    private static readonly Regex s_mockPoPattern = new(
        @"^(?:PO-)?(?<digits>\d{1,6})(?<suffix>[A-Za-z]?)$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant
    );

    private readonly IService_SessionManager _sessionManager;
    private readonly IService_MySQL_Receiving _mysqlReceiving;
    private readonly IService_ReceivingValidation _validation;
    private readonly IService_QualityHoldWarning _qualityHoldWarning;
    private readonly IService_ReceivingSettings _receivingSettings;
    private readonly IService_AppSettings _appSettings;
    private readonly IService_InforVisualMockDataCatalog _mockDataCatalog;
    private readonly IService_LoggingUtility _logger;
    private readonly IService_ViewModelRegistry _viewModelRegistry;
    private readonly IService_UserSessionManager _userSessionManager;
    private readonly IService_UserPrivileges _userPrivileges;
    private readonly IService_UserPreferences _userPreferences;
    private readonly IService_MasterLabelData? _masterLabelData;
    private readonly List<Model_ReceivingLoad> _currentBatchLoads = new();
    private readonly WeakEventSource _stepChanged = new();
    private readonly WeakEventSource<string> _statusMessageRaised = new();

    /// <summary>
    /// True while the walk is past a part page it never showed, because the PO had one part.
    /// Back then returns to the PO step instead of a page the clerk never saw.
    /// </summary>
    private bool _partSelectionSkipped;

    // 1 while a save holds the guard, 0 when released; read by IsSaving.
    private int _saveInProgress;

    // Cleared on entering the Saving step and set only when a save confirms every submitted row.
    private bool _lastSaveSucceeded;

    public event EventHandler? StepChanged
    {
        add => _stepChanged.Subscribe(value);
        remove => _stepChanged.Unsubscribe(value);
    }

    public event EventHandler<string>? StatusMessageRaised
    {
        add => _statusMessageRaised.Subscribe(value);
        remove => _statusMessageRaised.Unsubscribe(value);
    }

    public void RaiseStatusMessage(string message)
    {
        _statusMessageRaised.Raise(this, message);
    }

    private Enum_ReceivingWorkflowStep _currentStep = Enum_ReceivingWorkflowStep.POEntry;
    public Enum_ReceivingWorkflowStep CurrentStep
    {
        get => _currentStep;
        private set
        {
            if (_currentStep != value)
            {
                _logger.LogInfo($"Changing step from {_currentStep} to {value}");
                if (value == Enum_ReceivingWorkflowStep.Saving)
                {
                    _lastSaveSucceeded = false;
                }
                _currentStep = value;
                _stepChanged.Raise(this, EventArgs.Empty);
                _logger.LogInfo($"Step changed to {value} (event fired)");
            }
        }
    }
    public Model_ReceivingSession CurrentSession { get; private set; } = new();
    public bool IsSaving => Volatile.Read(ref _saveInProgress) == 1;
    public string? CurrentPONumber { get; set; }
    public bool IsPoPartListLoaded { get; set; }
    public Model_InforVisualPart? CurrentPart { get; set; }
    public bool IsNonPOItem { get; set; }
    public int NumberOfLoads { get; set; } = 1;
    public string CurrentLocation { get; set; } = string.Empty;

    // PO Header Data (from Model_InforVisualPO)
    public string? CurrentPOVendor { get; set; }
    public string? CurrentPOStatus { get; set; }
    public DateTime? CurrentPODueDate { get; set; }
    public Enum_DataSourceType RequestedEditDataSource { get; set; } =
        Enum_DataSourceType.Memory;

    /// <summary>
    /// True while the receipt being entered came from Manual Entry rather than the guided walk.
    /// </summary>
    public bool IsManualEntryFlow { get; private set; }

    /// <summary>
    /// True while the walk was opened from the By Receiver mode, so the receiver list is its
    /// first screen and Back returns there. Cleared when Guided, Manual, or Edit opens the walk.
    /// </summary>
    public bool IsByReceiverFlow { get; private set; }

    /// <summary>
    /// The receiver row the walk was started from, or null when it was not started from a row.
    /// </summary>
    public Model_InforVisualReceiverRow? SelectedReceiver { get; set; }

    /// <summary>
    /// Identifies the chosen row for the list highlight as receiver|part|line, so the transient
    /// list view model can restore the selection on the way back.
    /// </summary>
    public string? SelectedReceiverKey => SelectedReceiver?.SelectionKey;

    /// <summary>
    /// The chosen row's remaining quantity on its PO line, shown read-only on Load Entry.
    /// </summary>
    public decimal CurrentReceiverRemainingQty => SelectedReceiver?.QtyRemaining ?? 0m;

    public Service_ReceivingWorkflow(
        IService_SessionManager sessionManager,
        IService_ReceivingLabelData labelDataService,
        IService_MySQL_Receiving mysqlReceiving,
        IService_ReceivingValidation validation,
        IService_QualityHoldWarning qualityHoldWarning,
        IService_ReceivingSettings receivingSettings,
        IService_AppSettings appSettings,
        IService_InforVisualMockDataCatalog mockDataCatalog,
        IService_LoggingUtility logger,
        IService_ViewModelRegistry viewModelRegistry,
        IService_UserSessionManager userSessionManager,
        IService_UserPrivileges userPrivileges,
        IService_UserPreferences userPreferences,
        IService_MasterLabelData? masterLabelData = null
    )
    {
        _sessionManager =
            sessionManager ?? throw new ArgumentNullException(nameof(sessionManager));
        ArgumentNullException.ThrowIfNull(labelDataService);
        _mysqlReceiving =
            mysqlReceiving ?? throw new ArgumentNullException(nameof(mysqlReceiving));
        _validation = validation ?? throw new ArgumentNullException(nameof(validation));
        _qualityHoldWarning =
            qualityHoldWarning ?? throw new ArgumentNullException(nameof(qualityHoldWarning));
        _receivingSettings =
            receivingSettings ?? throw new ArgumentNullException(nameof(receivingSettings));
        _appSettings = appSettings ?? throw new ArgumentNullException(nameof(appSettings));
        _mockDataCatalog =
            mockDataCatalog ?? throw new ArgumentNullException(nameof(mockDataCatalog));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _viewModelRegistry =
            viewModelRegistry ?? throw new ArgumentNullException(nameof(viewModelRegistry));
        _userSessionManager =
            userSessionManager ?? throw new ArgumentNullException(nameof(userSessionManager));
        _userPrivileges =
            userPrivileges ?? throw new ArgumentNullException(nameof(userPrivileges));
        _userPreferences =
            userPreferences ?? throw new ArgumentNullException(nameof(userPreferences));
        _masterLabelData = masterLabelData;
    }

    public async Task<bool> StartWorkflowAsync()
    {
        _logger.LogInfo("Starting receiving workflow.");
        var currentUser = _userSessionManager?.CurrentSession?.User;

        // Receiving drafts are intentionally not restored across app launches.
        // If a stale session file exists, clear it so reopening always starts clean.
        if (_sessionManager.SessionExists())
        {
            _logger.LogInfo("Discarding stale receiving session on workflow start.");
            await _sessionManager.ClearSessionAsync();
        }

        // Start fresh
        CurrentSession = new Model_ReceivingSession { User = currentUser };
        NumberOfLoads = 1;
        CurrentLocation = string.Empty;
        RequestedEditDataSource = Enum_DataSourceType.Memory;
        _lastSaveSucceeded = false;

        // A previous visit left its PO, part, and part list behind on this singleton service.
        // The page that would show them is brand new and empty, so keeping them only ever
        // produced a PO badge over an empty part list.
        CurrentPONumber = null;
        CurrentPart = null;
        IsPoPartListLoaded = false;
        IsByReceiverFlow = false;
        SelectedReceiver = null;

        // Resolve the opening step from the signed-in user's stored default mode.
        // Guided is the fallback: a missing, empty, or unrecognised value opens the guided
        // walk and is written back so the next launch opens the same way.
        var storedMode = currentUser?.DefaultReceivingMode?.Trim().ToLowerInvariant();

        switch (storedMode)
        {
            case "manual":
                CurrentStep = Enum_ReceivingWorkflowStep.ManualEntry;
                _logger.LogInfo("Starting in Manual Entry mode (default)");
                break;
            case "edit":
                CurrentStep = Enum_ReceivingWorkflowStep.EditMode;
                RequestedEditDataSource = Enum_DataSourceType.CurrentLabels;
                _logger.LogInfo("Starting in Edit mode (default)");
                break;
            case "by-receiver":
                CurrentStep = Enum_ReceivingWorkflowStep.ReceiverSelection;
                IsByReceiverFlow = true;
                _logger.LogInfo("Starting in By Receiver mode (default)");
                break;
            case "guided":
                CurrentStep = Enum_ReceivingWorkflowStep.POEntry;
                _logger.LogInfo("Starting in Guided mode (default)");
                break;
            default:
                CurrentStep = Enum_ReceivingWorkflowStep.POEntry;
                _logger.LogInfo(
                    "No recognised default mode; opening Guided and storing it back"
                );
                await PersistGuidedDefaultAsync(currentUser);
                break;
        }

        return false; // New session
    }

    private async Task PersistGuidedDefaultAsync(Model_User? currentUser)
    {
        if (
            currentUser == null
            || string.IsNullOrWhiteSpace(currentUser.WindowsUsername)
        )
        {
            return;
        }

        var result = await _userPreferences.UpdateDefaultReceivingModeAsync(
            currentUser.WindowsUsername,
            "guided"
        );

        if (result.IsSuccess)
        {
            currentUser.DefaultReceivingMode = "guided";
        }
    }

    public async Task<Model_ReceivingWorkflowStepResult> AdvanceToNextStepAsync()
    {
        // Validate current step before advancing
        var validationErrors = new List<string>();

        switch (CurrentStep)
        {
            case Enum_ReceivingWorkflowStep.ManualEntry:
                // Manual entry has already checked every row, so the next page is the review
                // rather than a save the clerk cannot see. Validation happens on save; check for
                // unacknowledged quality holds first.
                var loadsWithHolds = CurrentSession
                    .Loads.Where(l => l.IsQualityHoldRequired && !l.IsQualityHoldAcknowledged)
                    .ToList();
                if (loadsWithHolds.Count > 0)
                {
                    validationErrors.Add(
                        $"Quality hold acknowledgment required for {loadsWithHolds.Count} load(s) before proceeding."
                    );
                    return Model_ReceivingWorkflowStepResult.ErrorResult(validationErrors);
                }
                CurrentStep = Enum_ReceivingWorkflowStep.Review;
                break;

            case Enum_ReceivingWorkflowStep.EditMode:
                // Edit mode goes to saving/review
                CurrentStep = Enum_ReceivingWorkflowStep.Saving;
                return Model_ReceivingWorkflowStepResult.SuccessResult(CurrentStep);

            case Enum_ReceivingWorkflowStep.POEntry:
                if (string.IsNullOrEmpty(CurrentPONumber) && !IsNonPOItem)
                {
                    validationErrors.Add("PO Number is required.");
                    return Model_ReceivingWorkflowStepResult.ErrorResult(validationErrors);
                }

                // The part page chooses from the parts this PO actually returned, so a typed-in
                // number is not enough: the lookup has to have produced the list first.
                if (!IsNonPOItem && !IsPoPartListLoaded)
                {
                    validationErrors.Add(
                        "Load the PO first - the part list has not been retrieved yet."
                    );
                    return Model_ReceivingWorkflowStepResult.ErrorResult(validationErrors);
                }

                // The non-PO flow types its part on this page, so it has no part step to visit.
                if (IsNonPOItem && CurrentPart == null)
                {
                    validationErrors.Add("Part selection is required.");
                    return Model_ReceivingWorkflowStepResult.ErrorResult(validationErrors);
                }

                // Update session with PO/Part info
                CurrentSession.IsNonPO = IsNonPOItem;
                CurrentSession.PoNumber = string.IsNullOrWhiteSpace(CurrentPONumber)
                    ? null
                    : CurrentPONumber;

                CurrentStep = IsNonPOItem
                    ? Enum_ReceivingWorkflowStep.LoadEntry
                    : Enum_ReceivingWorkflowStep.PartSelection;
                _partSelectionSkipped = false;
                break;

            case Enum_ReceivingWorkflowStep.PartSelection:
                if (CurrentPart == null)
                {
                    validationErrors.Add("Choose the part you are receiving.");
                    return Model_ReceivingWorkflowStepResult.ErrorResult(validationErrors);
                }

                CurrentSession.PoNumber = string.IsNullOrWhiteSpace(CurrentPONumber)
                    ? null
                    : CurrentPONumber;
                CurrentStep = Enum_ReceivingWorkflowStep.LoadEntry;
                break;

            case Enum_ReceivingWorkflowStep.LoadEntry:
                if (NumberOfLoads < 1)
                {
                    validationErrors.Add("Number of loads must be at least 1.");
                    return Model_ReceivingWorkflowStepResult.ErrorResult(validationErrors);
                }

                if (string.IsNullOrWhiteSpace(CurrentLocation))
                {
                    var defaultLocation = (
                        await _receivingSettings.GetStringAsync(
                            MTM_Receiving_Application
                                .Module_Receiving
                                .Settings
                                .ReceivingSettingsKeys
                                .Defaults
                                .DefaultLocation
                        )
                    ).Trim();
                    if (string.IsNullOrWhiteSpace(defaultLocation) is false)
                    {
                        CurrentLocation = defaultLocation;
                    }
                }

                var locationValidation = await _validation.ValidateLocationAsync(
                    CurrentLocation
                );
                if (!locationValidation.IsValid)
                {
                    validationErrors.Add(locationValidation.Message);
                    return Model_ReceivingWorkflowStepResult.ErrorResult(validationErrors);
                }

                GenerateLoads();
                CurrentStep = Enum_ReceivingWorkflowStep.WeightQuantityEntry;
                break;

            case Enum_ReceivingWorkflowStep.WeightQuantityEntry:
                foreach (var load in CurrentSession.Loads)
                {
                    var result = await _validation.ValidateWeightQuantityAsync(
                        load.WeightQuantity
                    );
                    if (!result.IsValid)
                    {
                        validationErrors.Add($"Load {load.LoadNumber}: {result.Message}");
                    }
                }
                if (validationErrors.Count > 0)
                {
                    return Model_ReceivingWorkflowStepResult.ErrorResult(validationErrors);
                }
                CurrentStep = Enum_ReceivingWorkflowStep.HeatLotEntry;
                break;

            case Enum_ReceivingWorkflowStep.HeatLotEntry:
                // Set "Nothing Entered" for blank heat/lot fields before validation
                foreach (var load in CurrentSession.Loads)
                {
                    if (string.IsNullOrWhiteSpace(load.HeatLotNumber))
                    {
                        load.HeatLotNumber = "Refer to Vendor Tag";
                    }
                }

                // Validate heat/lot numbers (only checks max length now)
                foreach (var load in CurrentSession.Loads)
                {
                    var result = await _validation.ValidateHeatLotNumberAsync(
                        load.HeatLotNumber
                    );
                    if (!result.IsValid)
                    {
                        validationErrors.Add($"Load {load.LoadNumber}: {result.Message}");
                    }
                }
                if (validationErrors.Count > 0)
                {
                    return Model_ReceivingWorkflowStepResult.ErrorResult(validationErrors);
                }
                CurrentStep = Enum_ReceivingWorkflowStep.PackageTypeEntry;
                break;

            case Enum_ReceivingWorkflowStep.PackageTypeEntry:
                foreach (var load in CurrentSession.Loads)
                {
                    // Blank counts stay blank while the user is on this step so Auto-Fill can copy
                    // counts down the grid. Anything still blank on exit becomes a single package.
                    if (load.PackagesPerLoad <= 0)
                    {
                        load.PackagesPerLoad = 1;
                    }

                    var result = _validation.ValidatePackageCount(load.PackagesPerLoad);
                    if (!result.IsValid)
                    {
                        validationErrors.Add($"Load {load.LoadNumber}: {result.Message}");
                    }
                    if (string.IsNullOrWhiteSpace(load.PackageTypeName))
                    {
                        validationErrors.Add(
                            $"Load {load.LoadNumber}: Package Type is required."
                        );
                    }
                }
                if (validationErrors.Count > 0)
                {
                    return Model_ReceivingWorkflowStepResult.ErrorResult(validationErrors);
                }
                CurrentStep = Enum_ReceivingWorkflowStep.Review;
                break;

            case Enum_ReceivingWorkflowStep.Review:
                _logger.LogInfo("Transitioning from Review to Saving...");
                CurrentStep = Enum_ReceivingWorkflowStep.Saving;
                break;

            case Enum_ReceivingWorkflowStep.Saving:
                if (!_lastSaveSucceeded)
                {
                    validationErrors.Add(
                        "The receipt is not saved yet. Select Save again before finishing."
                    );
                    return Model_ReceivingWorkflowStepResult.ErrorResult(validationErrors);
                }
                CurrentStep = Enum_ReceivingWorkflowStep.Complete;
                break;

            default:
                validationErrors.Add($"Cannot advance from step {CurrentStep}");
                return Model_ReceivingWorkflowStepResult.ErrorResult(validationErrors);
        }

        return Model_ReceivingWorkflowStepResult.SuccessResult(
            CurrentStep,
            $"Advanced to {CurrentStep}"
        );
    }

    /// <summary>
    /// Moves from the PO step straight to the load step, leaving the part page out of the walk.
    /// A PO that carries a single part number has nothing to choose, so that page would only be a
    /// stop the clerk has to click through.
    /// </summary>
    /// <returns>Result indicating success and any validation errors</returns>
    public Model_ReceivingWorkflowStepResult SkipPartSelection()
    {
        if (
            CurrentStep != Enum_ReceivingWorkflowStep.POEntry
            && CurrentStep != Enum_ReceivingWorkflowStep.PartSelection
        )
        {
            return Model_ReceivingWorkflowStepResult.ErrorResult(
                new List<string> { $"Cannot skip the part step from {CurrentStep}" }
            );
        }

        if (CurrentPart == null)
        {
            return Model_ReceivingWorkflowStepResult.ErrorResult(
                new List<string> { "Choose the part you are receiving." }
            );
        }

        CurrentSession.IsNonPO = IsNonPOItem;
        CurrentSession.PoNumber = string.IsNullOrWhiteSpace(CurrentPONumber)
            ? null
            : CurrentPONumber;

        _partSelectionSkipped = true;
        CurrentStep = Enum_ReceivingWorkflowStep.LoadEntry;

        return Model_ReceivingWorkflowStepResult.SuccessResult(
            CurrentStep,
            "Skipped the part page - the PO has one part number"
        );
    }

    private void GenerateLoads()
    {
        // Remove previous loads from this batch if they exist
        if (_currentBatchLoads.Count > 0)
        {
            foreach (var load in _currentBatchLoads)
            {
                CurrentSession.Loads.Remove(load);
            }
            _currentBatchLoads.Clear();
        }

        for (int i = 1; i <= NumberOfLoads; i++)
        {
            // Get current logged-in user from UserSessionManager
            var currentUser = _userSessionManager?.CurrentSession?.User;

            var load = new Model_ReceivingLoad
            {
                PartID = CurrentPart?.PartID ?? string.Empty,
                // PartType will be auto-set by OnPartIDChanged logic (MMC=Coil, MMF=Sheet)
                PoNumber = string.IsNullOrWhiteSpace(CurrentPONumber) ? null : CurrentPONumber,
                PoLineNumber = CurrentPart?.POLineNumber ?? string.Empty,
                LoadNumber = CurrentSession.Loads.Count + 1, // Increment load number globally
                IsNonPOItem = IsNonPOItem,
                EmployeeNumber = currentUser?.EmployeeNumber ?? 0,
                UserId = currentUser?.WindowsUsername ?? string.Empty,
                // Additional Infor Visual / PO data
                PartDescription = CurrentPart?.Description ?? string.Empty,
                UnitOfMeasure = CurrentPart?.UnitOfMeasure ?? "EA",
                QtyOrdered = CurrentPart?.QtyOrdered ?? 0,
                RemainingQuantity = CurrentPart?.RemainingQuantity ?? 0,
                InitialLocation = CurrentLocation?.Trim() ?? string.Empty,
                // PO Header Data
                PoVendor = CurrentPOVendor ?? string.Empty,
                PoStatus = CurrentPOStatus ?? string.Empty,
                PoDueDate = CurrentPODueDate,
                IsQualityHoldRequired = _appSettings.GetUseInforVisualMockData()
                    ? CurrentPart?.RequiresQualityHold == true
                    : CurrentPart?.RequiresQualityHold == true
                        || (
                            CurrentPart?.PartID?.Contains(
                                "MMFSR",
                                StringComparison.OrdinalIgnoreCase
                            ) == true
                        )
                        || (
                            CurrentPart?.PartID?.Contains(
                                "MMCSR",
                                StringComparison.OrdinalIgnoreCase
                            ) == true
                        ),
                QualityHoldRestrictionType =
                    CurrentPart?.RequiresQualityHold == true
                        ? CurrentPart.QualityHoldRestrictionType?.Trim() ?? string.Empty
                    : CurrentPart?.PartID?.Contains("MMFSR", StringComparison.OrdinalIgnoreCase)
                    == true
                        ? "Sheet Material - Quality Hold Required"
                    : CurrentPart?.PartID?.Contains("MMCSR", StringComparison.OrdinalIgnoreCase)
                    == true
                        ? "Coil Material - Quality Hold Required"
                    : string.Empty,
            };
            CurrentSession.Loads.Add(load);
            _currentBatchLoads.Add(load);
        }

        // A single load starts at the quantity the receiver recorded, so the operator confirms
        // it on the Weight/Quantity page instead of retyping it from the receiver document.
        if (NumberOfLoads == 1 && SelectedReceiver is not null && _currentBatchLoads.Count == 1)
        {
            _currentBatchLoads[0].WeightQuantity = SelectedReceiver.QtyReceived;
        }
    }

    public Model_ReceivingWorkflowStepResult GoToPreviousStep()
    {
        switch (CurrentStep)
        {
            case Enum_ReceivingWorkflowStep.LoadEntry:
                if (IsByReceiverFlow)
                {
                    // The walk never visited the part page, so Back returns to the list the
                    // operator picked the row on.
                    _partSelectionSkipped = false;
                    CurrentStep = Enum_ReceivingWorkflowStep.ReceiverSelection;
                    break;
                }

                // Back returns to the part page only when the walk actually visited it.
                CurrentStep =
                    IsNonPOItem || _partSelectionSkipped
                        ? Enum_ReceivingWorkflowStep.POEntry
                        : Enum_ReceivingWorkflowStep.PartSelection;
                _partSelectionSkipped = false;
                break;

            case Enum_ReceivingWorkflowStep.PartSelection:
                CurrentStep = Enum_ReceivingWorkflowStep.POEntry;
                break;

            case Enum_ReceivingWorkflowStep.WeightQuantityEntry:
                CurrentStep = Enum_ReceivingWorkflowStep.LoadEntry;
                break;

            case Enum_ReceivingWorkflowStep.HeatLotEntry:
                CurrentStep = Enum_ReceivingWorkflowStep.WeightQuantityEntry;
                break;

            case Enum_ReceivingWorkflowStep.PackageTypeEntry:
                CurrentStep = Enum_ReceivingWorkflowStep.HeatLotEntry;
                break;

            case Enum_ReceivingWorkflowStep.Review:
                CurrentStep = IsManualEntryFlow
                    ? Enum_ReceivingWorkflowStep.ManualEntry
                    : Enum_ReceivingWorkflowStep.PackageTypeEntry;
                break;

            default:
                return Model_ReceivingWorkflowStepResult.ErrorResult(
                    new List<string> { $"Cannot go back from step {CurrentStep}" }
                );
        }

        return Model_ReceivingWorkflowStepResult.SuccessResult(
            CurrentStep,
            $"Returned to {CurrentStep}"
        );
    }

    public Model_ReceivingWorkflowStepResult GoToStep(Enum_ReceivingWorkflowStep step)
    {
        // Remember which door the clerk came in through. Only the three entry modes set it, so
        // stepping forward or back inside a receipt cannot flip the flow underneath it.
        if (step is Enum_ReceivingWorkflowStep.ManualEntry)
        {
            IsManualEntryFlow = true;
        }
        else if (
            step
            is Enum_ReceivingWorkflowStep.POEntry
                or Enum_ReceivingWorkflowStep.EditMode
        )
        {
            IsManualEntryFlow = false;
            IsByReceiverFlow = false;
        }

        // The By Receiver list is its own door into the walk, so entering it records the mode.
        if (step is Enum_ReceivingWorkflowStep.ReceiverSelection)
        {
            IsByReceiverFlow = true;
            IsManualEntryFlow = false;
        }

        // Entering the PO or part step by hand restores the full walk.
        if (
            step is Enum_ReceivingWorkflowStep.POEntry
                or Enum_ReceivingWorkflowStep.PartSelection
        )
        {
            _partSelectionSkipped = false;
        }

        CurrentStep = step;
        return Model_ReceivingWorkflowStepResult.SuccessResult(
            CurrentStep,
            $"Navigated to {CurrentStep}"
        );
    }


    public void ClearUIInputs()
    {
        _viewModelRegistry.ClearAllInputs();
    }

    public async Task<Model_SaveResult> SaveToLabelDataOnlyAsync()
    {
        _logger.LogInfo($"{nameof(SaveToLabelDataOnlyAsync)} redirected to label queue save.");

        if (!TryBeginSave())
        {
            _logger.LogWarning("A save is already running; the label-queue save was refused.");
            return CreateRefusedSaveResult();
        }

        try
        {
            var result = await SaveToDatabaseOnlyCoreAsync();

            result.LabelQueueSuccess = result.DatabaseSuccess;
            result.ArchiveQueueSuccess = result.DatabaseSuccess;
            result.LabelQueuePath = "MySQL.receiving_label_data";
            result.ArchiveQueuePath = "MySQL.receiving_history (archive on clear)";

            return result;
        }
        finally
        {
            EndSave();
        }
    }

    public async Task<Model_ReceivingReceiptSaveResult> ReconcileReceiptsAsync(
        IReadOnlyList<Model_ReceivingLoad> submittedLoads
    )
    {
        ArgumentNullException.ThrowIfNull(submittedLoads);

        if (submittedLoads.Count == 0)
        {
            return new Model_ReceivingReceiptSaveResult();
        }

        try
        {
            return await _mysqlReceiving.ReconcileReceiptsAsync(submittedLoads);
        }
        catch (Exception ex)
        {
            return new Model_ReceivingReceiptSaveResult
            {
                IsUncertain = true,
                Failure = CreateFailure(ReconcileFailureOperatorAction, exception: ex),
            };
        }
    }

    public async Task<Model_SaveResult> SaveToDatabaseOnlyAsync()
    {
        if (!TryBeginSave())
        {
            _logger.LogWarning("A save is already running; the database-only save was refused.");
            return CreateRefusedSaveResult();
        }

        try
        {
            return await SaveToDatabaseOnlyCoreAsync();
        }
        finally
        {
            EndSave();
        }
    }

    private async Task<Model_SaveResult> SaveToDatabaseOnlyCoreAsync()
    {
        var result = new Model_SaveResult();
        var loadsToSave = CurrentSession.Loads.ToList();

        // Validate session
        var validation = await _validation.ValidateSessionAsync(loadsToSave);
        if (!validation.IsValid)
        {
            result.Success = false;
            result.Errors = validation.Errors;
            result.ReceiptSaveResult = CreateNotSubmittedReceiptResult(
                SaveNotSubmittedOperatorAction,
                string.Join("; ", validation.Errors)
            );
            return result;
        }

        try
        {
            var receiptSaveResult = await _mysqlReceiving.SaveReceivingLoadsAsync(loadsToSave);
            result.ReceiptSaveResult = receiptSaveResult;
            var confirmedCount = receiptSaveResult.ConfirmedLoadIds.Count;

            if (_appSettings.GetUseInforVisualMockData() && confirmedCount > 0)
            {
                var mockTransactions = BuildMockReceivingTransactions(loadsToSave);
                var mockAppendResult = await _mockDataCatalog.AppendReceivingTransactionsAsync(
                    mockTransactions
                );

                if (!mockAppendResult.IsSuccess)
                {
                    result.Warnings.Add(
                        $"Mock data update failed: {mockAppendResult.ErrorMessage}"
                    );
                    _logger.LogError(
                        $"Mock data update failed after receiving save: {mockAppendResult.ErrorMessage}"
                    );
                }
            }

            if (receiptSaveResult.Failure is not null)
            {
                result.Errors.Add(receiptSaveResult.Failure.OperatorMessage);
            }

            if (receiptSaveResult.ReplayedLoadIds.Count > 0)
            {
                result.Warnings.Add(
                    $"{receiptSaveResult.ReplayedLoadIds.Count} load(s) were already stored with identical values and were confirmed as replays."
                );
            }

            if (receiptSaveResult.HasConflicts)
            {
                result.Warnings.Add(
                    $"{receiptSaveResult.ConflictedLoadIds.Count} load(s) were refused because the stored receipt differs."
                );
            }

            if (receiptSaveResult.HasUnresolvedMarkings)
            {
                result.Warnings.Add(
                    $"{receiptSaveResult.UnresolvedMarkingLoadIds.Count} load(s) were saved without a lot marking because none was resolved."
                );
            }

            // Only rows the queue confirmed count as saved; a conflicted or unconfirmed row does not.
            result.LoadsSaved = confirmedCount;
            result.DatabaseSuccess = AllRowsConfirmed(receiptSaveResult, loadsToSave.Count);
            result.Success = result.DatabaseSuccess;
        }
        catch (Exception ex)
        {
            var failure = CreateFailure(SaveUnexpectedFailureOperatorAction, exception: ex);
            result.DatabaseSuccess = false;
            result.Success = false;
            result.Errors.Add(failure.OperatorMessage);
            result.DatabaseErrorMessage = failure.OperatorMessage;
            result.ReceiptSaveResult = new Model_ReceivingReceiptSaveResult
            {
                IsUncertain = true,
                Failure = failure,
            };
        }

        return result;
    }

    public async Task<Model_SaveResult> SaveSessionAsync(
        IProgress<string>? messageProgress = null,
        IProgress<int>? percentProgress = null
    )
    {
        _logger.LogInfo("Starting session save.");

        if (!TryBeginSave())
        {
            _logger.LogWarning("A session save is already running; the second save was refused.");
            return CreateRefusedSaveResult();
        }

        try
        {
            return await SaveSessionCoreAsync(messageProgress, percentProgress);
        }
        finally
        {
            EndSave();
        }
    }

    private async Task<Model_SaveResult> SaveSessionCoreAsync(
        IProgress<string>? messageProgress,
        IProgress<int>? percentProgress
    )
    {
        var result = new Model_SaveResult();

        try
        {
            messageProgress?.Report("Validating session...");
            percentProgress?.Report(10);

            // Validate session
            _logger.LogInfo("Validating session before save...");
            var validation = await _validation.ValidateSessionAsync(CurrentSession.Loads);
            if (!validation.IsValid)
            {
                _logger.LogWarning(
                    $"Session validation failed: {string.Join(", ", validation.Errors)}"
                );
                result.Success = false;
                result.Errors = validation.Errors;
                result.ReceiptSaveResult = CreateNotSubmittedReceiptResult(
                    SaveNotSubmittedOperatorAction,
                    string.Join("; ", validation.Errors)
                );
                _lastSaveSucceeded = false;
                return result;
            }

            var loadsNeedingFinalAcknowledgment = CurrentSession
                .Loads.Where(load =>
                    load.IsQualityHoldRequired && !load.IsQualityHoldAcknowledged
                )
                .ToList();

            if (loadsNeedingFinalAcknowledgment.Count > 0)
            {
                _logger.LogInfo(
                    $"Requesting final quality hold acknowledgment for {loadsNeedingFinalAcknowledgment.Count} load(s) before queue save."
                );

                var acknowledged = await _qualityHoldWarning.ConfirmBeforeSaveAsync(
                    loadsNeedingFinalAcknowledgment
                );

                if (!acknowledged)
                {
                    result.Success = false;
                    result.Errors.Add(
                        "Quality hold acknowledgment required before saving to receiving_label_data."
                    );
                    result.LabelDataErrorMessage =
                        "Save cancelled because final quality hold acknowledgment was not confirmed.";
                    result.DatabaseErrorMessage = result.LabelDataErrorMessage;
                    result.ReceiptSaveResult = CreateNotSubmittedReceiptResult(
                        SaveCancelledOperatorAction,
                        "Final quality hold acknowledgment was declined."
                    );
                    _lastSaveSucceeded = false;
                    return result;
                }

                foreach (var load in loadsNeedingFinalAcknowledgment)
                {
                    load.IsQualityHoldAcknowledged = true;
                }
            }

            _logger.LogInfo("Reporting progress: Preparing label queue save...");
            messageProgress?.Report("Preparing label queue save...");
            percentProgress?.Report(30);

            _logger.LogInfo("Reporting progress: Saving to label queue...");
            messageProgress?.Report("Saving to label queue...");
            percentProgress?.Report(60);

            // Save to database
            var dbResult = await SaveToDatabaseOnlyCoreAsync();

            result.DatabaseSuccess = dbResult.DatabaseSuccess;
            result.LoadsSaved = dbResult.LoadsSaved;
            result.ReceiptSaveResult = dbResult.ReceiptSaveResult;
            result.LabelQueueSuccess = dbResult.DatabaseSuccess;
            result.ArchiveQueueSuccess = dbResult.DatabaseSuccess;
            result.LabelQueuePath = "MySQL.receiving_label_data";
            result.ArchiveQueuePath = "MySQL.receiving_history (archive on clear)";
            result.Errors.AddRange(dbResult.Errors);
            result.Warnings.AddRange(dbResult.Warnings);
            if (dbResult.Errors.Count > 0)
            {
                result.DatabaseErrorMessage =
                    "Database save failed: " + string.Join("; ", dbResult.Errors);
            }

            if (!string.IsNullOrWhiteSpace(dbResult.LabelDataErrorMessage))
            {
                result.LabelDataErrorMessage = dbResult.LabelDataErrorMessage;
            }

            _logger.LogInfo("Reporting progress: Finalizing...");
            messageProgress?.Report("Finalizing...");
            percentProgress?.Report(90);

            // Only a save that confirmed every submitted row clears the draft.
            result.Success = AllRowsConfirmed(result.ReceiptSaveResult, CurrentSession.Loads.Count);
            _lastSaveSucceeded = result.Success;

            if (result.Success)
            {
                _logger.LogInfo("Save completed successfully. Clearing session.");
                await _sessionManager.ClearSessionAsync();
                CurrentSession.Loads.Clear();
            }
            else
            {
                _logger.LogWarning(
                    $"Save did not confirm every receipt. Draft kept. Success: {result.Success}"
                );
            }

            percentProgress?.Report(100);
            return result;
        }
        catch (Exception ex)
        {
            var failure = CreateFailure(SaveUnexpectedFailureOperatorAction, exception: ex);
            result.Success = false;
            result.DatabaseSuccess = false;
            result.Errors.Add(failure.OperatorMessage);
            result.LabelDataErrorMessage = failure.OperatorMessage;
            result.DatabaseErrorMessage = failure.OperatorMessage;
            result.ReceiptSaveResult = new Model_ReceivingReceiptSaveResult
            {
                IsUncertain = true,
                Failure = failure,
            };
            _lastSaveSucceeded = false;
            return result;
        }
    }

    private bool TryBeginSave() =>
        Interlocked.CompareExchange(ref _saveInProgress, 1, 0) == 0;

    private void EndSave() => Interlocked.Exchange(ref _saveInProgress, 0);

    private static bool AllRowsConfirmed(
        Model_ReceivingReceiptSaveResult? receiptSaveResult,
        int submittedCount
    )
    {
        return receiptSaveResult is not null
            && receiptSaveResult.IsSuccess
            && receiptSaveResult.ConfirmedLoadIds.Count == submittedCount;
    }

    private Model_SaveResult CreateRefusedSaveResult()
    {
        var failure = CreateFailure(SaveInProgressOperatorAction, asWarning: true);
        return new Model_SaveResult
        {
            Success = false,
            DatabaseSuccess = false,
            Errors = [failure.OperatorMessage],
            DatabaseErrorMessage = failure.OperatorMessage,
            LabelDataErrorMessage = failure.OperatorMessage,
            ReceiptSaveResult = new Model_ReceivingReceiptSaveResult { Failure = failure },
        };
    }

    private Model_ReceivingReceiptSaveResult CreateNotSubmittedReceiptResult(
        string operatorAction,
        string logDetail
    )
    {
        return new Model_ReceivingReceiptSaveResult
        {
            Failure = CreateFailure(operatorAction, logDetail),
        };
    }

    private Model_ReceivingIncidentResult CreateFailure(
        string operatorAction,
        string? logDetail = null,
        Exception? exception = null,
        bool asWarning = false
    )
    {
        var incidentCode = Helper_Receiving_OperatorMessage.CreateIncidentCode();
        var operatorMessage = Helper_Receiving_OperatorMessage.BuildOperatorMessage(
            operatorAction,
            incidentCode
        );
        var original = !string.IsNullOrWhiteSpace(logDetail)
            ? logDetail.Trim()
            : exception?.Message?.Trim();
        var logEntry = string.IsNullOrWhiteSpace(original)
            ? $"Incident {incidentCode}: {operatorAction}"
            : $"Incident {incidentCode}: {operatorAction} | {original}";

        if (asWarning)
        {
            _logger.LogWarning(logEntry);
        }
        else
        {
            _logger.LogError(logEntry, exception);
        }

        return new Model_ReceivingIncidentResult
        {
            IncidentCode = incidentCode,
            OperatorMessage = operatorMessage,
            CanRetry = true,
        };
    }

    public async Task ResetWorkflowAsync()
    {
        CurrentSession = new Model_ReceivingSession
        {
            User = _userSessionManager.CurrentSession?.User,
        };
        NumberOfLoads = 1;
        CurrentStep = Enum_ReceivingWorkflowStep.POEntry;
        CurrentPONumber = null;
        CurrentPart = null;
        IsPoPartListLoaded = false;
        IsNonPOItem = false;
        CurrentLocation = string.Empty;
        RequestedEditDataSource = Enum_DataSourceType.Memory;
        IsByReceiverFlow = false;
        SelectedReceiver = null;
        _lastSaveSucceeded = false;
        _currentBatchLoads.Clear();

        _viewModelRegistry.ClearAllInputs();

        await _sessionManager.ClearSessionAsync();
        _stepChanged.Raise(this, EventArgs.Empty);
    }

    public async Task<Model_LabelDataClearResult> ResetLabelDataAsync(bool clearAllRows = false)
    {
        var currentUser = _userSessionManager.CurrentSession?.User;
        var employeeNumber = currentUser?.EmployeeNumber ?? 0;
        if (!clearAllRows && employeeNumber <= 0)
        {
            return new Model_LabelDataClearResult
            {
                LabelQueueCleared = false,
                ArchiveQueueCleared = false,
                ArchiveQueueError =
                    "A valid 4-digit employee number is required to clear your receiving label rows.",
            };
        }

        if (clearAllRows)
        {
            var authorizationResult = await EnsureAdminOrDeveloperAsync(employeeNumber);
            if (!authorizationResult.IsSuccess)
            {
                return new Model_LabelDataClearResult
                {
                    LabelQueueCleared = false,
                    ArchiveQueueCleared = false,
                    ArchiveQueueError =
                        authorizationResult.ErrorMessage
                        ?? "Only Admin or Developer users can clear all receiving label rows.",
                };
            }
        }

        var archivedBy = currentUser?.WindowsUsername ?? Environment.UserName;
        _logger.LogInfo($"Clear Label Data requested by {archivedBy}.");

        var clearResult = await _mysqlReceiving.ClearLabelDataToHistoryAsync(
            archivedBy,
            employeeNumber,
            clearAllRows
        );
        if (clearResult.IsSuccess)
        {
            _logger.LogInfo($"Clear Label Data succeeded. Rows moved: {clearResult.Data}");

            if (_masterLabelData is not null)
            {
                var masterResult = await _masterLabelData.ClearAsync(
                    "Receiving",
                    employeeNumber,
                    clearAllRows
                );
                if (!masterResult.IsSuccess)
                {
                    _logger.LogWarning(
                        $"Label rows were cleared, but master labels were not: {masterResult.ErrorMessage}"
                    );
                    return new Model_LabelDataClearResult
                    {
                        LabelQueueCleared = false,
                        ArchiveQueueCleared = false,
                        ArchiveQueueError =
                            $"Label rows were cleared, but master labels were not: {masterResult.ErrorMessage}",
                    };
                }
            }

            return new Model_LabelDataClearResult
            {
                LabelQueueCleared = true,
                ArchiveQueueCleared = true,
            };
        }

        _logger.LogWarning($"Clear Label Data failed: {clearResult.ErrorMessage}");
        return new Model_LabelDataClearResult
        {
            LabelQueueCleared = false,
            ArchiveQueueCleared = false,
            ArchiveQueueError = clearResult.ErrorMessage,
        };
    }

    private async Task<Model_Dao_Result> EnsureAdminOrDeveloperAsync(int employeeNumber)
    {
        if (employeeNumber <= 0)
        {
            return Model_Dao_Result_Factory.Failure(
                "Only Admin or Developer users can clear all receiving label rows."
            );
        }

        if (!_userPrivileges.IsInitialized || _userPrivileges.CurrentUserId != employeeNumber)
        {
            var initializeResult = await _userPrivileges.InitializeAsync(employeeNumber);
            if (!initializeResult.IsSuccess)
            {
                return initializeResult;
            }
        }

        return _userPrivileges.HasAnyRole("Admin", "Developer")
            ? Model_Dao_Result_Factory.Success()
            : Model_Dao_Result_Factory.Failure(
                "Only Admin or Developer users can clear all receiving label rows."
            );
    }

    public async Task<bool> HasActiveLabelDataAsync()
    {
        return await _mysqlReceiving.HasActiveLabelDataAsync();
    }

    public async Task PersistSessionAsync()
    {
        if (_sessionManager.SessionExists())
        {
            await _sessionManager.ClearSessionAsync();
        }
    }

    private static string NormalizeLocation(string? location)
    {
        return string.IsNullOrWhiteSpace(location)
            ? "RECV"
            : location.Trim().ToUpperInvariant();
    }

    private List<Model_InforVisualMockReceivingTransaction> BuildMockReceivingTransactions(
        IReadOnlyList<Model_ReceivingLoad> loads
    )
    {
        var transactions = new List<Model_InforVisualMockReceivingTransaction>();

        foreach (
            var receiptGroup in loads.GroupBy(load => new
            {
                PONumber = NormalizeMockPoNumber(load.PoNumber),
                PartId = load.PartID?.Trim().ToUpperInvariant() ?? string.Empty,
                POLineNumber = load.PoLineNumber?.Trim() ?? string.Empty,
                ReceivedDate = load.ReceivedDate.Date,
            })
        )
        {
            var orderedLoads = receiptGroup
                .OrderByDescending(load => load.WeightQuantity)
                .ThenBy(load => load.LoadNumber)
                .ThenBy(load => load.LoadID)
                .ToList();
            var assignedLocations = ResolveMockCurrentLocations(orderedLoads);

            transactions.AddRange(
                orderedLoads.Select(load => new Model_InforVisualMockReceivingTransaction
                {
                    SourceLoadId = load.LoadID.ToString(),
                    PONumber = NormalizeMockPoNumber(load.PoNumber),
                    PartID = load.PartID,
                    POLineNumber = load.PoLineNumber,
                    Quantity = load.WeightQuantity,
                    UnitOfMeasure = load.UnitOfMeasure,
                    ReceivedDate = load.ReceivedDate,
                    TransactionDate = load.ReceivedDate,
                    ReceiptWarehouseId = "002",
                    ReceiptLocationId = NormalizeLocation(load.InitialLocation),
                    CurrentWarehouseId = "002",
                    CurrentLocationId = assignedLocations[load.LoadID],
                    EmployeeNumber = load.EmployeeNumber,
                    UserId = load.UserId ?? string.Empty,
                })
            );
        }

        return transactions;
    }

    private Dictionary<Guid, string> ResolveMockCurrentLocations(
        IReadOnlyList<Model_ReceivingLoad> loads
    )
    {
        var assignedLocations = new Dictionary<Guid, string>();
        if (loads.Count == 0)
        {
            return assignedLocations;
        }

        if (loads.Count == 1)
        {
            assignedLocations[loads[0].LoadID] = ResolveMockCurrentLocation(loads[0]);
            return assignedLocations;
        }

        var primaryLocation = ResolveMockCurrentLocation(loads[0]);
        var receiptLocation = NormalizeLocation(loads[0].InitialLocation);
        var catalogLocations = _mockDataCatalog
            .GetLocations()
            .Select(NormalizeLocation)
            .Where(location =>
                !string.IsNullOrWhiteSpace(location)
                && !string.Equals(location, receiptLocation, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(location, primaryLocation, StringComparison.OrdinalIgnoreCase)
            )
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var candidateLocations = new List<string> { receiptLocation, primaryLocation };
        candidateLocations.AddRange(catalogLocations);

        var randomSeed = HashCode.Combine(
            NormalizeMockPoNumber(loads[0].PoNumber),
            loads[0].PartID?.Trim().ToUpperInvariant() ?? string.Empty,
            loads[0].PoLineNumber?.Trim() ?? string.Empty,
            loads[0].ReceivedDate.Date,
            loads.Count
        );
        var random = new Random(randomSeed);
        var shuffledLocations = candidateLocations
            .Where(location => !string.IsNullOrWhiteSpace(location))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(_ => random.Next())
            .ToList();

        for (var index = 0; index < loads.Count; index++)
        {
            var destinationLocation =
                index < shuffledLocations.Count
                    ? shuffledLocations[index]
                    : $"V-C0-{index + 1:00}";

            assignedLocations[loads[index].LoadID] = destinationLocation;
        }

        return assignedLocations;
    }

    private string ResolveMockCurrentLocation(Model_ReceivingLoad load)
    {
        var catalog = _mockDataCatalog.GetCatalog();
        var normalizedPoNumber = NormalizeMockPoNumber(load.PoNumber);
        var normalizedPartId = load.PartID?.Trim().ToUpperInvariant() ?? string.Empty;
        var normalizedLineNumber = load.PoLineNumber?.Trim() ?? string.Empty;

        var matchedPurchaseOrderPart = catalog
            .PurchaseOrders.Where(po =>
                string.Equals(
                    po.PONumber,
                    normalizedPoNumber,
                    StringComparison.OrdinalIgnoreCase
                )
            )
            .SelectMany(po => po.Parts)
            .FirstOrDefault(part =>
                string.Equals(part.PartID, normalizedPartId, StringComparison.OrdinalIgnoreCase)
                && (
                    string.IsNullOrWhiteSpace(normalizedLineNumber)
                    || string.Equals(
                        part.POLineNumber,
                        normalizedLineNumber,
                        StringComparison.OrdinalIgnoreCase
                    )
                )
            );

        if (!string.IsNullOrWhiteSpace(matchedPurchaseOrderPart?.DefaultLocationId))
        {
            return NormalizeLocation(matchedPurchaseOrderPart.DefaultLocationId);
        }

        var matchedPart = catalog.Parts.FirstOrDefault(part =>
            string.Equals(part.PartID, normalizedPartId, StringComparison.OrdinalIgnoreCase)
        );

        return !string.IsNullOrWhiteSpace(matchedPart?.DefaultLocationId)
            ? NormalizeLocation(matchedPart.DefaultLocationId)
            : NormalizeLocation(load.InitialLocation);
    }

    private static string NormalizeMockPoNumber(string? poNumber)
    {
        if (string.IsNullOrWhiteSpace(poNumber))
        {
            return string.Empty;
        }

        var trimmed = poNumber.Trim().ToUpperInvariant();
        var match = s_mockPoPattern.Match(trimmed);
        if (!match.Success)
        {
            return trimmed;
        }

        var digits = match.Groups["digits"].Value;
        var suffix = match.Groups["suffix"].Value.ToUpperInvariant();
        return $"PO-{digits.PadLeft(6, '0')}{suffix}";
    }
}
