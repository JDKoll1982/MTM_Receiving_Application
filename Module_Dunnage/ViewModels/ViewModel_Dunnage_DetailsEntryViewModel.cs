using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml.Media;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Contracts.ViewModels;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;
using MTM_Receiving_Application.Module_Dunnage.Contracts;
using MTM_Receiving_Application.Module_Dunnage.Enums;
using MTM_Receiving_Application.Module_Dunnage.Helpers;
using MTM_Receiving_Application.Module_Dunnage.Models;
using MTM_Receiving_Application.Module_Dunnage.Settings;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;
using MTM_Receiving_Application.Module_Shared.ViewModels;

namespace MTM_Receiving_Application.Module_Dunnage.ViewModels;

/// <summary>
/// ViewModel for Dunnage Details Entry
/// </summary>
public partial class ViewModel_Dunnage_DetailsEntry : ViewModel_Shared_Base, IResettableViewModel
{
    private const string SettingsCategory = "Dunnage";
    private const string WarehouseCode = "002";
    private const string FallbackDefaultLocation = "RECV";
    private const int ThumbnailDecodeWidth = 192;

    private readonly IService_DunnageWorkflow _workflowService;
    private readonly IService_Help _helpService;
    private readonly IService_MySQL_Dunnage _dunnageService;
    private readonly IService_Dispatcher _dispatcher;
    private readonly IService_SettingsCoreFacade _settingsCore;
    private readonly IService_UserSessionManager _sessionManager;
    private readonly IService_ViewModelRegistry _viewModelRegistry;

    private List<Model_CustomFieldDefinition> _currentCustomFields = new();

    public ViewModel_Dunnage_DetailsEntry(
        IService_DunnageWorkflow workflowService,
        IService_MySQL_Dunnage dunnageService,
        IService_Dispatcher dispatcher,
        IService_Help helpService,
        IService_ReceivingValidation receivingValidation,
        IService_InforVisual inforVisualService,
        IService_SettingsCoreFacade settingsCore,
        IService_UserSessionManager sessionManager,
        IService_ViewModelRegistry viewModelRegistry,
        IService_ErrorHandler errorHandler,
        IService_LoggingUtility logger,
        IService_Notification notificationService
    )
        : base(errorHandler, logger, notificationService)
    {
        _workflowService = workflowService;
        _helpService = helpService;
        _dunnageService = dunnageService;
        _dispatcher = dispatcher;
        ArgumentNullException.ThrowIfNull(receivingValidation);
        ArgumentNullException.ThrowIfNull(inforVisualService);
        _settingsCore = settingsCore;
        _sessionManager = sessionManager;
        _viewModelRegistry = viewModelRegistry;
        PropertyChanged += OnViewModelPropertyChanged;

        // Subscribe to workflow step changes to re-initialize when this step is reached
        Activate();
        _viewModelRegistry.Register(this);
    }

    public void ResetToDefaults()
    {
        PoNumber = string.Empty;
        Location = string.Empty;
        SpecInputs = new ObservableCollection<Model_SpecInput>();
        TextSpecs = new ObservableCollection<Model_SpecInput>();
        NumberSpecs = new ObservableCollection<Model_SpecInput>();
        BooleanSpecs = new ObservableCollection<Model_SpecInput>();
        ChoiceSpecs = new ObservableCollection<Model_SpecInput>();
        HasTextSpecs = false;
        HasNumberSpecs = false;
        HasBooleanSpecs = false;
        HasChoiceSpecs = false;
        IsInventoryNotificationVisible = false;
        InventoryNotificationMessage = string.Empty;
        InventoryMethod = "Adjust In";
        StatusMessage = string.Empty;
        GoNextCommand.NotifyCanExecuteChanged();
    }

    /// <summary>Listens for workflow step changes while the hosting page is loaded.</summary>
    public void Activate()
    {
        _workflowService.StepChanged -= OnWorkflowStepChanged;
        _workflowService.StepChanged += OnWorkflowStepChanged;
    }

    /// <summary>Stops listening when the hosting page unloads.</summary>
    public void Deactivate()
    {
        _workflowService.StepChanged -= OnWorkflowStepChanged;
    }

    private void OnWorkflowStepChanged(object? sender, EventArgs e)
    {
        if (_workflowService.CurrentStep == Enum_DunnageWorkflowStep.DetailsEntry)
        {
            _dispatcher.TryEnqueue(async () =>
            {
                await LoadSpecsForSelectedPartAsync();
            });
        }
    }

    #region Observable Properties

    [ObservableProperty]
    public partial string PoNumber { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanProceedToNextStep))]
    public partial string Location { get; set; } = string.Empty;

    [ObservableProperty]
    public partial ObservableCollection<Model_SpecInput> SpecInputs { get; set; } = new();

    [ObservableProperty]
    public partial ObservableCollection<Model_SpecInput> TextSpecs { get; set; } = new();

    [ObservableProperty]
    public partial ObservableCollection<Model_SpecInput> NumberSpecs { get; set; } = new();

    [ObservableProperty]
    public partial ObservableCollection<Model_SpecInput> BooleanSpecs { get; set; } = new();

    [ObservableProperty]
    public partial ObservableCollection<Model_SpecInput> ChoiceSpecs { get; set; } = new();

    [ObservableProperty]
    public partial bool HasTextSpecs { get; set; } = false;

    [ObservableProperty]
    public partial bool HasNumberSpecs { get; set; } = false;

    [ObservableProperty]
    public partial bool HasBooleanSpecs { get; set; } = false;

    [ObservableProperty]
    public partial bool HasChoiceSpecs { get; set; } = false;

    [ObservableProperty]
    public partial bool IsInventoryNotificationVisible { get; set; } = false;

    [ObservableProperty]
    public partial string InventoryNotificationMessage { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string InventoryMethod { get; set; } = "Adjust In";

    [ObservableProperty]
    public partial string CurrentTypeName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string CurrentPartId { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CurrentHomeLocationDisplay))]
    public partial string CurrentHomeLocation { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string CurrentQuantityType { get; set; } = "Quantity";

    [ObservableProperty]
    public partial int CurrentLoadCount { get; set; }

    [ObservableProperty]
    public partial string CurrentTotal { get; set; } = "0";

    [ObservableProperty]
    public partial ImageSource? CurrentVisualSource { get; set; }

    /// <summary>
    /// Gets a value indicating whether the part or type carries an image to show in the summary card.
    /// </summary>
    public bool HasCurrentVisual => CurrentVisualSource is not null;

    /// <summary>
    /// Gets the absolute path of the summary image, used when the user opens the full image.
    /// </summary>
    public string? CurrentVisualAbsolutePath { get; private set; }

    /// <summary>
    /// Gets the saved home location, or a plain fallback when the part has none.
    /// </summary>
    public string CurrentHomeLocationDisplay =>
        string.IsNullOrWhiteSpace(CurrentHomeLocation) ? "Not set" : CurrentHomeLocation;

    public bool CanProceedToNextStep =>
        IsBusy is false
        && string.IsNullOrWhiteSpace(Location) is false
        && RequiredSpecsAreSatisfied();

    #endregion

    #region Initialization

    /// <summary>
    /// Refreshes the summary card with the type, part, location, quantity type, and visual of the
    /// non-inventoried part currently being processed, plus the running load totals.
    /// </summary>
    private void RefreshCurrentPartSummary()
    {
        var session = _workflowService.CurrentSession;
        var selectedPart = session.SelectedPart;

        CurrentTypeName = session.SelectedTypeName ?? string.Empty;
        CurrentPartId = selectedPart?.PartId ?? string.Empty;
        CurrentHomeLocation = selectedPart?.HomeLocation ?? string.Empty;
        CurrentQuantityType = string.IsNullOrWhiteSpace(selectedPart?.QuantityType)
            ? "Quantity"
            : selectedPart!.QuantityType;

        var visualPath =
            string.IsNullOrWhiteSpace(selectedPart?.ImagePath)
                ? session.SelectedType?.ImagePath
                : selectedPart.ImagePath;

        CurrentVisualSource = Helper_DunnageImagePaths.CreateImageSource(
            visualPath,
            ThumbnailDecodeWidth
        );
        CurrentVisualAbsolutePath = Helper_DunnageImagePaths.GetDisplayAbsolutePath(visualPath);

        var loadQuantities = session.LoadQuantities;
        CurrentLoadCount = loadQuantities.Count;
        CurrentTotal = loadQuantities.Sum(quantity => quantity)
            .ToString("N0", CultureInfo.CurrentCulture);
    }

    /// <summary>
    /// Load spec inputs for the selected part's type
    /// </summary>
    public async Task LoadSpecsForSelectedPartAsync()
    {
        try
        {
            IsBusy = true;
            GoNextCommand.NotifyCanExecuteChanged();
            StatusMessage = "Loading part details...";

            RefreshCurrentPartSummary();

            await InitializeStepStateAsync();

            var selectedTypeId = _workflowService.CurrentSession.SelectedTypeId;
            if (selectedTypeId <= 0)
            {
                _logger.LogError("No type selected in workflow session", null, "DetailsEntry");
                SpecInputs.Clear();
                return;
            }

            _logger.LogInfo($"Loading specs for type ID: {selectedTypeId}", "DetailsEntry");

            // Fetch custom-field definitions for the selected type (these are the UDC slots).
            var fieldsResult = await _dunnageService.GetCustomFieldsByTypeAsync(selectedTypeId);
            var fields =
                fieldsResult.IsSuccess && fieldsResult.Data != null
                    ? fieldsResult.Data
                    : new List<Model_CustomFieldDefinition>();
            _logger.LogInfo(
                $"Loaded {fields.Count} custom-field definitions for type",
                "DetailsEntry"
            );

            _currentCustomFields = fields.OrderBy(field => field.DisplayOrder).ToList();

            // Choices live in a separate table and are not returned by
            // GetCustomFieldsByTypeAsync. Hydrate them per field so the
            // Choices combobox has its options to display.
            foreach (var field in _currentCustomFields)
            {
                if (
                    string.Equals(
                        field.FieldType,
                        "Choices",
                        StringComparison.OrdinalIgnoreCase
                    )
                    && field.Choices.Count == 0
                )
                {
                    var choicesResult = await _dunnageService.GetCustomFieldChoicesAsync(
                        field.Id
                    );
                    if (choicesResult.IsSuccess && choicesResult.Data != null)
                    {
                        field.Choices = choicesResult.Data
                            .OrderBy(choice => choice.SortOrder)
                            .Select(choice => choice.Choice)
                            .ToList();
                    }
                }
            }

            // Get the selected part's udc values as defaults
            var selectedPart = _workflowService.CurrentSession.SelectedPart;

            var specInputs = new List<Model_SpecInput>();
            var textSpecs = new List<Model_SpecInput>();
            var numberSpecs = new List<Model_SpecInput>();
            var booleanSpecs = new List<Model_SpecInput>();
            var choiceSpecs = new List<Model_SpecInput>();

            foreach (var field in _currentCustomFields)
            {
                var defaultValue = selectedPart?.GetUdcValue(field.DisplayOrder);
                if (defaultValue is null && string.IsNullOrWhiteSpace(field.DefaultValue) is false)
                {
                    defaultValue = field.DefaultValue.Trim();
                }

                var input = Helper_Dunnage_PartSpecs.CreateSpecInput(field, defaultValue);
                input.Value = ResolveInitialSpecValue(
                    input.SpecType,
                    defaultValue,
                    field.DefaultValue,
                    input.Choices
                );

                specInputs.Add(input);

                _logger.LogInfo(
                    $"Processing custom field: {field.FieldName} (slot {field.DisplayOrder}), Type: {input.SpecType}",
                    "DetailsEntry"
                );

                AddInputToCollection(input, textSpecs, numberSpecs, booleanSpecs, choiceSpecs);
            }

            SpecInputs = new ObservableCollection<Model_SpecInput>(specInputs);
            TextSpecs = new ObservableCollection<Model_SpecInput>(textSpecs);
            NumberSpecs = new ObservableCollection<Model_SpecInput>(numberSpecs);
            BooleanSpecs = new ObservableCollection<Model_SpecInput>(booleanSpecs);
            ChoiceSpecs = new ObservableCollection<Model_SpecInput>(choiceSpecs);

            // Update visibility flags
            HasTextSpecs = TextSpecs.Count > 0;
            HasNumberSpecs = NumberSpecs.Count > 0;
            HasBooleanSpecs = BooleanSpecs.Count > 0;
            HasChoiceSpecs = ChoiceSpecs.Count > 0;

            _logger.LogInfo(
                $"Created {SpecInputs.Count} spec input controls (Text: {TextSpecs.Count}, Number: {NumberSpecs.Count}, Boolean: {BooleanSpecs.Count}, Choices: {ChoiceSpecs.Count})",
                "DetailsEntry"
            );

            // Check if part is inventoried
            if (selectedPart != null)
            {
                var isInventoried = await _dunnageService.IsPartInventoriedAsync(
                    selectedPart.PartId
                );
                if (isInventoried)
                {
                    IsInventoryNotificationVisible = true;

                    var inventoryDetails = await _dunnageService.GetInventoryDetailsAsync(
                        selectedPart.PartId
                    );
                    if (
                        inventoryDetails.IsSuccess
                        && inventoryDetails.Data is not null
                        && string.IsNullOrWhiteSpace(inventoryDetails.Data.InventoryMethod) is false
                    )
                    {
                        InventoryMethod = inventoryDetails.Data.InventoryMethod;
                        _workflowService.CurrentSession.InventoryMethod = InventoryMethod;
                    }

                    UpdateInventoryMessage();
                    GoNextCommand.NotifyCanExecuteChanged();
                }
                else
                {
                    _workflowService.CurrentSession.InventoryMethod = "Not Inventoried";
                    InventoryMethod = "Not Inventoried";
                }
            }
        }
        catch (Exception ex)
        {
            await _errorHandler.HandleErrorAsync(
                "Error loading specs",
                Enum_ErrorSeverity.Error,
                ex,
                true
            );
        }
        finally
        {
            IsBusy = false;
            GoNextCommand.NotifyCanExecuteChanged();
        }
    }

    #endregion

    #region Spec Parsing Helpers

    private static object? ResolveInitialSpecValue(
        string normalizedType,
        object? defaultValue,
        string? definitionDefaultValue,
        IReadOnlyCollection<string> choices
    )
    {
        var candidate = defaultValue;
        if (candidate is null && string.IsNullOrWhiteSpace(definitionDefaultValue) is false)
        {
            candidate = definitionDefaultValue.Trim();
        }

        if (normalizedType != "choices")
        {
            return candidate;
        }

        if (choices.Count == 0)
        {
            return candidate;
        }

        var candidateText = candidate?.ToString()?.Trim();
        if (string.IsNullOrWhiteSpace(candidateText))
        {
            // A Choices spec uses its first choice as the default value.
            return choices.FirstOrDefault();
        }

        var matchedChoice = choices.FirstOrDefault(choice =>
            string.Equals(choice?.Trim(), candidateText, StringComparison.OrdinalIgnoreCase)
        );

        return matchedChoice ?? candidateText;
    }

    private static void AddInputToCollection(
        Model_SpecInput input,
        List<Model_SpecInput> textSpecs,
        List<Model_SpecInput> numberSpecs,
        List<Model_SpecInput> booleanSpecs,
        List<Model_SpecInput> choiceSpecs
    )
    {
        switch (input.SpecType)
        {
            case "boolean":
                booleanSpecs.Add(input);
                break;
            case "number":
                numberSpecs.Add(input);
                break;
            case "choices":
                choiceSpecs.Add(input);
                break;
            default:
                textSpecs.Add(input);
                break;
        }
    }

    private static string NormalizeSpecType(string? specType)
    {
        return specType?.Trim().ToLowerInvariant() switch
        {
            "number" => "number",
            "boolean" => "boolean",
            "choices" => "choices",
            _ => "text",
        };
    }

    #endregion

    #region Property Change Handlers

    [RelayCommand]
    private void PoTextBoxLostFocus()
    {
        NormalizePoNumberForWorkflow();
    }

    partial void OnPoNumberChanged(string value)
    {
        // Keep the workflow session in sync so AdvanceToNextStepAsync always
        // reads the value the user has typed, not a stale empty string.
        _workflowService.CurrentSession.PONumber = value;

        if (!string.IsNullOrWhiteSpace(_workflowService.CurrentSession.InventoryMethod))
        {
            InventoryMethod = _workflowService.CurrentSession.InventoryMethod;
        }
        else if (string.IsNullOrWhiteSpace(value))
        {
            InventoryMethod = "Adjust In";
        }
        else
        {
            InventoryMethod = "Receive In";
        }

        UpdateInventoryMessage();
        GoNextCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(CanProceedToNextStep));
    }

    partial void OnLocationChanged(string value)
    {
        _workflowService.CurrentSession.Location = value;
        GoNextCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(CanProceedToNextStep));
    }

    partial void OnSpecInputsChanged(ObservableCollection<Model_SpecInput> value)
    {
        AttachSpecInputHandlers(value);
        GoNextCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(CanProceedToNextStep));
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (string.Equals(e.PropertyName, nameof(IsBusy), StringComparison.Ordinal))
        {
            GoNextCommand.NotifyCanExecuteChanged();
            OnPropertyChanged(nameof(CanProceedToNextStep));
        }
    }

    public async Task<Model_ReceivingValidationResult> ValidateLocationAsync()
    {
        await Task.CompletedTask;

        var locationToValidate = NormalizeLocation(Location);

        if (string.IsNullOrWhiteSpace(locationToValidate))
        {
            return Model_ReceivingValidationResult.Error("Please enter a location.");
        }

        Location = locationToValidate;
        return Model_ReceivingValidationResult.Success();
    }

    public async Task<Model_Dao_Result<List<Model_FuzzySearchResult>>> GetLocationSuggestionsAsync()
    {
        await Task.CompletedTask;
        return Model_Dao_Result_Factory.Success(new List<Model_FuzzySearchResult>());
    }

    private static string NormalizeLocation(string? value)
    {
        return (value ?? string.Empty).Trim().ToUpperInvariant();
    }

    private void UpdateInventoryMessage()
    {
        if (IsInventoryNotificationVisible)
        {
            InventoryNotificationMessage =
                $"This part updates Visual inventory using '{InventoryMethod}'.";
        }
    }

    #endregion

    #region Validation

    private bool ValidateInputs()
    {
        // Check required specs
        foreach (var spec in SpecInputs.Where(s => s.IsRequired))
        {
            if (spec.Value == null || string.IsNullOrWhiteSpace(spec.Value.ToString()))
            {
                StatusMessage = $"Enter a value for {spec.SpecName}.";
                return false;
            }
        }

        return true;
    }

    private bool RequiredSpecsAreSatisfied()
    {
        return SpecInputs
            .Where(static spec => spec.IsRequired)
            .All(static spec =>
                spec.Value is bool booleanValue
                    ? booleanValue
                    : string.IsNullOrWhiteSpace(spec.Value?.ToString()) is false
            );
    }

    private void AttachSpecInputHandlers(ObservableCollection<Model_SpecInput>? specInputs)
    {
        if (specInputs is null)
        {
            return;
        }

        specInputs.CollectionChanged -= OnSpecInputsCollectionChanged;
        specInputs.CollectionChanged += OnSpecInputsCollectionChanged;

        foreach (var specInput in specInputs)
        {
            specInput.PropertyChanged -= OnSpecInputPropertyChanged;
            specInput.PropertyChanged += OnSpecInputPropertyChanged;
        }
    }

    private void OnSpecInputsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.OldItems is not null)
        {
            foreach (Model_SpecInput specInput in e.OldItems)
            {
                specInput.PropertyChanged -= OnSpecInputPropertyChanged;
            }
        }

        if (e.NewItems is not null)
        {
            foreach (Model_SpecInput specInput in e.NewItems)
            {
                specInput.PropertyChanged -= OnSpecInputPropertyChanged;
                specInput.PropertyChanged += OnSpecInputPropertyChanged;
            }
        }

        GoNextCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(CanProceedToNextStep));
    }

    private void OnSpecInputPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (string.Equals(e.PropertyName, nameof(Model_SpecInput.Value), StringComparison.Ordinal))
        {
            GoNextCommand.NotifyCanExecuteChanged();
            OnPropertyChanged(nameof(CanProceedToNextStep));
        }
    }

    #endregion

    #region Navigation Commands

    [RelayCommand]
    private void GoBack()
    {
        _logger.LogInfo("Navigating back to Quantity Entry", "DetailsEntry");
        _workflowService.GoToStep(Enum_DunnageWorkflowStep.QuantityEntry);
    }

    public async Task<Model_WorkflowStepResult> SaveAndAdvanceAsync()
    {
        if (IsBusy)
        {
            return new Model_WorkflowStepResult
            {
                IsSuccess = false,
                ErrorMessage = "Please wait for the current step to finish.",
            };
        }

        try
        {
            IsBusy = true;
            GoNextCommand.NotifyCanExecuteChanged();
            _workflowService.SetNavigationLock(true);
            StatusMessage = "Saving your entry...";

            NormalizePoNumberForWorkflow();

            if (!ValidateInputs())
            {
                return new Model_WorkflowStepResult
                {
                    IsSuccess = false,
                    ErrorMessage = StatusMessage,
                };
            }

            // Set details in workflow session
            _workflowService.CurrentSession.PONumber = PoNumber;
            _workflowService.CurrentSession.Location = Location;

            // Apply each spec input to the session's matching UDC slot.
            foreach (var input in SpecInputs)
            {
                var field = _currentCustomFields.FirstOrDefault(candidate =>
                    string.Equals(
                        candidate.FieldName,
                        input.SpecName,
                        StringComparison.OrdinalIgnoreCase
                    )
                );
                if (field is not null)
                {
                    _workflowService.CurrentSession.SetUdcValue(
                        field.DisplayOrder,
                        input.Value?.ToString()
                    );
                }
            }

            var advanceResult = await _workflowService.AdvanceToNextStepAsync();
            if (!advanceResult.IsSuccess)
            {
                StatusMessage = advanceResult.ErrorMessage;
                return advanceResult;
            }

            if (string.IsNullOrWhiteSpace(advanceResult.WarningMessage) is false)
            {
                StatusMessage = advanceResult.WarningMessage;
                await _errorHandler.HandleErrorAsync(
                    advanceResult.WarningMessage,
                    Enum_ErrorSeverity.Warning
                );
            }

            _logger.LogInfo("Details saved, navigating to Review", "DetailsEntry");
            return advanceResult;
        }
        catch (Exception ex)
        {
            await _errorHandler.HandleErrorAsync(
                "There was a problem saving this entry.",
                Enum_ErrorSeverity.Error,
                ex,
                true
            );

            return new Model_WorkflowStepResult
            {
                IsSuccess = false,
                ErrorMessage = "There was a problem saving this entry.",
            };
        }
        finally
        {
            _workflowService.SetNavigationLock(false);
            IsBusy = false;
            GoNextCommand.NotifyCanExecuteChanged();
        }
    }

    [RelayCommand(CanExecute = nameof(CanProceedToNextStep))]
    private async Task GoNextAsync()
    {
        await SaveAndAdvanceAsync();
    }

    /// <summary>
    /// Shows contextual help for details entry.
    /// </summary>
    [RelayCommand]
    private async Task ShowHelpAsync()
    {
        await _helpService.ShowHelpAsync("Dunnage.DetailsEntry");
    }

    #endregion

    #region Help Content Helpers

    /// <summary>
    /// Gets a tooltip by key from the help service
    /// </summary>
    /// <param name="key"></param>
    public string GetTooltip(string key) => _helpService.GetTooltip(key);

    /// <summary>
    /// Gets a placeholder by key from the help service
    /// </summary>
    /// <param name="key"></param>
    public string GetPlaceholder(string key) => _helpService.GetPlaceholder(key);

    /// <summary>
    /// Gets a tip by key from the help service
    /// </summary>
    /// <param name="key"></param>
    public string GetTip(string key) => _helpService.GetTip(key);

    #endregion

    private async Task InitializeStepStateAsync()
    {
        PoNumber = Helper_DunnagePoNumber.FormatForEntry(_workflowService.CurrentSession.PONumber);

        var currentLocation = _workflowService.CurrentSession.Location?.Trim();
        Location = string.IsNullOrWhiteSpace(currentLocation)
            ? await GetInitialLocationAsync()
            : currentLocation;

        if (!string.IsNullOrWhiteSpace(_workflowService.CurrentSession.InventoryMethod))
        {
            InventoryMethod = _workflowService.CurrentSession.InventoryMethod;
        }
    }

    private async Task<string> GetInitialLocationAsync()
    {
        var selectedPartLocation =
            _workflowService.CurrentSession.SelectedPart?.HomeLocation?.Trim();
        if (!string.IsNullOrWhiteSpace(selectedPartLocation))
        {
            return selectedPartLocation;
        }

        return await GetDefaultLocationAsync();
    }

    private async Task<string> GetDefaultLocationAsync()
    {
        try
        {
            var result = await _settingsCore.GetSettingAsync(
                SettingsCategory,
                DunnageSettingsKeys.UserPreferences.DefaultLocation,
                _sessionManager.CurrentSession?.User?.EmployeeNumber
            );

            if (result.IsSuccess && result.Data is not null)
            {
                var configuredLocation = result.Data.Value?.Trim();
                if (!string.IsNullOrWhiteSpace(configuredLocation))
                {
                    return configuredLocation;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                $"Failed to load default Non-Inventoried Labels location. Falling back to {FallbackDefaultLocation}. Error: {ex.Message}",
                "DetailsEntry"
            );
        }

        return FallbackDefaultLocation;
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

    private void NormalizePoNumberForWorkflow()
    {
        var normalizedPoNumber = Helper_DunnagePoNumber.FormatForEntry(PoNumber);
        if (string.Equals(PoNumber, normalizedPoNumber, StringComparison.Ordinal))
        {
            return;
        }

        PoNumber = normalizedPoNumber;
    }
}
