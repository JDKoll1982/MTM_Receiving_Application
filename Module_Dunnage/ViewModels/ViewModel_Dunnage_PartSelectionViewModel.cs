using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Material.Icons;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Contracts.ViewModels;
using MTM_Receiving_Application.Module_Core.Helpers;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Core.Models.Systems;
using MTM_Receiving_Application.Module_Dunnage.Contracts;
using MTM_Receiving_Application.Module_Dunnage.Enums;
using MTM_Receiving_Application.Module_Dunnage.Helpers;
using MTM_Receiving_Application.Module_Dunnage.Models;
using MTM_Receiving_Application.Module_Dunnage.Settings;
using MTM_Receiving_Application.Module_Shared.ViewModels;

namespace MTM_Receiving_Application.Module_Dunnage.ViewModels;

/// <summary>
/// ViewModel for Dunnage Part Selection with inventory notification
/// </summary>
public partial class ViewModel_Dunnage_PartSelection : ViewModel_Shared_Base, IResettableViewModel
{
    private readonly IService_DunnageWorkflow _workflowService;
    private readonly IService_MySQL_Dunnage _dunnageService;
    private readonly IService_Help _helpService;
    private readonly IService_Dispatcher _dispatcher;
    private readonly IService_UserPrivileges _userPrivileges;
    private readonly IService_UserSessionManager _sessionManager;
    private readonly IService_ViewModelRegistry _viewModelRegistry;
    private readonly IService_DunnageSettings _dunnageSettings;
    private readonly IService_SearchTokenService? _searchTokenService;

    private char SearchTokenDelimiter =>
        _searchTokenService?.Delimiter ?? Helper_SearchTokens.DefaultDelimiter;

    private bool _isRestoringDisplayFormatPreference;
    private bool _persistedImageDisplayPreference = true;
    private string? _pendingWorkflowSelectionPartId;

    public ViewModel_Dunnage_PartSelection(
        IService_DunnageWorkflow workflowService,
        IService_MySQL_Dunnage dunnageService,
        IService_Dispatcher dispatcher,
        IService_Help helpService,
        IService_ViewModelRegistry viewModelRegistry,
        IService_UserPrivileges userPrivileges,
        IService_UserSessionManager sessionManager,
        IService_DunnageSettings dunnageSettings,
        IService_ErrorHandler errorHandler,
        IService_LoggingUtility logger,
        IService_Notification notificationService,
        IService_SearchTokenService? searchTokenService = null
    )
        : base(errorHandler, logger, notificationService)
    {
        _workflowService = workflowService;
        _dunnageService = dunnageService;
        _dispatcher = dispatcher;
        _helpService = helpService;
        _viewModelRegistry = viewModelRegistry;
        _userPrivileges = userPrivileges;
        _sessionManager = sessionManager;
        _dunnageSettings = dunnageSettings;
        _searchTokenService = searchTokenService;

        // Subscribe to workflow step changes to re-initialize when this step is reached
        Activate();
        _viewModelRegistry.Register(this);
        _logger.LogInfo(
            "PartSelection: ViewModel constructed and subscribed to StepChanged",
            "PartSelection"
        );
    }

    public void ResetToDefaults()
    {
        SelectedPart = null;
        AvailableParts = new ObservableCollection<Model_DunnagePart>();
        SelectedTypeName = string.Empty;
        SelectedTypeIcon = "Help";
        SelectedTypeImagePath = null;
        SelectedTypeId = 0;
        SelectedPartSpecSummaries = new ObservableCollection<string>();
        HasSelectedPartSpecs = false;
        IsInventoryNotificationVisible = false;
        InventoryMethod = "Adjust In";
        StatusMessage = string.Empty;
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
        _logger.LogInfo(
            $"PartSelection: Workflow step changed to {_workflowService.CurrentStep}",
            "PartSelection"
        );
        if (_workflowService.CurrentStep == Enum_DunnageWorkflowStep.PartSelection)
        {
            _logger.LogInfo(
                "PartSelection: Step is PartSelection, calling InitializeAsync via dispatcher",
                "PartSelection"
            );
            _dispatcher.TryEnqueue(async () =>
            {
                await InitializeAsync();
            });
        }
    }

    #region Observable Properties

    [ObservableProperty]
    public partial ObservableCollection<Model_DunnagePart> AvailableParts { get; set; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPartSelected))]
    [NotifyPropertyChangedFor(nameof(CanDeleteSelectedPart))]
    public partial Model_DunnagePart? SelectedPart { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DeletePartCommand))]
    [NotifyPropertyChangedFor(nameof(CanDeleteSelectedPart))]
    public partial bool CanManageDefinitions { get; set; }

    [ObservableProperty]
    public partial bool IsInventoryNotificationVisible { get; set; }

    [ObservableProperty]
    public partial string InventoryMethod { get; set; } = "Adjust In";

    [ObservableProperty]
    public partial string SelectedTypeName { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectedTypeIconKind))]
    public partial string SelectedTypeIcon { get; set; } = "Help";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelectedTypeImage))]
    [NotifyPropertyChangedFor(nameof(SelectedTypeImageSource))]
    public partial string? SelectedTypeImagePath { get; set; }

    /// <summary>
    /// Gets the MaterialIconKind for the selected type
    /// </summary>
    public MaterialIconKind SelectedTypeIconKind
    {
        get
        {
            if (
                !string.IsNullOrEmpty(SelectedTypeIcon)
                && Enum.TryParse<MaterialIconKind>(SelectedTypeIcon, true, out var kind)
            )
            {
                return kind;
            }
            return MaterialIconKind.PackageVariantClosed;
        }
    }

    [ObservableProperty]
    public partial int SelectedTypeId { get; set; }

    [ObservableProperty]
    public partial ObservableCollection<string> SelectedPartSpecSummaries { get; set; } = new();

    [ObservableProperty]
    public partial bool HasSelectedPartSpecs { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DisplayFormatToggleTooltip))]
    public partial bool IsImageDisplayPreferred { get; set; }

    /// <summary>
    /// Tooltip for the display-format toggle that describes what clicking it will do.
    /// </summary>
    public string DisplayFormatToggleTooltip =>
        IsImageDisplayPreferred ? "Switch to drop-down list view." : "Switch to image card view.";

    /// <summary>
    /// Helper property for UI binding
    /// </summary>
    public bool IsPartSelected => SelectedPart != null;

    public bool CanDeleteSelectedPart => CanManageDefinitions && IsPartSelected;

    public bool CanChangeSelectedPartType => CanManageDefinitions && IsPartSelected;

    public bool HasSelectedTypeImage => SelectedTypeImageSource is not null;

    public ImageSource? SelectedTypeImageSource =>
        Helper_DunnageImagePaths.CreateImageSource(SelectedTypeImagePath);

    public bool HasSelectedPartVisual => SelectedPartVisualSource is not null;

    public ImageSource? SelectedPartVisualSource =>
        SelectedPart?.ImageSource
        ?? SelectedPart?.DunnageTypeImageSource
        ?? SelectedTypeImageSource;

    /// <summary>
    /// Absolute path of the visual shown in Part Details, used when the user opens the full image.
    /// </summary>
    public string? SelectedPartVisualAbsolutePath =>
        Helper_DunnageImagePaths.GetDisplayAbsolutePath(
            string.IsNullOrWhiteSpace(SelectedPart?.ImagePath)
                ? string.IsNullOrWhiteSpace(SelectedPart?.DunnageTypeImagePath)
                    ? SelectedTypeImagePath
                    : SelectedPart.DunnageTypeImagePath
                : SelectedPart.ImagePath
        );

    /// <summary>
    /// True when the selected part is on the no-label list, so the details panel can say why no label will
    /// be queued for it.
    /// </summary>
    public bool IsSelectedPartNoLabelRequired => SelectedPart?.NeedsNoLabel == true;

    #endregion

    #region Initialization

    /// <summary>
    /// Initialize and load parts for selected type
    /// </summary>
    public async Task InitializeAsync()
    {
        _logger.LogInfo("PartSelection: InitializeAsync called", "PartSelection");
        if (IsBusy)
        {
            _logger.LogInfo(
                "PartSelection: InitializeAsync returning because IsBusy is true",
                "PartSelection"
            );
            return;
        }

        try
        {
            IsBusy = true;
            StatusMessage = "Loading parts...";

            await EnsurePrivilegeStateAsync();
            await LoadDisplayPreferenceAsync();

            // Get selected type from workflow
            SelectedTypeId = _workflowService.CurrentSession.SelectedTypeId;
            SelectedTypeName = _workflowService.CurrentSession.SelectedTypeName ?? string.Empty;
            SelectedTypeIcon = _workflowService.CurrentSession.SelectedType?.Icon ?? "Help";
            SelectedTypeImagePath = _workflowService.CurrentSession.SelectedType?.ImagePath;

            var workflowSelectedPart = _workflowService.CurrentSession.SelectedPart;
            _pendingWorkflowSelectionPartId =
                _workflowService.CurrentSession.IsPartSelectionFromImageSearch
                && string.IsNullOrWhiteSpace(workflowSelectedPart?.PartId) is false
                    ? workflowSelectedPart!.PartId
                    : null;

            _logger.LogInfo(
                $"PartSelection: SelectedTypeId={SelectedTypeId}, SelectedTypeName={SelectedTypeName}, SelectedTypeIcon={SelectedTypeIcon}",
                "PartSelection"
            );

            await LoadPartsAsync();

            RestoreWorkflowSelectedPart(workflowSelectedPart);
            QueueWorkflowSelectionReassert();

            StatusMessage = $"Loaded {AvailableParts.Count} parts for {SelectedTypeName}";
            _logger.LogInfo($"PartSelection: {StatusMessage}", "PartSelection");
        }
        catch (Exception ex)
        {
            _logger.LogError(
                $"PartSelection: Failed to initialize: {ex.Message}",
                ex,
                "PartSelection"
            );
            await _errorHandler.HandleErrorAsync(
                "Failed to initialize part selection",
                Enum_ErrorSeverity.Error,
                ex,
                true
            );
            StatusMessage = "Error loading parts";
        }
        finally
        {
            IsBusy = false;
        }
    }

    #endregion

    #region Display Format Preference

    public async Task HandleDisplayFormatChangedAsync(bool isImageDisplayPreferred)
    {
        if (_isRestoringDisplayFormatPreference)
        {
            return;
        }

        if (IsImageDisplayPreferred != isImageDisplayPreferred)
        {
            _isRestoringDisplayFormatPreference = true;
            IsImageDisplayPreferred = isImageDisplayPreferred;
            _isRestoringDisplayFormatPreference = false;
        }

        if (isImageDisplayPreferred == _persistedImageDisplayPreference)
        {
            return;
        }

        await SetDisplayFormatPreferenceAsync(isImageDisplayPreferred);
    }

    private async Task LoadDisplayPreferenceAsync()
    {
        _isRestoringDisplayFormatPreference = true;

        try
        {
            var savedPreference = await _dunnageSettings.GetBoolAsync(
                DunnageSettingsKeys.UserPreferences.PreferPartImages,
                GetCurrentUserId()
            );

            _persistedImageDisplayPreference = savedPreference;
            IsImageDisplayPreferred = savedPreference;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                $"PartSelection: Failed to load saved display preference. Falling back to image cards. Error: {ex.Message}",
                "PartSelection"
            );

            _persistedImageDisplayPreference = true;
            IsImageDisplayPreferred = true;
        }
        finally
        {
            _isRestoringDisplayFormatPreference = false;
        }
    }

    private async Task SetDisplayFormatPreferenceAsync(bool isImageDisplayPreferred)
    {
        try
        {
            await _dunnageSettings.SaveStringAsync(
                DunnageSettingsKeys.UserPreferences.PreferPartImages,
                isImageDisplayPreferred ? "true" : "false",
                GetCurrentUserId()
            );

            _persistedImageDisplayPreference = isImageDisplayPreferred;
            StatusMessage = isImageDisplayPreferred
                ? "Part selection display set to image cards"
                : "Part selection display set to drop-down";

            _logger.LogInfo(
                $"PartSelection: Display preference saved as {(isImageDisplayPreferred ? "image-cards" : "drop-down")}",
                "PartSelection"
            );
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                $"PartSelection: Failed to save display preference. Error: {ex.Message}",
                "PartSelection"
            );

            _isRestoringDisplayFormatPreference = true;
            IsImageDisplayPreferred = _persistedImageDisplayPreference;
            _isRestoringDisplayFormatPreference = false;

            await _errorHandler.HandleErrorAsync(
                "Failed to save part selection display preference",
                Enum_ErrorSeverity.Warning,
                ex,
                true
            );
        }
    }

    private int? GetCurrentUserId()
    {
        int? employeeNumber = _sessionManager.CurrentSession?.User?.EmployeeNumber;
        return employeeNumber.HasValue && employeeNumber.Value > 0 ? employeeNumber : null;
    }

    #endregion

    #region Load Parts Command

    [RelayCommand]
    private async Task LoadPartsAsync()
    {
        _logger.LogInfo(
            $"PartSelection: LoadPartsAsync called with SelectedTypeId={SelectedTypeId}",
            "PartSelection"
        );
        if (SelectedTypeId == 0)
        {
            _logger.LogInfo(
                "PartSelection: SelectedTypeId is 0, returning from LoadPartsAsync",
                "PartSelection"
            );
            return;
        }

        try
        {
            IsBusy = true;

            _logger.LogInfo(
                $"PartSelection: Calling _dunnageService.GetPartsByTypeAsync({SelectedTypeId})",
                "PartSelection"
            );
            var result = await _dunnageService.GetPartsByTypeAsync(SelectedTypeId);

            if (result.IsSuccess && result.Data != null)
            {
                AvailableParts = new ObservableCollection<Model_DunnagePart>(result.Data);
                await ApplyNoLabelFlagsAsync(AvailableParts);

                _logger.LogInfo(
                    $"PartSelection: Successfully loaded {AvailableParts.Count} parts",
                    "PartSelection"
                );
            }
            else
            {
                _logger.LogWarning(
                    $"PartSelection: Failed to load parts: {result.ErrorMessage}",
                    "PartSelection"
                );
                await _errorHandler.HandleDaoErrorAsync(result, nameof(LoadPartsAsync), true);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(
                $"PartSelection: Error in LoadPartsAsync: {ex.Message}",
                ex,
                "PartSelection"
            );
            await _errorHandler.HandleErrorAsync(
                "Error loading parts",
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

    #endregion

    #region Part Selection

    /// <summary>
    /// Keeps the part's "needs no printed label" choice. A failure is reported but does not fail the save:
    /// the part itself was written, and the flag can be set again from the part screen.
    /// </summary>
    private async Task SaveNoLabelFlagAsync(string partId, bool needsNoLabel)
    {
        try
        {
            var result = await _dunnageService.SetPartNoLabelAsync(partId, needsNoLabel, string.Empty);

            if (!result.IsSuccess)
            {
                _logger.LogWarning(
                    $"PartSelection: the no-label flag for '{partId}' was not saved: {result.ErrorMessage}",
                    "PartSelection"
                );
                await _errorHandler.HandleDaoErrorAsync(result, nameof(SaveNoLabelFlagAsync), true);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                $"PartSelection: saving the no-label flag for '{partId}' failed: {ex.Message}",
                "PartSelection"
            );
        }
    }

    /// <summary>
    /// Marks which loaded parts need no printed label, so the edit screen opens with its checkbox already
    /// set. A list that cannot be read leaves every part needing a label, which is the safe default: a label
    /// that was queued need not have been, but one that was skipped cannot be recovered.
    /// </summary>
    private async Task ApplyNoLabelFlagsAsync(IEnumerable<Model_DunnagePart> parts)
    {
        try
        {
            var result = await _dunnageService.GetNoLabelPartIdsAsync();

            if (!result.IsSuccess || result.Data is null)
            {
                _logger.LogWarning(
                    $"PartSelection: the no-label part list could not be read: {result.ErrorMessage}",
                    "PartSelection"
                );
                return;
            }

            var flagged = result.Data.ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var part in parts)
            {
                part.RequiresLabel = !flagged.Contains(part.PartId?.Trim() ?? string.Empty);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                $"PartSelection: marking the no-label parts failed: {ex.Message}",
                "PartSelection"
            );
        }
    }

    private void RestoreWorkflowSelectedPart(Model_DunnagePart? workflowSelectedPart = null)
    {
        workflowSelectedPart ??= _workflowService.CurrentSession.SelectedPart;
        if (workflowSelectedPart is null)
        {
            SelectedPart = null;
            return;
        }

        var matchingPart = FindMatchingPartForWorkflowSelection(workflowSelectedPart);
        if (matchingPart is null)
        {
            _logger.LogWarning(
                $"PartSelection: Could not restore selected part '{workflowSelectedPart.PartId}' (Id={workflowSelectedPart.Id}, TypeId={workflowSelectedPart.TypeId}). Available parts: {string.Join(", ", AvailableParts.Select(part => part.PartId))}",
                "PartSelection"
            );
        }

        SelectedPart = matchingPart;

        if (matchingPart is not null)
        {
            _workflowService.CurrentSession.SelectedPart = matchingPart;
            _pendingWorkflowSelectionPartId = null;
        }
    }

    private void QueueWorkflowSelectionReassert()
    {
        if (string.IsNullOrWhiteSpace(_pendingWorkflowSelectionPartId))
        {
            return;
        }

        _dispatcher.TryEnqueue(() =>
        {
            _dispatcher.TryEnqueue(() =>
            {
                _ = TryRestorePendingWorkflowPartSelection();
            });
        });
    }

    private bool TryRestorePendingWorkflowPartSelection()
    {
        if (string.IsNullOrWhiteSpace(_pendingWorkflowSelectionPartId))
        {
            return false;
        }

        var pendingMatch = FindMatchingPartForWorkflowSelection(
            new Model_DunnagePart { PartId = _pendingWorkflowSelectionPartId }
        );

        if (pendingMatch is null)
        {
            return false;
        }

        SelectedPart = pendingMatch;
        _workflowService.CurrentSession.SelectedPart = pendingMatch;
        _pendingWorkflowSelectionPartId = null;
        return true;
    }

    private Model_DunnagePart? FindMatchingPartForWorkflowSelection(Model_DunnagePart workflowPart)
    {
        if (AvailableParts.Count == 0)
        {
            return null;
        }

        if (workflowPart.Id > 0)
        {
            var byId = AvailableParts.FirstOrDefault(part => part.Id == workflowPart.Id);
            if (byId is not null)
            {
                return byId;
            }
        }

        var selectedPartKey = NormalizePartSelectionKey(workflowPart.PartId);
        if (string.IsNullOrWhiteSpace(selectedPartKey))
        {
            return null;
        }

        var exactNormalizedMatch = AvailableParts.FirstOrDefault(part =>
            string.Equals(
                NormalizePartSelectionKey(part.PartId),
                selectedPartKey,
                StringComparison.OrdinalIgnoreCase
            )
        );

        if (exactNormalizedMatch is not null)
        {
            return exactNormalizedMatch;
        }

        var relaxedSelectedPartKey = BuildRelaxedPartSelectionKey(workflowPart.PartId);
        if (string.IsNullOrWhiteSpace(relaxedSelectedPartKey))
        {
            return null;
        }

        return AvailableParts.FirstOrDefault(part =>
            string.Equals(
                BuildRelaxedPartSelectionKey(part.PartId),
                relaxedSelectedPartKey,
                StringComparison.OrdinalIgnoreCase
            )
        );
    }

    private static string NormalizePartSelectionKey(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var normalizedWhitespace = string.Join(
            " ",
            value
                .Trim()
                .Split([' ', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
        );

        return normalizedWhitespace.ToUpper(CultureInfo.InvariantCulture);
    }

    private static string BuildRelaxedPartSelectionKey(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var normalized = NormalizePartSelectionKey(value);
        var filteredChars = normalized.Where(static ch => char.IsLetterOrDigit(ch));
        return new string(filteredChars.ToArray());
    }

    partial void OnSelectedPartChanged(Model_DunnagePart? oldValue, Model_DunnagePart? newValue)
    {
        if (newValue != null)
        {
            _logger.LogInfo($"Part selected via ComboBox: {newValue.PartId}", "PartSelection");
            _pendingWorkflowSelectionPartId = null;

            // Update workflow session immediately when part is selected
            _workflowService.CurrentSession.SelectedPart = newValue;
            _logger.LogInfo(
                $"Updated workflow session with selected part: {newValue.PartId}",
                "PartSelection"
            );

            _ = UpdateSelectedPartSpecsAsync(newValue);
            _ = CheckInventoryStatusAsync(newValue);
        }
        else
        {
            if (TryRestorePendingWorkflowPartSelection())
            {
                return;
            }

            _workflowService.CurrentSession.SelectedPart = null;
            IsInventoryNotificationVisible = false;
            ReplaceSelectedPartSpecSummaries(Array.Empty<string>());
            HasSelectedPartSpecs = false;
        }

        // Notify that command can execute state changed
        OnPropertyChanged(nameof(SelectedPartVisualSource));
        OnPropertyChanged(nameof(HasSelectedPartVisual));
        OnPropertyChanged(nameof(IsSelectedPartNoLabelRequired));
        SelectPartCommand.NotifyCanExecuteChanged();
        EditPartCommand.NotifyCanExecuteChanged();
        DeletePartCommand.NotifyCanExecuteChanged();
        ChangePartTypeCommand.NotifyCanExecuteChanged();
    }

    partial void OnCanManageDefinitionsChanged(bool value)
    {
        OnPropertyChanged(nameof(CanDeleteSelectedPart));
        OnPropertyChanged(nameof(CanChangeSelectedPartType));
        DeletePartCommand.NotifyCanExecuteChanged();
        ChangePartTypeCommand.NotifyCanExecuteChanged();
    }

    private async Task CheckInventoryStatusAsync(Model_DunnagePart part)
    {
        try
        {
            var inventoryDetails = await _dunnageService.GetInventoryDetailsAsync(part.PartId);

            if (inventoryDetails.IsSuccess && inventoryDetails.Data is not null)
            {
                IsInventoryNotificationVisible = true;
                InventoryMethod = string.IsNullOrWhiteSpace(inventoryDetails.Data.InventoryMethod)
                    ? "Adjust In"
                    : inventoryDetails.Data.InventoryMethod;
                _workflowService.CurrentSession.InventoryMethod = InventoryMethod;

                _logger.LogInfo(
                    $"Part {part.PartId} is inventoried with method {InventoryMethod}",
                    "PartSelection"
                );
            }
            else
            {
                IsInventoryNotificationVisible = false;
                InventoryMethod = string.Empty;
                _workflowService.CurrentSession.InventoryMethod = string.Empty;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error checking inventory status: {ex.Message}", ex, "PartSelection");
            // Don't show error to user - just hide notification
            IsInventoryNotificationVisible = false;
            InventoryMethod = string.Empty;
            _workflowService.CurrentSession.InventoryMethod = string.Empty;
        }
    }

    private async Task UpdateSelectedPartSpecsAsync(Model_DunnagePart part)
    {
        var udcValues = Helper_Dunnage_PartSpecs.ExtractUdc(part);
        var specSummaries = new List<string>();

        var fieldsResult = await _dunnageService.GetCustomFieldsByTypeAsync(part.TypeId);
        var fields =
            fieldsResult.IsSuccess && fieldsResult.Data != null
                ? fieldsResult.Data
                : new List<Model_CustomFieldDefinition>();

        var labeledPairs = Helper_Dunnage_PartSpecs.BuildLabeledPairs(fields, udcValues);
        if (labeledPairs.Count > 0)
        {
            specSummaries.AddRange(
                labeledPairs.Select(pair => $"{pair.Key}: {pair.Value}")
            );
        }
        else
        {
            // No custom-field labels are available; fall back to the raw slot names.
            for (var slot = 1; slot <= 10; slot++)
            {
                var value = Helper_Dunnage_PartSpecs.GetValueForSlot(udcValues, slot);
                if (string.IsNullOrWhiteSpace(value))
                {
                    continue;
                }

                specSummaries.Add($"UDC{slot}: {value}");
            }
        }

        ReplaceSelectedPartSpecSummaries(specSummaries);
        HasSelectedPartSpecs = SelectedPartSpecSummaries.Count > 0;
    }

    private void ReplaceSelectedPartSpecSummaries(IEnumerable<string> specSummaries)
    {
        SelectedPartSpecSummaries = new ObservableCollection<string>(specSummaries);
    }

    #endregion

    #region Navigation Commands

    [RelayCommand]
    private void GoBack()
    {
        var targetStep = _workflowService.CurrentSession.IsPartSelectionFromImageSearch
            ? Enum_DunnageWorkflowStep.ImagePartSearch
            : Enum_DunnageWorkflowStep.TypeSelection;

        _logger.LogInfo($"Returning to {targetStep}", "PartSelection");
        _workflowService.GoToStep(targetStep);
    }

    [RelayCommand(CanExecute = nameof(IsPartSelected))]
    private async Task SelectPartAsync()
    {
        if (SelectedPart == null || IsBusy)
        {
            return;
        }

        try
        {
            IsBusy = true;

            // Set selected part in workflow
            _workflowService.CurrentSession.SelectedPart = SelectedPart;
            await CheckInventoryStatusAsync(SelectedPart);

            _logger.LogInfo($"Selected part: {SelectedPart.PartId}", "PartSelection");

            // Navigate to quantity entry
            _workflowService.GoToStep(Enum_DunnageWorkflowStep.QuantityEntry);
        }
        catch (Exception ex)
        {
            await _errorHandler.HandleErrorAsync(
                "Error selecting part",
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
    private async Task QuickAddPartAsync()
    {
        try
        {
            _logger.LogInfo(
                $"Quick Add Part requested for type {SelectedTypeName}",
                "PartSelection"
            );

            // Fetch custom-field definitions for the selected type and hydrate
            // their Choice lists so the dialog's Choice comboboxes are populated.
            var fieldsResult = await _dunnageService.GetCustomFieldsByTypeAsync(SelectedTypeId);
            var customFields =
                fieldsResult.IsSuccess && fieldsResult.Data != null
                    ? fieldsResult.Data
                    : new List<Model_CustomFieldDefinition>();
            await HydrateCustomFieldChoicesAsync(customFields);

            var existingPartsResult = await _dunnageService.GetPartsByTypeAsync(SelectedTypeId);
            var existingParts =
                existingPartsResult.IsSuccess && existingPartsResult.Data != null
                    ? existingPartsResult.Data
                    : new List<Model_DunnagePart>();
            var quantityTypesResult = await _dunnageService.GetQuantityTypesAsync();
            var quantityTypes =
                quantityTypesResult.IsSuccess && quantityTypesResult.Data != null
                    ? quantityTypesResult.Data
                    : new List<Model_DunnageQuantityType>();

            Model_DunnagePartDialogDraft? dialogDraft = null;

            while (true)
            {
                var dialog = new Module_Dunnage.Views.View_Dunnage_QuickAddPartDialog(
                    SelectedTypeId,
                    SelectedTypeName,
                    customFields,
                    quantityTypes,
                    dialogDraft
                )
                {
                    XamlRoot = App.MainWindow?.Content?.XamlRoot,
                };

                if (dialog.XamlRoot == null)
                {
                    _logger.LogInfo("Cannot show dialog: XamlRoot is null", "PartSelection");
                    return;
                }

                dialog.PrepareDialogSize();
                await dialog.ShowAsync();

                if (dialog.RequestChooseExistingSpecs)
                {
                    dialogDraft = await SelectExistingSpecsDraftAsync(
                        existingParts,
                        dialog.GetDraft()
                    );
                    continue;
                }

                if (!dialog.WasAccepted)
                {
                    return;
                }

                var partId = dialog.PartId;
                var draft = dialog.GetDraft();

                _logger.LogInfo(
                    $"Adding new part: {partId} for type {SelectedTypeName}",
                    "PartSelection"
                );

                // Create new part model with udc values from the dialog
                var newPart = new Model_DunnagePart
                {
                    PartId = partId,
                    TypeId = SelectedTypeId,
                    ImagePath = dialog.SelectedImagePath,
                    DunnageTypeName = SelectedTypeName,
                    QuantityType = dialog.ResolvedQuantityType,
                    HomeLocation = dialog.HomeLocation,
                    WaitlistItem = dialog.WaitlistItem,
                    WaitlistName = dialog.WaitlistName,
                };
                for (var slot = 1; slot <= 10; slot++)
                {
                    newPart.SetUdcValue(slot, draft.GetUdcValue(slot));
                }

                var insertResult = await _dunnageService.InsertPartWithInventoryAsync(
                    newPart,
                    dialog.SelectedInventoryMethod
                );

                if (insertResult.IsSuccess)
                {
                    _logger.LogInfo($"Successfully added part: {partId}", "PartSelection");

                    await SaveNoLabelFlagAsync(partId, dialog.NoLabelRequired);

                    // Reload parts to show new part
                    await LoadPartsAsync();

                    // Auto-select the new part
                    var addedPart = AvailableParts.FirstOrDefault(p => p.PartId == partId);
                    if (addedPart != null)
                    {
                        SelectedPart = addedPart;
                    }

                    if (dialog.RequestSaveQuantityTypeForFutureUse)
                    {
                        await PromptToSaveCustomQuantityTypeAsync(dialog.ResolvedQuantityType);
                    }

                    StatusMessage = $"Added new part: {partId}";
                }
                else
                {
                    await _errorHandler.HandleDaoErrorAsync(
                        insertResult,
                        nameof(QuickAddPartAsync),
                        true
                    );

                    if (IsDuplicatePartError(insertResult))
                    {
                        dialogDraft = dialog.GetDraft();
                        continue;
                    }
                }

                break;
            }
        }
        catch (Exception ex)
        {
            await _errorHandler.HandleErrorAsync(
                "Error adding new non-inventoried part",
                Enum_ErrorSeverity.Error,
                ex,
                true
            );
        }
    }

    [RelayCommand(CanExecute = nameof(IsPartSelected))]
    private async Task EditPartAsync()
    {
        if (SelectedPart == null || IsBusy)
        {
            return;
        }

        try
        {
            _logger.LogInfo($"Edit Part requested for: {SelectedPart.PartId}", "PartSelection");

            var fieldsResult = await _dunnageService.GetCustomFieldsByTypeAsync(SelectedTypeId);
            var customFields =
                fieldsResult.IsSuccess && fieldsResult.Data != null
                    ? fieldsResult.Data
                    : new List<Model_CustomFieldDefinition>();
            await HydrateCustomFieldChoicesAsync(customFields);

            var existingPartsResult = await _dunnageService.GetPartsByTypeAsync(SelectedTypeId);
            var existingParts =
                existingPartsResult.IsSuccess && existingPartsResult.Data != null
                    ? existingPartsResult.Data
                    : new List<Model_DunnagePart>();
            var quantityTypesResult = await _dunnageService.GetQuantityTypesAsync();
            var quantityTypes =
                quantityTypesResult.IsSuccess && quantityTypesResult.Data != null
                    ? quantityTypesResult.Data
                    : new List<Model_DunnageQuantityType>();

            var inventoryDetailsResult = await _dunnageService.GetInventoryDetailsAsync(
                SelectedPart.PartId
            );
            var currentInventoryMethod =
                inventoryDetailsResult.IsSuccess && inventoryDetailsResult.Data != null
                    ? inventoryDetailsResult.Data.InventoryMethod ?? "Not Inventoried"
                    : "Not Inventoried";
            var currentInventoryNotes =
                inventoryDetailsResult.IsSuccess && inventoryDetailsResult.Data != null
                    ? inventoryDetailsResult.Data.Notes ?? string.Empty
                    : string.Empty;

            Model_DunnagePartDialogDraft? dialogDraft = null;

            while (true)
            {
                var dialog = new Module_Dunnage.Views.View_Dunnage_EditPartDialog(
                    SelectedPart,
                    customFields,
                    quantityTypes,
                    SelectedTypeName,
                    currentInventoryMethod,
                    dialogDraft,
                    CanManageDefinitions
                )
                {
                    XamlRoot = App.MainWindow?.Content?.XamlRoot,
                };

                if (dialog.XamlRoot == null)
                {
                    _logger.LogInfo("Cannot show dialog: XamlRoot is null", "PartSelection");
                    return;
                }

                dialog.PrepareDialogSize();
                await dialog.ShowAsync();

                if (dialog.RequestChooseExistingSpecs)
                {
                    dialogDraft = await SelectExistingSpecsDraftAsync(
                        existingParts,
                        dialog.GetDraft()
                    );
                    continue;
                }

                if (dialog.RequestDelete)
                {
                    await DeletePartInternalAsync(SelectedPart);
                    return;
                }

                if (!dialog.WasAccepted)
                {
                    return;
                }

                var partIdToReselect = SelectedPart.PartId;
                var originalQuantityType = SelectedPart.QuantityType;
                var originalHomeLocation = SelectedPart.HomeLocation;
                var originalImagePath = SelectedPart.ImagePath;
                var updatedPartId = dialog.UpdatedPartId;
                var editDraft = dialog.GetDraft();

                var updatedPart = new Model_DunnagePart
                {
                    Id = SelectedPart.Id,
                    PartId = updatedPartId,
                    TypeId = SelectedPart.TypeId,
                    DunnageTypeName = SelectedTypeName,
                    ImagePath = dialog.SelectedImagePath,
                    QuantityType = dialog.ResolvedQuantityType,
                    HomeLocation = dialog.UpdatedHomeLocation,
                    WaitlistItem = dialog.WaitlistItem,
                    WaitlistName = dialog.WaitlistName,
                };
                for (var slot = 1; slot <= 10; slot++)
                {
                    updatedPart.SetUdcValue(slot, editDraft.GetUdcValue(slot));
                }

                var specValuesChanged = !UdcValuesEqual(
                    Helper_Dunnage_PartSpecs.ExtractUdc(SelectedPart),
                    Helper_Dunnage_PartSpecs.ExtractUdc(updatedPart)
                );
                var savedRowRewriteWarning = BuildSavedRowRewriteWarning(
                    partIdToReselect,
                    updatedPartId,
                    originalQuantityType,
                    dialog.ResolvedQuantityType,
                    specValuesChanged,
                    originalImagePath,
                    dialog.SelectedImagePath,
                    originalHomeLocation,
                    updatedPart.HomeLocation
                );

                if (await ConfirmSavedRowRewriteAsync(savedRowRewriteWarning) is false)
                {
                    return;
                }

                var updateResult = await _dunnageService.UpdatePartWithInventoryAndReferencesAsync(
                    updatedPart,
                    partIdToReselect,
                    dialog.SelectedInventoryMethod,
                    currentInventoryNotes
                );

                if (updateResult.IsSuccess)
                {
                    _logger.LogInfo(
                        $"Successfully updated part: {partIdToReselect} -> {updatedPartId}",
                        "PartSelection"
                    );

                    await SaveNoLabelFlagAsync(updatedPartId, dialog.NoLabelRequired);

                    await LoadPartsAsync();

                    var refreshed = AvailableParts.FirstOrDefault(p => p.PartId == updatedPartId);
                    if (refreshed != null)
                    {
                        SelectedPart = refreshed;
                    }

                    if (dialog.RequestSaveQuantityTypeForFutureUse)
                    {
                        await PromptToSaveCustomQuantityTypeAsync(dialog.ResolvedQuantityType);
                    }

                    StatusMessage = $"Updated part: {updatedPartId}";
                }
                else
                {
                    await _errorHandler.HandleDaoErrorAsync(
                        updateResult,
                        nameof(EditPartAsync),
                        true
                    );

                    if (IsDuplicatePartError(updateResult))
                    {
                        dialogDraft = dialog.GetDraft();
                        continue;
                    }
                }

                break;
            }
        }
        catch (Exception ex)
        {
            await _errorHandler.HandleErrorAsync(
                "Error editing non-inventoried part",
                Enum_ErrorSeverity.Error,
                ex,
                true
            );
        }
    }

    [RelayCommand(CanExecute = nameof(CanChangeSelectedPartType))]
    private async Task ChangePartTypeAsync()
    {
        if (SelectedPart is null || !CanManageDefinitions || IsBusy)
        {
            return;
        }

        try
        {
            IsBusy = true;

            var typesResult = await _dunnageService.GetAllTypesAsync();
            if (!typesResult.IsSuccess || typesResult.Data is null)
            {
                await _errorHandler.HandleDaoErrorAsync(
                    typesResult,
                    nameof(ChangePartTypeAsync),
                    true
                );
                return;
            }

            var availableTypes = typesResult.Data
                .Where(type => type.Id != SelectedPart.TypeId)
                .OrderBy(type => type.TypeName, StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (availableTypes.Count == 0)
            {
                await _errorHandler.HandleErrorAsync(
                    "No other non-inventoried types are available to move this part to.",
                    Enum_ErrorSeverity.Info,
                    null,
                    true
                );
                return;
            }

            var xamlRoot = App.MainWindow?.Content?.XamlRoot;
            if (xamlRoot is null)
            {
                return;
            }

            var currentTypeName = string.IsNullOrWhiteSpace(SelectedPart.DunnageTypeName)
                ? SelectedTypeName
                : SelectedPart.DunnageTypeName;

            var dialog = new Module_Dunnage.Views.View_Dunnage_ChangeTypeDialog(
                SelectedPart,
                currentTypeName,
                availableTypes,
                _dunnageService
            )
            {
                XamlRoot = xamlRoot,
            };

            await dialog.ShowAsync();

            if (dialog.WasAccepted is false || dialog.SelectedTargetTypeId is null)
            {
                return;
            }

            var targetTypeId = dialog.SelectedTargetTypeId.Value;
            var targetType = availableTypes.FirstOrDefault(type => type.Id == targetTypeId);

            var impactResult = await _dunnageService.GetPartDeleteImpactAsync(
                SelectedPart.PartId
            );
            var impact =
                impactResult.IsSuccess && impactResult.Data is not null
                    ? impactResult.Data
                    : new Model_DunnagePartDeleteImpact();

            var message = BuildChangeTypeWarning(
                SelectedPart.PartId,
                currentTypeName,
                targetType?.TypeName ?? "the selected type",
                impact
            );

            if (await ConfirmTypeChangeAsync(message) is false)
            {
                return;
            }

            var changeResult = await _dunnageService.ChangePartTypeAsync(
                SelectedPart,
                targetTypeId,
                dialog.ProvidedValues
            );

            if (changeResult.IsSuccess)
            {
                var targetName = changeResult.Data ?? targetType?.TypeName ?? "the new type";
                _workflowService.CurrentSession.SelectedPart = null;
                SelectedPart = null;
                ReplaceSelectedPartSpecSummaries(Array.Empty<string>());
                HasSelectedPartSpecs = false;
                IsInventoryNotificationVisible = false;
                InventoryMethod = string.Empty;
                await LoadPartsAsync();
                StatusMessage = $"Moved part to type: {targetName}";
                _logger.LogInfo($"Changed part type to {targetName}", "PartSelection");
                return;
            }

            await _errorHandler.HandleDaoErrorAsync(
                changeResult,
                nameof(ChangePartTypeAsync),
                true
            );
        }
        catch (Exception ex)
        {
            await _errorHandler.HandleErrorAsync(
                "Error changing non-inventoried part type",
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

    /// <summary>Builds the type-change confirmation message with affected row counts.</summary>
    private static string BuildChangeTypeWarning(
        string partId,
        string fromType,
        string toType,
        Model_DunnagePartDeleteImpact impact
    )
    {
        var affected = new List<string>();
        if (impact.LabelDataCount > 0)
        {
            affected.Add(
                impact.LabelDataCount == 1
                    ? "1 current label data entry"
                    : $"{impact.LabelDataCount} current label data entries"
            );
        }

        if (impact.HistoryCount > 0)
        {
            affected.Add(
                impact.HistoryCount == 1
                    ? "1 history entry"
                    : $"{impact.HistoryCount} history entries"
            );
        }

        var affectedText = affected.Count == 0
            ? "No saved rows currently reference this part"
            : string.Join(" and ", affected);

        return $"Move '{partId}' from '{fromType}' to '{toType}'?\n\n{affectedText} will be updated to the new type. Existing spec values are carried over to the new type's layout; spec fields the new type does not define are added to it (as optional) so the part keeps them.";
    }

    private async Task<bool> ConfirmTypeChangeAsync(string message)
    {
        var xamlRoot = App.MainWindow?.Content?.XamlRoot;
        if (xamlRoot is null)
        {
            return false;
        }

        var dialog = new ContentDialog
        {
            XamlRoot = xamlRoot,
            Title = "Change Non-Inventoried Type",
            Content = message,
            PrimaryButtonText = "Move Part",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Close,
        };

        MTM_Receiving_Application.Module_Core.Helpers.Helper_UI_ContentDialogTheme.ApplyTheme(
            dialog,
            xamlRoot
        );

        var result = await dialog.ShowAsync();
        return result == ContentDialogResult.Primary;
    }

    [RelayCommand(CanExecute = nameof(CanDeleteSelectedPart))]
    private async Task DeletePartAsync()
    {
        await DeletePartInternalAsync(SelectedPart);
    }

    private static bool IsDuplicatePartError(Model_Dao_Result result)
    {
        return !string.IsNullOrWhiteSpace(result.ErrorMessage)
            && (
                result.ErrorMessage.Contains("already exists", StringComparison.OrdinalIgnoreCase)
                || result.ErrorMessage.Contains(
                    "Duplicate entry",
                    StringComparison.OrdinalIgnoreCase
                )
            );
    }

    /// <summary>
    /// Loads the choice list for each Choices custom field so the Add/Edit Part
    /// dialogs can populate their Choice comboboxes (GetCustomFieldsByTypeAsync
    /// does not hydrate them).
    /// </summary>
    private async Task HydrateCustomFieldChoicesAsync(
        List<Model_CustomFieldDefinition> fields
    )
    {
        foreach (var field in fields)
        {
            if (
                string.Equals(field.FieldType, "Choices", StringComparison.OrdinalIgnoreCase)
                is false
                || field.Choices.Count > 0
            )
            {
                continue;
            }

            var choicesResult = await _dunnageService.GetCustomFieldChoicesAsync(field.Id);
            if (choicesResult.IsSuccess && choicesResult.Data is not null)
            {
                field.Choices = choicesResult.Data
                    .OrderBy(choice => choice.SortOrder)
                    .Select(choice => choice.Choice)
                    .ToList();
            }
        }
    }

    private async Task<bool> ConfirmSavedRowRewriteAsync(string? warningMessage)
    {
        if (string.IsNullOrWhiteSpace(warningMessage))
        {
            return true;
        }

        var xamlRoot = App.MainWindow?.Content?.XamlRoot;
        if (xamlRoot == null)
        {
            return false;
        }

        var dialog = new ContentDialog
        {
            XamlRoot = xamlRoot,
            Title = "Update Saved Non-Inventoried Labels Rows",
            Content = warningMessage,
            PrimaryButtonText = "Continue",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Close,
        };

        MTM_Receiving_Application.Module_Core.Helpers.Helper_UI_ContentDialogTheme.ApplyTheme(
            dialog,
            dialog.XamlRoot
        );

        var result = await dialog.ShowAsync();
        return result == ContentDialogResult.Primary;
    }

    private static bool UdcValuesEqual(string?[] left, string?[] right)
    {
        if (left.Length != right.Length)
        {
            return false;
        }

        for (var index = 0; index < left.Length; index++)
        {
            if (
                string.Equals(
                    left[index] ?? string.Empty,
                    right[index] ?? string.Empty,
                    StringComparison.Ordinal
                ) is false
            )
            {
                return false;
            }
        }

        return true;
    }

    private static string? BuildSavedRowRewriteWarning(
        string originalPartId,
        string updatedPartId,
        string originalQuantityType,
        string updatedQuantityType,
        bool specValuesChanged,
        string? originalImagePath,
        string? updatedImagePath,
        string? originalHomeLocation,
        string? updatedHomeLocation
    )
    {
        var changedValues = new List<string>();

        if (string.Equals(originalPartId, updatedPartId, StringComparison.Ordinal) is false)
        {
            changedValues.Add($"part number from '{originalPartId}' to '{updatedPartId}'");
        }

        if (
            string.Equals(originalQuantityType, updatedQuantityType, StringComparison.Ordinal)
            is false
        )
        {
            changedValues.Add(
                $"quantity type from '{originalQuantityType}' to '{updatedQuantityType}'"
            );
        }

        if (
            specValuesChanged
            || string.Equals(originalImagePath, updatedImagePath, StringComparison.Ordinal) is false
        )
        {
            changedValues.Add("saved spec values");
        }

        var originalLocation = originalHomeLocation?.Trim() ?? string.Empty;
        var updatedLocation = updatedHomeLocation?.Trim() ?? string.Empty;
        if (
            string.Equals(originalLocation, updatedLocation, StringComparison.Ordinal) is false
            && string.IsNullOrWhiteSpace(updatedLocation) is false
        )
        {
            changedValues.Add(
                $"default location from '{originalLocation}' to '{updatedLocation}' (only saved rows still using the old default location)"
            );
        }

        if (changedValues.Count == 0)
        {
            return null;
        }

        return $"This edit will also change all pre-existing Non-Inventoried Labels current label data and history rows that use this saved value. Continue updating the {string.Join(" and ", changedValues)}?";
    }

    /// <summary>Builds the part delete-confirmation warning with affected row counts.</summary>
    internal static string BuildPartDeleteWarning(
        string partId,
        Model_DunnagePartDeleteImpact impact
    )
    {
        var affected = new List<string>();
        if (impact.LabelDataCount > 0)
        {
            affected.Add(
                impact.LabelDataCount == 1
                    ? "1 current label data entry"
                    : $"{impact.LabelDataCount} current label data entries"
            );
        }

        if (impact.HistoryCount > 0)
        {
            affected.Add(
                impact.HistoryCount == 1
                    ? "1 history entry"
                    : $"{impact.HistoryCount} history entries"
            );
        }

        if (impact.InventoryCount > 0)
        {
            affected.Add(
                impact.InventoryCount == 1
                    ? "1 inventory record"
                    : $"{impact.InventoryCount} inventory records"
            );
        }

        var impactSummary = affected.Count == 0
            ? "No label data or history entries currently reference this part."
            : $"This will also permanently delete its {string.Join(", ", affected)}.";

        return $"Are you sure you want to permanently delete '{partId}'? This action cannot be undone.\n\n{impactSummary}\n\nAll existing label data and history entries that contain this part number will be removed as well.";
    }

    /// <summary>
    /// Shows contextual help for part selection.
    /// </summary>
    [RelayCommand]
    private async Task ShowHelpAsync()
    {
        await _helpService.ShowHelpAsync("Dunnage.PartSelection");
    }

    private async Task EnsurePrivilegeStateAsync()
    {
        Model_UserSession? currentSession = _sessionManager.CurrentSession;
        int? employeeNumber = currentSession?.User?.EmployeeNumber;

        if (
            employeeNumber.HasValue
            && employeeNumber.Value > 0
            && (!_userPrivileges.IsInitialized || _userPrivileges.CurrentUserId != employeeNumber)
        )
        {
            var initializeResult = await _userPrivileges.InitializeAsync(employeeNumber.Value);
            if (!initializeResult.IsSuccess)
            {
                _logger.LogWarning(
                    $"PartSelection: Failed to initialize privileges: {initializeResult.ErrorMessage}",
                    "PartSelection"
                );
                CanManageDefinitions = false;
                return;
            }
        }

        CanManageDefinitions = _userPrivileges.HasAnyRole("Admin", "Developer");
    }

    private async Task DeletePartInternalAsync(Model_DunnagePart? part)
    {
        if (part is null || !CanManageDefinitions || IsBusy)
        {
            return;
        }

        try
        {
            // Fetch the rows this cascade delete will remove so the warning can
            // show exact counts.
            var impactResult = await _dunnageService.GetPartDeleteImpactAsync(part.PartId);
            var impact =
                impactResult.IsSuccess && impactResult.Data is not null
                    ? impactResult.Data
                    : new Model_DunnagePartDeleteImpact();

            var dialog = new Microsoft.UI.Xaml.Controls.ContentDialog
            {
                XamlRoot = App.MainWindow?.Content?.XamlRoot,
                Title = "Delete Non-Inventoried Part",
                Content = BuildPartDeleteWarning(part.PartId, impact),
                PrimaryButtonText = "Delete",
                CloseButtonText = "Cancel",
                DefaultButton = Microsoft.UI.Xaml.Controls.ContentDialogButton.Close,
            };

            MTM_Receiving_Application.Module_Core.Helpers.Helper_UI_ContentDialogTheme.ApplyTheme(
                dialog,
                dialog.XamlRoot
            );

            var result = await dialog.ShowAsync();
            if (result != Microsoft.UI.Xaml.Controls.ContentDialogResult.Primary)
            {
                return;
            }

            IsBusy = true;

            var deleteResult = await _dunnageService.DeletePartAsync(part.PartId);
            if (deleteResult.IsSuccess)
            {
                _workflowService.CurrentSession.SelectedPart = null;
                SelectedPart = null;
                ReplaceSelectedPartSpecSummaries(Array.Empty<string>());
                HasSelectedPartSpecs = false;
                IsInventoryNotificationVisible = false;
                InventoryMethod = string.Empty;
                await LoadPartsAsync();
                StatusMessage = $"Deleted part: {part.PartId}";
                _logger.LogInfo($"Deleted part: {part.PartId}", "PartSelection");
                return;
            }

            await _errorHandler.HandleDaoErrorAsync(deleteResult, nameof(DeletePartAsync), true);
        }
        catch (Exception ex)
        {
            await _errorHandler.HandleErrorAsync(
                "Error deleting non-inventoried part",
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

    private async Task<Model_DunnagePartDialogDraft> SelectExistingSpecsDraftAsync(
        List<Model_DunnagePart> existingParts,
        Model_DunnagePartDialogDraft currentDraft
    )
    {
        var templateOptions = existingParts
            .Select(CreateSpecTemplateOption)
            .Where(option =>
                option.HasAnyUdcValue || !string.IsNullOrWhiteSpace(option.Notes)
            )
            .OrderBy(option => option.PartId)
            .ToList();

        if (templateOptions.Count == 0)
        {
            await _errorHandler.HandleErrorAsync(
                "No saved specs were found for this non-inventoried type.",
                Enum_ErrorSeverity.Info,
                null,
                true
            );
            return currentDraft;
        }

        var dialog = new Module_Dunnage.Views.View_Dunnage_SelectExistingSpecsDialog(
            templateOptions,
            SearchTokenDelimiter
        )
        {
            XamlRoot = App.MainWindow?.Content?.XamlRoot,
        };

        if (dialog.XamlRoot == null)
        {
            return currentDraft;
        }

        var result = await dialog.ShowAsync();
        if (
            result != Microsoft.UI.Xaml.Controls.ContentDialogResult.Primary
            || dialog.SelectedTemplate is null
        )
        {
            return currentDraft;
        }

        var nextDraft = currentDraft.Clone();
        for (var slot = 1; slot <= 10; slot++)
        {
            nextDraft.SetUdcValue(slot, dialog.SelectedTemplate.GetUdcValue(slot));
        }

        nextDraft.Notes = dialog.SelectedTemplate.Notes;
        nextDraft.QuantityType = dialog.SelectedTemplate.QuantityType;

        if (string.IsNullOrWhiteSpace(nextDraft.PartId))
        {
            nextDraft.PartId = Helper_Dunnage_PartIdSuggestion.BuildSuggestedPartId(
                SelectedTypeName,
                GetDraftLabeledValues(nextDraft)
            );
        }

        return nextDraft;
    }

    private static List<KeyValuePair<string, string?>> GetDraftLabeledValues(
        Model_DunnagePartDialogDraft draft
    )
    {
        var values = new List<KeyValuePair<string, string?>>();
        for (var slot = 1; slot <= 10; slot++)
        {
            var value = draft.GetUdcValue(slot);
            if (string.IsNullOrWhiteSpace(value))
            {
                continue;
            }

            values.Add(new KeyValuePair<string, string?>($"UDC{slot}", value));
        }

        return values;
    }

    private static Model_DunnageSpecTemplateOption CreateSpecTemplateOption(Model_DunnagePart part)
    {
        var udcValues = Helper_Dunnage_PartSpecs.ExtractUdc(part);
        var option = new Model_DunnageSpecTemplateOption
        {
            PartId = part.PartId,
            HomeLocation = part.HomeLocation ?? string.Empty,
            QuantityType = part.QuantityType,
        };
        for (var slot = 1; slot <= 10; slot++)
        {
            option.SetUdcValue(slot, Helper_Dunnage_PartSpecs.GetValueForSlot(udcValues, slot));
        }

        option.SpecSummary = BuildSpecSummary(option);
        return option;
    }

    private static string BuildSpecSummary(Model_DunnageSpecTemplateOption option)
    {
        var pairs = new List<string>();
        for (var slot = 1; slot <= 10; slot++)
        {
            var value = option.GetUdcValue(slot);
            if (string.IsNullOrWhiteSpace(value))
            {
                continue;
            }

            pairs.Add($"UDC{slot}: {value}");
        }

        return pairs.Count == 0 ? "No saved spec values" : string.Join(" | ", pairs);
    }

    private async Task PromptToSaveCustomQuantityTypeAsync(string quantityType)
    {
        if (string.IsNullOrWhiteSpace(quantityType))
        {
            return;
        }

        var xamlRoot = App.MainWindow?.Content?.XamlRoot;
        if (xamlRoot is null)
        {
            return;
        }

        var dialog = new Microsoft.UI.Xaml.Controls.ContentDialog
        {
            Title = "Save Quantity Type",
            Content = $"Would you like to save '{quantityType}' for future use?",
            PrimaryButtonText = "Save",
            CloseButtonText = "Not Now",
            DefaultButton = Microsoft.UI.Xaml.Controls.ContentDialogButton.Primary,
            XamlRoot = xamlRoot,
        };

        MTM_Receiving_Application.Module_Core.Helpers.Helper_UI_ContentDialogTheme.ApplyTheme(
            dialog,
            xamlRoot
        );

        if (await dialog.ShowAsync() != Microsoft.UI.Xaml.Controls.ContentDialogResult.Primary)
        {
            return;
        }

        // Run the save operation in the background so a slow DB call does not block the UI thread.
        _ = Task.Run(async () =>
        {
            try
            {
                var saveResult = await _dunnageService.SaveQuantityTypeIfMissingAsync(quantityType).ConfigureAwait(false);

                if (!saveResult.IsSuccess)
                {
                    var dispatcher = App.MainWindow?.DispatcherQueue;
                    if (dispatcher != null)
                    {
                        // Enqueue a synchronous delegate that starts the async handler and attaches a continuation
                        dispatcher.TryEnqueue(() =>
                        {
                            _ = _errorHandler.HandleDaoErrorAsync(
                                    saveResult,
                                    nameof(PromptToSaveCustomQuantityTypeAsync),
                                    true
                                )
                                .ContinueWith(t =>
                                {
                                    if (t.Exception != null)
                                    {
                                        // Log the exception to avoid unobserved exceptions
                                        _ = _logger.LogErrorAsync($"Error in HandleDaoErrorAsync continuation: {t.Exception.Message}")
                                            .ContinueWith(_ => { }, TaskScheduler.Default);
                                    }
                                }, TaskScheduler.Default);
                        });
                    }
                    else
                    {
                        // Fallback: handle without UI dialog, but catch/log any exceptions
                        try
                        {
                            await _errorHandler.HandleDaoErrorAsync(
                                saveResult,
                                nameof(PromptToSaveCustomQuantityTypeAsync),
                                false
                            ).ConfigureAwait(false);
                        }
                        catch (Exception ex)
                        {
                            await _logger.LogErrorAsync($"Fallback HandleDaoErrorAsync failed: {ex.Message}").ConfigureAwait(false);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // Ensure any unexpected exception from the background task is logged to avoid unobserved exceptions crashing the process
                try
                {
                    await _logger.LogErrorAsync($"Unexpected error saving quantity type '{quantityType}': {ex.Message}").ConfigureAwait(false);
                }
                catch
                {
                    // Swallow - logging failure shouldn't rethrow
                }
            }
        });
    }

    #endregion
}
