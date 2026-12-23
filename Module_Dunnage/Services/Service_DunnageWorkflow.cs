using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Helpers.Events;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Dunnage.Contracts;
using MTM_Receiving_Application.Module_Dunnage.Enums;
using MTM_Receiving_Application.Module_Dunnage.Helpers;
using MTM_Receiving_Application.Module_Dunnage.Models;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;

namespace MTM_Receiving_Application.Module_Dunnage.Services;
public partial class Service_DunnageWorkflow : IService_DunnageWorkflow, IDisposable
{
    private readonly IService_MySQL_Dunnage _dunnageService;
    private readonly IService_UserSessionManager _sessionManager;
    private readonly IService_LoggingUtility _logger;
    private readonly IService_ErrorHandler _errorHandler;
    private readonly IService_ViewModelRegistry _viewModelRegistry;
    private readonly IService_ReceivingValidation _receivingValidation;
    private readonly IService_UserPrivileges _userPrivileges;
    private readonly IService_UserPreferences _userPreferences;
    private readonly IService_MasterLabelData? _masterLabelData;
    private readonly List<Model_DunnageLoad> _currentEntryLoads = new();
    private readonly WeakEventSource _stepChanged = new();
    private readonly WeakEventSource<string> _statusMessageRaised = new();
    private readonly WeakEventSource _labelDataCleared = new();
    private readonly WeakEventSource _navigationLockChanged = new();

    public Enum_DunnageWorkflowStep CurrentStep { get; private set; }
    public Model_DunnageSession CurrentSession { get; private set; } = new();
    public Model_SaveResult? LastSaveResult { get; private set; }
    public IReadOnlyList<Model_DunnageLoad> LastSavedLoads { get; private set; } = (Model_DunnageLoad[])[];
    public bool IsNavigationLocked { get; private set; }

    public int NumberOfLoads
    {
        get => CurrentSession.NumberOfLoads <= 0 ? 1 : CurrentSession.NumberOfLoads;
        set => CurrentSession.NumberOfLoads = Math.Max(1, value);
    }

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

    public event EventHandler? LabelDataCleared
    {
        add => _labelDataCleared.Subscribe(value);
        remove => _labelDataCleared.Unsubscribe(value);
    }

    public event EventHandler? NavigationLockChanged
    {
        add => _navigationLockChanged.Subscribe(value);
        remove => _navigationLockChanged.Unsubscribe(value);
    }

    public Service_DunnageWorkflow(
        IService_MySQL_Dunnage dunnageService,
        IService_UserSessionManager sessionManager,
        IService_LoggingUtility logger,
        IService_ErrorHandler errorHandler,
        IService_ViewModelRegistry viewModelRegistry,
        IService_SettingsCoreFacade settingsCore,
        IService_ReceivingValidation receivingValidation,
        IService_UserPrivileges userPrivileges,
        IService_UserPreferences userPreferences,
        IService_MasterLabelData? masterLabelData = null
    )
    {
        _dunnageService = dunnageService;
        _sessionManager = sessionManager;
        _logger = logger;
        ArgumentNullException.ThrowIfNull(settingsCore);
        _errorHandler = errorHandler;
        _viewModelRegistry = viewModelRegistry;
        _receivingValidation = receivingValidation;
        _userPrivileges = userPrivileges;
        _userPreferences = userPreferences;
        _masterLabelData = masterLabelData;

        _sessionManager.SessionTimedOut += OnSessionTimedOut;
    }

    private void OnSessionTimedOut(object? sender, object e)
    {
        ClearSession();
    }

    /// <summary>
    /// Opens the module in the operator's stored mode, or in the guided entry when nothing
    /// usable is stored.
    /// </summary>
    /// <remarks>
    /// A missing mode and a mode this version no longer has both open the guided entry, and the
    /// stored value is corrected in the same call so the next launch needs no second decision.
    /// </remarks>
    public async Task<bool> StartWorkflowAsync()
    {
        ClearSession();

        switch (_sessionManager.CurrentSession?.User?.DefaultDunnageMode?.Trim().ToLowerInvariant())
        {
            case "guided":
                GoToStep(Enum_DunnageWorkflowStep.TypeSelection);
                _statusMessageRaised.Raise(this, "Starting Guided Wizard mode");
                break;
            case "edit":
                GoToStep(Enum_DunnageWorkflowStep.EditMode);
                _statusMessageRaised.Raise(this, "Starting Edit mode");
                break;
            case "image-search":
                GoToStep(Enum_DunnageWorkflowStep.ImagePartSearch);
                _statusMessageRaised.Raise(this, "Starting Image Search mode");
                break;
            default:
                GoToStep(Enum_DunnageWorkflowStep.TypeSelection);
                _statusMessageRaised.Raise(this, "Starting Guided Wizard mode");
                await StoreGuidedDefaultAsync();
                break;
        }

        return true;
    }

    private async Task StoreGuidedDefaultAsync()
    {
        var user = _sessionManager.CurrentSession?.User;
        if (user is null || string.IsNullOrWhiteSpace(user.WindowsUsername))
        {
            return;
        }

        var result = await _userPreferences.UpdateDefaultDunnageModeAsync(
            user.WindowsUsername,
            "guided"
        );

        if (result.IsSuccess)
        {
            user.DefaultDunnageMode = "guided";
        }
        else
        {
            _logger.LogWarning(
                $"Unable to correct the stored Non-Inventoried Labels default mode: {result.ErrorMessage}"
            );
        }
    }

    public async Task<Model_WorkflowStepResult> AdvanceToNextStepAsync()
    {
        var warningMessage = string.Empty;

        try
        {
            switch (CurrentStep)
            {
                case Enum_DunnageWorkflowStep.TypeSelection:
                    if (CurrentSession.SelectedTypeId <= 0)
                    {
                        return new Model_WorkflowStepResult
                        {
                            IsSuccess = false,
                            ErrorMessage = "Please select a non-inventoried type.",
                        };
                    }

                    CurrentSession.IsPartSelectionFromImageSearch = false;
                    GoToStep(Enum_DunnageWorkflowStep.PartSelection);
                    break;

                case Enum_DunnageWorkflowStep.PartSelection:
                    if (CurrentSession.SelectedPart == null)
                    {
                        return new Model_WorkflowStepResult
                        {
                            IsSuccess = false,
                            ErrorMessage = "Please select a part.",
                        };
                    }

                    GoToStep(Enum_DunnageWorkflowStep.QuantityEntry);
                    break;

                case Enum_DunnageWorkflowStep.QuantityEntry:
                    EnsureLoadQuantitySlots();
                    if (NumberOfLoads < 1)
                    {
                        return new Model_WorkflowStepResult
                        {
                            IsSuccess = false,
                            ErrorMessage = "Number of loads must be at least 1.",
                        };
                    }

                    for (var index = 0; index < CurrentSession.LoadQuantities.Count; index++)
                    {
                        if (CurrentSession.LoadQuantities[index] <= 0)
                        {
                            return new Model_WorkflowStepResult
                            {
                                IsSuccess = false,
                                ErrorMessage =
                                    $"Load {index + 1}: Quantity must be greater than zero.",
                            };
                        }
                    }

                    GenerateCurrentEntryLoads();
                    GoToStep(Enum_DunnageWorkflowStep.DetailsEntry);
                    break;

                case Enum_DunnageWorkflowStep.DetailsEntry:
                    var locationValidation = await EnsureDefaultAndValidatedLocationAsync();
                    if (!locationValidation.IsValid)
                    {
                        return new Model_WorkflowStepResult
                        {
                            IsSuccess = false,
                            ErrorMessage = locationValidation.Message,
                        };
                    }

                    if (locationValidation.Severity == Enum_ValidationSeverity.Warning)
                    {
                        warningMessage = locationValidation.Message;
                    }

                    ApplySessionDetailsToCurrentEntryLoads();
                    GoToStep(Enum_DunnageWorkflowStep.Review);
                    break;

                case Enum_DunnageWorkflowStep.Review:
                    return new Model_WorkflowStepResult
                    {
                        IsSuccess = false,
                        ErrorMessage = "Already at Review step. Use Save to finish.",
                    };
            }

            return new Model_WorkflowStepResult
            {
                IsSuccess = true,
                TargetStep = CurrentStep,
                WarningMessage = warningMessage,
            };
        }
        catch (Exception ex)
        {
            await _errorHandler.HandleErrorAsync(
                "Error advancing step",
                Enum_ErrorSeverity.Error,
                ex,
                true
            );
            return new Model_WorkflowStepResult
            {
                IsSuccess = false,
                ErrorMessage = ex.Message,
            };
        }
    }

    public void GoToStep(Enum_DunnageWorkflowStep step)
    {
        if (step == Enum_DunnageWorkflowStep.TypeSelection)
        {
            if (CurrentStep == Enum_DunnageWorkflowStep.Review)
            {
                _currentEntryLoads.Clear();
            }

            // Going back one page keeps the walk's work; arriving from anywhere else - a mode
            // chip, Image Search, or the end of a save - starts the walk clean.
            if (
                CurrentStep != Enum_DunnageWorkflowStep.PartSelection
                && CurrentStep != Enum_DunnageWorkflowStep.QuantityEntry
                && CurrentStep != Enum_DunnageWorkflowStep.DetailsEntry
            )
            {
                ClearSession();
            }
        }

        CurrentStep = step;
        _stepChanged.Raise(this, EventArgs.Empty);
    }

    public void Dispose()
    {
        _sessionManager.SessionTimedOut -= OnSessionTimedOut;
    }

    public async Task<Model_SaveResult> SaveToDatabaseOnlyAsync()
    {
        LastSavedLoads = (Model_DunnageLoad[])[];

        try
        {
            if (CurrentSession.Loads.Count == 0)
            {
                GenerateCurrentEntryLoads();
                ApplySessionDetailsToCurrentEntryLoads();
            }

            var loads = new List<Model_DunnageLoad>(CurrentSession.Loads);
            if (loads.Count == 0)
            {
                LastSaveResult = new Model_SaveResult
                {
                    IsSuccess = false,
                    ErrorMessage = "No data to save.",
                    DatabaseErrorMessage = "No data to save.",
                    LabelDataErrorMessage = "No data to save.",
                };
                return LastSaveResult;
            }

            var dbResult = await _dunnageService.SaveLoadsAsync(loads);
            var errorMessage = dbResult.IsSuccess
                ? string.Empty
                : dbResult.ErrorMessage ?? "Failed to save loads.";

            if (dbResult.IsSuccess && CurrentSession.SelectedPart?.NeedsNoLabel != true)
            {
                LastSavedLoads = loads.ToArray();
            }

            LastSaveResult = new Model_SaveResult
            {
                IsSuccess = dbResult.IsSuccess,
                DatabaseSuccess = dbResult.IsSuccess,
                LabelQueueSuccess = dbResult.IsSuccess,
                RecordsSaved = dbResult.IsSuccess ? loads.Count : 0,
                ErrorMessage = errorMessage,
                DatabaseErrorMessage = errorMessage,
                LabelDataErrorMessage = errorMessage,
            };

            return LastSaveResult;
        }
        catch (Exception ex)
        {
            await _errorHandler.HandleErrorAsync(
                "Error saving to database",
                Enum_ErrorSeverity.Error,
                ex,
                true
            );
            LastSaveResult = new Model_SaveResult
            {
                IsSuccess = false,
                ErrorMessage = ex.Message,
                DatabaseErrorMessage = ex.Message,
                LabelDataErrorMessage = ex.Message,
            };
            return LastSaveResult;
        }
    }

    public async Task<Model_SaveResult> SaveSessionAsync()
    {
        return await SaveToDatabaseOnlyAsync();
    }

    public async Task<bool> HasActiveLabelDataAsync()
    {
        return await _dunnageService.HasActiveLabelDataAsync();
    }

    public void ClearSession()
    {
        _currentEntryLoads.Clear();
        CurrentSession = new Model_DunnageSession();
        LastSaveResult = null;
        LastSavedLoads = (Model_DunnageLoad[])[];
        NumberOfLoads = 1;
        SetNavigationLock(false);
        _viewModelRegistry.ClearAllInputs();
        _statusMessageRaised.Raise(this, "Session cleared");
    }

    public bool HasUnsavedData()
    {
        if (CurrentStep == Enum_DunnageWorkflowStep.Complete)
        {
            return false;
        }

        if (CurrentSession.Loads.Count > 0 || _currentEntryLoads.Count > 0)
        {
            return true;
        }

        if (CurrentSession.SelectedTypeId > 0 || CurrentSession.SelectedPart is not null)
        {
            return true;
        }

        if (
            string.IsNullOrWhiteSpace(CurrentSession.PONumber) is false
            || string.IsNullOrWhiteSpace(CurrentSession.Location) is false
            || string.IsNullOrWhiteSpace(CurrentSession.InventoryMethod) is false
        )
        {
            return true;
        }

        if (CurrentSession.NumberOfLoads > 1 || CurrentSession.Quantity > 0)
        {
            return true;
        }

        if (CurrentSession.LoadQuantities.Any(quantity => quantity > 0))
        {
            return true;
        }

        return Enumerable.Range(1, 10).Any(slot =>
            !string.IsNullOrWhiteSpace(CurrentSession.GetUdcValue(slot))
        );
    }

    public void SetNavigationLock(bool isLocked)
    {
        if (IsNavigationLocked == isLocked)
        {
            return;
        }

        IsNavigationLocked = isLocked;
        _navigationLockChanged.Raise(this, EventArgs.Empty);
    }

    public async Task<Model_Dao_Result<int>> ClearLabelDataAsync(bool clearAllRows = false)
    {
        try
        {
            var currentUser = _sessionManager.CurrentSession?.User;
            var employeeNumber = currentUser?.EmployeeNumber ?? 0;
            if (!clearAllRows && employeeNumber <= 0)
            {
                return Model_Dao_Result_Factory.Failure<int>(
                    "A valid 4-digit employee number is required to clear your non-inventoried label rows."
                );
            }

            if (clearAllRows)
            {
                var authorizationResult = await EnsureAdminOrDeveloperAsync(employeeNumber);
                if (!authorizationResult.IsSuccess)
                {
                    return Model_Dao_Result_Factory.Failure<int>(
                        authorizationResult.ErrorMessage
                            ?? "Only Admin or Developer users can clear all non-inventoried label rows."
                    );
                }
            }

            var archivedBy = currentUser?.WindowsUsername ?? "System";
            var result = await _dunnageService.ClearLabelDataAsync(
                archivedBy,
                employeeNumber,
                clearAllRows
            );
            if (result.IsSuccess && _masterLabelData is not null)
            {
                var masterResult = await _masterLabelData.ClearAsync(
                    "Dunnage",
                    employeeNumber,
                    clearAllRows
                );
                if (!masterResult.IsSuccess)
                {
                    _logger.LogWarning(
                        $"Label rows were cleared, but master labels were not: {masterResult.ErrorMessage}"
                    );
                    return Model_Dao_Result_Factory.Failure<int>(
                        $"Label rows were cleared, but master labels were not: {masterResult.ErrorMessage}"
                    );
                }
            }

            if (result.IsSuccess)
            {
                _statusMessageRaised.Raise(
                    this,
                    $"Label data cleared — {result.Data} row(s) archived"
                );
                _labelDataCleared.Raise(this, EventArgs.Empty);
            }
            else
            {
                _statusMessageRaised.Raise(
                    this,
                    $"Clear Label Data failed: {result.ErrorMessage}"
                );
            }

            return result;
        }
        catch (Exception ex)
        {
            await _errorHandler.HandleErrorAsync(
                "Error clearing label data",
                Enum_ErrorSeverity.Error,
                ex,
                true
            );
            return Model_Dao_Result_Factory.Failure<int>(
                $"Error clearing label data: {ex.Message}"
            );
        }
    }

    private async Task<Model_Dao_Result> EnsureAdminOrDeveloperAsync(int employeeNumber)
    {
        if (employeeNumber <= 0)
        {
            return Model_Dao_Result_Factory.Failure(
                "Only Admin or Developer users can clear all non-inventoried label rows."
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
                "Only Admin or Developer users can clear all non-inventoried label rows."
            );
    }

    public async Task AddCurrentLoadToSessionAsync()
    {
        try
        {
            GenerateCurrentEntryLoads();
            ApplySessionDetailsToCurrentEntryLoads();

            if (_currentEntryLoads.Count > 0)
            {
                _logger.LogInfo(
                    $"Added {_currentEntryLoads.Count} load(s) to session for part {CurrentSession.SelectedPart?.PartId}",
                    "DunnageWorkflow"
                );
                _statusMessageRaised.Raise(this, "Added loads to session");
            }
        }
        catch (Exception ex)
        {
            await _errorHandler.HandleErrorAsync(
                "Error adding load to session",
                Enum_ErrorSeverity.Medium,
                ex,
                false
            );
        }
    }

    private void EnsureLoadQuantitySlots()
    {
        while (CurrentSession.LoadQuantities.Count < NumberOfLoads)
        {
            var defaultQuantity =
                CurrentSession.LoadQuantities.Count == 0 && CurrentSession.Quantity > 0
                    ? CurrentSession.Quantity
                    : 0m;
            CurrentSession.LoadQuantities.Add(defaultQuantity);
        }

        while (CurrentSession.LoadQuantities.Count > NumberOfLoads)
        {
            CurrentSession.LoadQuantities.RemoveAt(CurrentSession.LoadQuantities.Count - 1);
        }

        CurrentSession.Quantity = CurrentSession.LoadQuantities.FirstOrDefault();
    }

    private void GenerateCurrentEntryLoads()
    {
        if (CurrentSession.SelectedPart is null || NumberOfLoads < 1)
        {
            return;
        }

        EnsureLoadQuantitySlots();

        foreach (var load in _currentEntryLoads)
        {
            CurrentSession.Loads.Remove(load);
        }

        _currentEntryLoads.Clear();

        var existingReviewedCount = CurrentSession.Loads.Count;
        for (var index = 0; index < NumberOfLoads; index++)
        {
            var load = CreateLoadFromCurrentSession(
                existingReviewedCount + index + 1,
                CurrentSession.LoadQuantities[index]
            );
            CurrentSession.Loads.Add(load);
            _currentEntryLoads.Add(load);
        }
    }

    private bool HasEntryLoadQuantityChanged()
    {
        EnsureLoadQuantitySlots();

        if (_currentEntryLoads.Count != CurrentSession.LoadQuantities.Count)
        {
            return true;
        }

        return _currentEntryLoads
            .Select((load, index) => load.Quantity != CurrentSession.LoadQuantities[index])
            .Any(hasChanged => hasChanged);
    }

    private void ApplySessionDetailsToCurrentEntryLoads()
    {
        if (_currentEntryLoads.Count == 0 || HasEntryLoadQuantityChanged())
        {
            GenerateCurrentEntryLoads();
        }

        var normalizedPoNumber = Helper_DunnagePoNumber.FormatForEntry(CurrentSession.PONumber);
        CurrentSession.PONumber = normalizedPoNumber;
        var location = CurrentSession.Location?.Trim() ?? string.Empty;
        var poNumber = string.IsNullOrWhiteSpace(normalizedPoNumber)
            ? "Nothing Entered"
            : normalizedPoNumber;
        var createdBy = _sessionManager.CurrentSession?.User?.WindowsUsername ?? "Unknown";
        var employeeNumber = _sessionManager.CurrentSession?.User?.EmployeeNumber;
        var inventoryMethod = string.IsNullOrWhiteSpace(CurrentSession.InventoryMethod)
            ? "Not Inventoried"
            : CurrentSession.InventoryMethod.Trim();

        foreach (var load in _currentEntryLoads)
        {
            load.PoNumber = poNumber;
            load.Location = location;
            load.HomeLocation = CurrentSession.SelectedPart?.HomeLocation;
            load.TypeName = CurrentSession.SelectedTypeName;
            load.TypeIcon = CurrentSession.SelectedType?.Icon ?? "Help";
            load.TypeImagePath = CurrentSession.SelectedType?.ImagePath;
            load.PartImagePath = CurrentSession.SelectedPart?.ImagePath;
            load.DunnageType = CurrentSession.SelectedTypeName;
            load.TypeId = CurrentSession.SelectedTypeId;
            load.QuantityType = CurrentSession.SelectedPart?.QuantityType ?? "Quantity";
            for (var slot = 1; slot <= 10; slot++)
            {
                load.SetUdcValue(slot, CurrentSession.GetUdcValue(slot));
            }

            load.InventoryMethod = inventoryMethod;
            load.CreatedBy = createdBy;
            load.EmployeeNumber = employeeNumber;
            load.ReceivedDate = DateTime.Now;
        }
    }

    private Model_DunnageLoad CreateLoadFromCurrentSession(int loadNumber, decimal quantity)
    {
        var normalizedPoNumber = Helper_DunnagePoNumber.FormatForEntry(CurrentSession.PONumber);

        var load = new Model_DunnageLoad
        {
            LoadUuid = Guid.NewGuid(),
            PartId = CurrentSession.SelectedPart?.PartId ?? "Unknown",
            Quantity = quantity,
            PoNumber = normalizedPoNumber,
            Location = CurrentSession.Location?.Trim(),
            HomeLocation = CurrentSession.SelectedPart?.HomeLocation,
            DunnageType = CurrentSession.SelectedTypeName,
            TypeName = CurrentSession.SelectedTypeName,
            TypeIcon = CurrentSession.SelectedType?.Icon ?? "Help",
            TypeImagePath = CurrentSession.SelectedType?.ImagePath,
            PartImagePath = CurrentSession.SelectedPart?.ImagePath,
            TypeId = CurrentSession.SelectedTypeId,
            QuantityType = CurrentSession.SelectedPart?.QuantityType ?? "Quantity",
            ReceivedDate = DateTime.Now,
            CreatedBy = _sessionManager.CurrentSession?.User?.WindowsUsername ?? "Unknown",
            EmployeeNumber = _sessionManager.CurrentSession?.User?.EmployeeNumber,
            LoadNumber = loadNumber,
        };

        for (var slot = 1; slot <= 10; slot++)
        {
            load.SetUdcValue(slot, CurrentSession.GetUdcValue(slot));
        }

        return load;
    }

    private async Task<Model_ReceivingValidationResult> EnsureDefaultAndValidatedLocationAsync()
    {
        var resolvedLocation = CurrentSession.Location?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(resolvedLocation))
        {
            return Model_ReceivingValidationResult.Error("Please enter a location.");
        }

        var validation = await _receivingValidation.ValidateLocationAsync(
            resolvedLocation,
            treatVerificationFailureAsWarning: true
        );
        if (!validation.IsValid)
        {
            return validation;
        }

        if (validation.Severity == Enum_ValidationSeverity.Warning)
        {
            _logger.LogWarning(
                $"Non-Inventoried Labels location '{resolvedLocation}' was saved without Infor Visual verification: {validation.Message}"
            );
        }

        CurrentSession.Location = resolvedLocation.ToUpperInvariant();
        return validation;
    }
}
