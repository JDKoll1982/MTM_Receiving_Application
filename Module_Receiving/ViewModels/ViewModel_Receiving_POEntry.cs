using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Contracts.ViewModels;
using MTM_Receiving_Application.Module_Core.Dialogs;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Settings;
using MTM_Receiving_Application.Module_Shared.Models.Lookup;
using MTM_Receiving_Application.Module_Shared.ViewModels;

namespace MTM_Receiving_Application.Module_Receiving.ViewModels;
public partial class ViewModel_Receiving_POEntry : ViewModel_Shared_Base, IResettableViewModel
{
    private readonly IService_InforVisual _inforVisualService;
    private readonly IService_ReceivingWorkflow _workflowService;
    private readonly IService_Help _helpService;
    private readonly IService_QualityHoldWarning _qualityHoldWarning;
    private readonly IService_InforVisualMockDataCatalog _mockDataCatalog;
    private readonly IService_ViewModelRegistry _viewModelRegistry;
    private readonly IService_Window _windowService;
    private readonly IService_AppSettings _appSettings;
    private readonly IService_ReceivingSettings _receivingSettings;
    private DateTime? _currentPoHeaderPromiseDate;
    private bool _isClearingRestrictedSelection;
    private string? _lastLoadedPoNumber;
    private Task<bool>? _pendingQualityHoldCheck;

    // Bumped by every new lookup and by a change to the typed input or the flow mode, so a result
    // that arrives after the operator moved on is discarded before it applies a part or advances the
    // workflow (FR-024).
    private int _lookupVersion;
    private bool _isApplyingLookupResult;
    private static readonly Regex s_canonicalPoNumberPattern = new(
        @"^(?:PO-)?(?<digits>\d{1,6})(?<suffix>[Bb]?)$",
        RegexOptions.IgnoreCase
    );

    [ObservableProperty]
    public partial string PoNumber { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string PartID { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsLoading { get; set; }

    [ObservableProperty]
    public partial bool IsNonPOItem { get; set; }

    [ObservableProperty]
    public partial bool IsLoadPOEnabled { get; set; } = false;

    [ObservableProperty]
    public partial string PoValidationMessage { get; set; } = string.Empty;

    [ObservableProperty]
    public partial ObservableCollection<Model_InforVisualPart> Parts { get; set; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelectedPart))]
    public partial Model_InforVisualPart? SelectedPart { get; set; }

    [ObservableProperty]
    public partial string PackageType { get; set; } = "Skids"; // Default package type

    [ObservableProperty]
    public partial string PoStatus { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string PoStatusDescription { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsPOClosed { get; set; } = false;

    // UI Text Properties (Loaded from Settings)
    [ObservableProperty]
    public partial string PoNumberHeaderText { get; set; } = "Purchase Order Number";

    [ObservableProperty]
    public partial string PoStatusLabelText { get; set; } = "Status:";

    [ObservableProperty]
    public partial string LoadPoButtonText { get; set; } = "Load PO";

    [ObservableProperty]
    public partial string SwitchToNonPoButtonText { get; set; } = "Switch to Non-PO";

    [ObservableProperty]
    public partial string PartIdentifierHeaderText { get; set; } = "Part Identifier";

    [ObservableProperty]
    public partial string PackageTypeAutoHeaderText { get; set; } = "Package Type (Auto-detected)";

    [ObservableProperty]
    public partial string LookupPartButtonText { get; set; } = "Look Up Part";

    [ObservableProperty]
    public partial string SwitchToPoButtonText { get; set; } = "Switch to PO Entry";

    // Accessibility Properties
    [ObservableProperty]
    public partial string PoNumberAccessibilityName { get; set; } = "Purchase Order Number";

    [ObservableProperty]
    public partial string LoadPoAccessibilityName { get; set; } = "Load Purchase Order";

    [ObservableProperty]
    public partial string PartIdAccessibilityName { get; set; } = "Part Identifier";

    [ObservableProperty]
    public partial string LookupPartAccessibilityName { get; set; } = "Look Up Part";

    /// <summary>
    /// Gets a value indicating whether a part is currently selected for guided PO entry.
    /// </summary>
    public bool HasSelectedPart => SelectedPart is not null;

    /// <summary>
    /// Raised when the view should return focus to the PO number field, for example after a rejected PO.
    /// </summary>
    public event EventHandler? PoFieldRefocusRequested;

    public ViewModel_Receiving_POEntry(
        IService_InforVisual inforVisualService,
        IService_ReceivingWorkflow workflowService,
        IService_ErrorHandler errorHandler,
        IService_LoggingUtility logger,
        IService_Help helpService,
        IService_QualityHoldWarning qualityHoldWarning,
        IService_InforVisualMockDataCatalog mockDataCatalog,
        IService_ViewModelRegistry viewModelRegistry,
        IService_Window windowService,
        IService_AppSettings appSettings,
        IService_ReceivingSettings receivingSettings,
        IService_Notification notificationService
    )
        : base(errorHandler, logger, notificationService)
    {
        _inforVisualService = inforVisualService;
        _workflowService = workflowService;
        _helpService = helpService;
        _qualityHoldWarning = qualityHoldWarning;
        _mockDataCatalog = mockDataCatalog;
        _viewModelRegistry = viewModelRegistry;
        _windowService = windowService;
        _appSettings = appSettings;
        _receivingSettings = receivingSettings;

        _viewModelRegistry.Register(this);

        // Load UI text from settings
        _ = LoadUITextAsync();

        // Auto-fill PO number if using mock data
        _ = InitializeAsync();
    }

    private async Task LoadUITextAsync()
    {
        try
        {
            PoNumberHeaderText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.PoEntryPurchaseOrderNumber
            );
            PoStatusLabelText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.PoEntryStatusLabel
            );
            LoadPoButtonText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.PoEntryLoadPo
            );
            SwitchToNonPoButtonText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.PoEntrySwitchToNonPo
            );
            PartIdentifierHeaderText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.PoEntryPartIdentifier
            );
            PackageTypeAutoHeaderText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.PoEntryPackageTypeAuto
            );
            LookupPartButtonText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.PoEntryLookupPart
            );
            SwitchToPoButtonText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.PoEntrySwitchToPo
            );

            PoNumberAccessibilityName = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.Accessibility.PoEntryPONumber
            );
            LoadPoAccessibilityName = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.Accessibility.PoEntryLoadPo
            );
            PartIdAccessibilityName = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.Accessibility.PoEntryPartId
            );
            LookupPartAccessibilityName = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.Accessibility.PoEntryLookupPart
            );

            _logger.LogInfo("PO Entry UI text loaded from settings successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error loading PO Entry UI text from settings: {ex.Message}", ex);
        }
    }

    public void ResetToDefaults()
    {
        _lookupVersion++;
        PoNumber = string.Empty;
        PartID = string.Empty;
        IsNonPOItem = false;
        IsLoadPOEnabled = false;
        PoValidationMessage = string.Empty;
        ReplaceParts(Array.Empty<Model_InforVisualPart>(), clearSelection: true);
        PackageType = "Skids";
        PoStatus = string.Empty;
        _currentPoHeaderPromiseDate = null;
        _workflowService.CurrentPODueDate = null;
        _lastLoadedPoNumber = null;
    }

    [RelayCommand]
    private void PoTextBoxLostFocus()
    {
        if (string.IsNullOrWhiteSpace(PoNumber))
        {
            return;
        }

        if (TryNormalizePoNumber(PoNumber, out var normalizedPoNumber, out _))
        {
            PoNumber = normalizedPoNumber;
            return;
        }

        PoNumber = PoNumber.Trim().ToUpperInvariant();
    }

    [RelayCommand]
    private async Task LoadPOAsync()
    {
        if (_workflowService.CurrentStep != Enum_ReceivingWorkflowStep.POEntry || IsLoading)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(PoNumber))
        {
            await _errorHandler.HandleErrorAsync(
                await _receivingSettings.GetStringAsync(
                    ReceivingSettingsKeys.Messages.ErrorPoRequired
                ),
                Enum_ErrorSeverity.Warning
            );
            return;
        }

        _lastLoadedPoNumber = PoNumber.Trim();
        IsLoading = true;
        try
        {
            var result = await _inforVisualService.GetPOUniquePartsWithOnHandAsync(PoNumber);
            if (result.IsSuccess && result.Data != null)
            {
                var parts = result.Data.Parts.ToList();

                if (parts.Count == 0)
                {
                    await RejectPoWithoutPartsAsync();
                    return;
                }

                // Set PO status in ViewModel
                PoStatus = result.Data.Status;
                PoStatusDescription = result.Data.StatusDescription;
                IsPOClosed = result.Data.IsClosed;

                // Set PO header data in Workflow Service for XLSX export
                _workflowService.CurrentPOVendor = result.Data.Vendor;
                _workflowService.CurrentPOStatus = result.Data.Status;
                _currentPoHeaderPromiseDate = result.Data.HeaderPromiseDate;
                _workflowService.CurrentPODueDate = _currentPoHeaderPromiseDate;

                ReplaceParts(parts, clearSelection: true);

                // One part number is no choice at all, so select it and step past the part page.
                // Several PO lines for the same part still count as one part.
                var distinctPartCount = parts
                    .Select(part => part.PartID?.Trim() ?? string.Empty)
                    .Where(partId => partId.Length > 0)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Count();

                if (distinctPartCount == 1)
                {
                    var onlyPart = parts.First(part =>
                        !string.IsNullOrWhiteSpace(part.PartID)
                    );
                    await AutoSelectSinglePartAndAdvanceAsync(onlyPart);
                    return;
                }

                // The parts list has its own page now, so a successful load moves straight there
                // instead of leaving the clerk on a page with nothing left to do.
                var msg = await _receivingSettings.FormatAsync(
                    ReceivingSettingsKeys.Messages.InfoPoLoadedWithParts,
                    PoNumber,
                    (object)Parts.Count
                );
                _workflowService.RaiseStatusMessage(msg);
                await _workflowService.AdvanceToNextStepAsync();
            }
            else
            {
                var errorMessage = !string.IsNullOrWhiteSpace(result.ErrorMessage)
                    ? result.ErrorMessage
                    : await _receivingSettings.GetStringAsync(
                        ReceivingSettingsKeys.Messages.ErrorPoNotFound
                    );
                await _errorHandler.HandleErrorAsync(errorMessage, Enum_ErrorSeverity.Error);
                ReplaceParts(Array.Empty<Model_InforVisualPart>(), clearSelection: true);
                _currentPoHeaderPromiseDate = null;
                _workflowService.CurrentPODueDate = null;
                _workflowService.CurrentLocation = string.Empty;
            }
        }
        finally
        {
            IsLoading = false;
        }
    }

    /// <summary>
    /// Loads the current PO number automatically when the operator leaves the PO field or presses Enter.
    /// </summary>
    public async Task TryAutoLoadPoAsync()
    {
        if (IsLoading || string.IsNullOrWhiteSpace(PoNumber) || !IsLoadPOEnabled)
        {
            return;
        }

        if (
            string.Equals(
                PoNumber.Trim(),
                _lastLoadedPoNumber,
                StringComparison.OrdinalIgnoreCase
            )
        )
        {
            return;
        }

        await LoadPOAsync();
    }

    /// <summary>
    /// Rejects a PO that has no part numbers, clears the field, and asks the view to refocus it.
    /// </summary>
    private async Task RejectPoWithoutPartsAsync()
    {
        var message = await _receivingSettings.FormatAsync(
            ReceivingSettingsKeys.Messages.ErrorPoHasNoParts,
            PoNumber
        );

        ShowStatus(message, InfoBarSeverity.Warning);

        ReplaceParts(Array.Empty<Model_InforVisualPart>(), clearSelection: true);
        _lastLoadedPoNumber = null;
        PoNumber = string.Empty;
        PartID = string.Empty;
        PoStatus = string.Empty;
        PoStatusDescription = string.Empty;
        IsPOClosed = false;
        PoValidationMessage = string.Empty;
        _currentPoHeaderPromiseDate = null;
        _workflowService.CurrentPODueDate = null;
        _workflowService.CurrentLocation = string.Empty;
        _workflowService.CurrentPOVendor = string.Empty;
        _workflowService.CurrentPOStatus = string.Empty;

        PoFieldRefocusRequested?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Selects the only part on the PO, notifies the operator, and moves straight to the load step.
    /// </summary>
    private async Task AutoSelectSinglePartAndAdvanceAsync(Model_InforVisualPart onlyPart)
    {
        SelectedPart = onlyPart;

        if (!await IsSelectedPartUsableAsync())
        {
            return;
        }

        var message = await _receivingSettings.FormatAsync(
            ReceivingSettingsKeys.Messages.InfoPoSinglePartAutoSelected,
            onlyPart.PartID
        );
        ShowStatus(message, InfoBarSeverity.Informational);

        _workflowService.SkipPartSelection();
    }

    /// <summary>
    /// Waits for the quality-hold conversation that choosing a part may have started, and reports
    /// whether the part survived it.
    /// </summary>
    /// <remarks>
    /// A part that needs a quality hold and is not acknowledged is cleared here rather than left
    /// chosen, so anything that acts on the selection - the chosen part itself, or the part page
    /// moving on after a double-click - has to ask this first.
    /// </remarks>
    /// <returns>True when a part is still chosen and nothing is blocking it.</returns>
    public async Task<bool> IsSelectedPartUsableAsync()
    {
        var pendingCheck = _pendingQualityHoldCheck;
        var isUsable = pendingCheck is null || await pendingCheck;

        return isUsable && SelectedPart is not null;
    }

    [RelayCommand]
    private void ToggleNonPO()
    {
        IsNonPOItem = !IsNonPOItem;
        ReplaceParts(Array.Empty<Model_InforVisualPart>(), clearSelection: true);
        PoNumber = string.Empty;
        PartID = string.Empty;
        _workflowService.IsNonPOItem = IsNonPOItem;
        _currentPoHeaderPromiseDate = null;
        _workflowService.CurrentPODueDate = null;
        _workflowService.CurrentLocation = string.Empty;

        if (IsNonPOItem)
        {
            _ = TryAutoFillPartAsync();
        }
    }

    [RelayCommand]
    private Task LookupPartAsync() => LookupPartAsync(advanceWhenFound: true);

    /// <summary>
    /// Looks the typed part up and applies it to the line.
    /// </summary>
    /// <param name="advanceWhenFound">
    /// True only for the explicit Lookup Part click. A non-PO line has no part page to choose
    /// from, so a found part is used straight away and the walk moves on; leaving the field on
    /// its own must never push the clerk off the page mid-entry.
    /// </param>
    private async Task LookupPartAsync(bool advanceWhenFound)
    {
        if (string.IsNullOrWhiteSpace(PartID))
        {
            await _errorHandler.HandleErrorAsync(
                await _receivingSettings.GetStringAsync(
                    ReceivingSettingsKeys.Messages.ErrorPartIdRequired
                ),
                Enum_ErrorSeverity.Warning
            );
            return;
        }

        var version = ++_lookupVersion;
        var searchTerm = PartID.Trim();
        var searchedAsNonPo = IsNonPOItem;
        var startingStep = _workflowService.CurrentStep;

        IsLoading = true;
        try
        {
            var result = await _inforVisualService.GetPartByIDAsync(searchTerm);
            if (IsLookupStale(version, startingStep, searchTerm, searchedAsNonPo))
            {
                return;
            }

            if (result.IsSuccess && result.Data != null)
            {
                await ApplyFoundPartAsync(
                    result.Data,
                    advanceWhenFound,
                    version,
                    startingStep,
                    searchedAsNonPo
                );
                return;
            }

            if (!searchedAsNonPo)
            {
                await ReportPartNotFoundAsync(result.ErrorMessage);
                return;
            }

            var fuzzyResults = await _inforVisualService.FuzzySearchPartsAsync(searchTerm);
            if (IsLookupStale(version, startingStep, searchTerm, searchedAsNonPo))
            {
                return;
            }

            if (!fuzzyResults.IsSuccess)
            {
                await ReportPartNotFoundAsync(fuzzyResults.ErrorMessage);
                return;
            }

            if (fuzzyResults.Data is null || fuzzyResults.Data.Count == 0)
            {
                await ReportPartNotFoundAsync(result.ErrorMessage);
                return;
            }

            var selectedResult = await ShowPartFuzzyPickerAsync(searchTerm, fuzzyResults.Data);
            if (
                selectedResult is null
                || IsLookupStale(version, startingStep, searchTerm, searchedAsNonPo)
            )
            {
                return;
            }

            var selectedPartResult = await _inforVisualService.GetPartByIDAsync(
                selectedResult.Key.Trim()
            );
            if (IsLookupStale(version, startingStep, searchTerm, searchedAsNonPo))
            {
                return;
            }

            if (!selectedPartResult.IsSuccess || selectedPartResult.Data is null)
            {
                await ReportPartNotFoundAsync(selectedPartResult.ErrorMessage);
                return;
            }

            await ApplyFoundPartAsync(
                selectedPartResult.Data,
                advanceWhenFound,
                version,
                startingStep,
                searchedAsNonPo
            );
        }
        finally
        {
            if (version == _lookupVersion)
            {
                IsLoading = false;
            }
        }
    }

    private async Task ReportPartNotFoundAsync(string? detail)
    {
        var fallbackMessage = await _receivingSettings.GetStringAsync(
            ReceivingSettingsKeys.Messages.ErrorPartNotFound
        );
        await _errorHandler.HandleErrorAsync(
            string.IsNullOrWhiteSpace(detail) ? fallbackMessage : detail,
            Enum_ErrorSeverity.Error
        );
        ReplaceParts(Array.Empty<Model_InforVisualPart>(), clearSelection: true);
        _workflowService.CurrentLocation = string.Empty;
    }

    /// <summary>
    /// True when the lookup that started with these inputs can no longer apply, because the typed
    /// input, the flow mode, the step or the request itself changed since (FR-024).
    /// </summary>
    private bool IsLookupStale(
        int version,
        Enum_ReceivingWorkflowStep startingStep,
        string searchTerm,
        bool searchedAsNonPo
    ) =>
        HasLookupContextChanged(version, startingStep, searchedAsNonPo)
        || !string.Equals(PartID?.Trim(), searchTerm, StringComparison.Ordinal);

    /// <summary>
    /// True once the lookup's own context changed, so a result must not be applied nor advance
    /// the workflow (FR-024).
    /// </summary>
    private bool HasLookupContextChanged(
        int version,
        Enum_ReceivingWorkflowStep startingStep,
        bool searchedAsNonPo
    ) =>
        version != _lookupVersion
        || _workflowService.CurrentStep != startingStep
        || IsNonPOItem != searchedAsNonPo;

    [RelayCommand]
    private async Task PartTextBoxLostFocusAsync()
    {
        if (!IsNonPOItem || IsLoading || string.IsNullOrWhiteSpace(PartID))
        {
            return;
        }

        var currentPartId = PartID.Trim();
        if (
            SelectedPart is not null
            && string.Equals(
                SelectedPart.PartID?.Trim(),
                currentPartId,
                StringComparison.OrdinalIgnoreCase
            )
        )
        {
            return;
        }

        await LookupPartAsync(advanceWhenFound: false);
    }

    /// <summary>
    /// Applies a found part to the current line and, on a non-PO line whose lookup the operator
    /// asked for explicitly, steps straight past the part page. A lookup whose context changed while
    /// its result or a dialog was in flight is discarded instead (FR-024).
    /// </summary>
    private async Task ApplyFoundPartAsync(
        Model_InforVisualPart part,
        bool advanceWhenFound,
        int version,
        Enum_ReceivingWorkflowStep startingStep,
        bool searchedAsNonPo
    )
    {
        _isApplyingLookupResult = true;
        try
        {
            PartID = part.PartID.Trim();
        }
        finally
        {
            _isApplyingLookupResult = false;
        }

        _currentPoHeaderPromiseDate = null;
        _workflowService.CurrentPODueDate = null;
        ReplaceParts((Model_InforVisualPart[])[part], part);

        var message = await _receivingSettings.FormatAsync(
            ReceivingSettingsKeys.Messages.InfoPartFound,
            part.PartID
        );

        if (HasLookupContextChanged(version, startingStep, searchedAsNonPo))
        {
            DiscardStaleLookupResult();
            return;
        }

        _workflowService.RaiseStatusMessage(message);

        if (advanceWhenFound && searchedAsNonPo)
        {
            await AdvanceAfterPartLookupAsync(
                part,
                version,
                startingStep,
                searchedAsNonPo
            );
        }
    }

    /// <summary>
    /// A non-PO line carries one part and has no part page to choose from, so the found part is
    /// used and the walk moves to the load entry step - the same hand-off a single-part PO gets.
    /// The quality-hold check runs first: a restricted part keeps the clerk on this page, and a
    /// lookup whose context changed while the dialog was open is discarded rather than advanced
    /// (FR-024).
    /// </summary>
    private async Task AdvanceAfterPartLookupAsync(
        Model_InforVisualPart part,
        int version,
        Enum_ReceivingWorkflowStep startingStep,
        bool searchedAsNonPo
    )
    {
        if (!await IsSelectedPartUsableAsync())
        {
            return;
        }

        if (
            _workflowService.CurrentStep != Enum_ReceivingWorkflowStep.POEntry
            || HasLookupContextChanged(version, startingStep, searchedAsNonPo)
        )
        {
            DiscardStaleLookupResult();
            return;
        }

        var message = await _receivingSettings.FormatAsync(
            ReceivingSettingsKeys.Messages.InfoNonPoPartReady,
            part.PartID
        );
        ShowStatus(message, InfoBarSeverity.Informational);

        // Same transition the Next button makes from this page; it lands on the load step
        // because the non-PO flow has no part page to visit.
        var stepResult = await _workflowService.AdvanceToNextStepAsync();
        if (!stepResult.Success)
        {
            ShowStatus(string.Join(" ", stepResult.ValidationErrors), InfoBarSeverity.Warning);
        }
    }

    /// <summary>
    /// Removes a part that a stale lookup had already applied, so it can neither be used nor
    /// advance the workflow (FR-024).
    /// </summary>
    private void DiscardStaleLookupResult()
    {
        ReplaceParts(Array.Empty<Model_InforVisualPart>(), clearSelection: true);
        _workflowService.CurrentPart = null;
        _workflowService.CurrentLocation = string.Empty;
    }

    /// <summary>
    /// Lets one part be chosen from the fuzzy candidates. Protected so the choice can be exercised
    /// without the dialog host while the lookup around it is under test.
    /// </summary>
    protected virtual async Task<Model_FuzzySearchResult?> ShowPartFuzzyPickerAsync(
        string searchTerm,
        IReadOnlyList<Model_FuzzySearchResult> items
    )
    {
        var xamlRoot = _windowService.GetXamlRoot();
        if (xamlRoot is null)
        {
            await _errorHandler.HandleErrorAsync(
                "Unable to display part selection dialog.",
                Enum_ErrorSeverity.Error
            );
            return null;
        }

        var dialog = new Dialog_FuzzySearchPicker(
            items,
            "Select Part",
            $"No exact part match was found for '{searchTerm}'. Select a similar part to continue."
        )
        {
            XamlRoot = xamlRoot,
        };

        var dialogResult = await dialog.ShowAsync();
        if (
            dialogResult != Microsoft.UI.Xaml.Controls.ContentDialogResult.Primary
            || dialog.SelectedResult is null
        )
        {
            return null;
        }

        return dialog.SelectedResult;
    }

    private void ReplaceParts(
        IEnumerable<Model_InforVisualPart> parts,
        Model_InforVisualPart? selectedPart = null,
        bool clearSelection = false
    )
    {
        var selectedPartId = clearSelection
            ? null
            : selectedPart?.PartID ?? SelectedPart?.PartID;

        Parts = new ObservableCollection<Model_InforVisualPart>(parts);

        // The part page shows exactly this list, so the workflow can only move there while the
        // list is non-empty. Keeping the flag beside the assignment means it can never disagree
        // with what the page would display.
        _workflowService.IsPoPartListLoaded = Parts.Count > 0;

        SelectedPart = string.IsNullOrWhiteSpace(selectedPartId)
            ? null
            : Parts.FirstOrDefault(part =>
                string.Equals(part.PartID, selectedPartId, StringComparison.OrdinalIgnoreCase)
            );

        NotifyWorkflowNextButtonStateChanged();
    }

    partial void OnPoNumberChanged(string value)
    {
        if (
            !string.Equals(value?.Trim(), _lastLoadedPoNumber, StringComparison.OrdinalIgnoreCase)
        )
        {
            _lastLoadedPoNumber = null;

            // The list still belongs to the previous PO, so the part page must not be opened on
            // it: the clerk has to load this PO first.
            _workflowService.IsPoPartListLoaded = false;
            NotifyWorkflowNextButtonStateChanged();
        }

        if (string.IsNullOrWhiteSpace(value))
        {
            _workflowService.CurrentPONumber = string.Empty;
            _currentPoHeaderPromiseDate = null;
            _workflowService.CurrentPODueDate = null;
            IsLoadPOEnabled = false;
            PoValidationMessage = string.Empty;
            return;
        }

        if (!TryNormalizePoNumber(value, out var validatedPoNumber, out var validationMessage))
        {
            PoValidationMessage = validationMessage;
            IsLoadPOEnabled = false;
            return;
        }

        _workflowService.CurrentPONumber = validatedPoNumber;
        IsLoadPOEnabled = true;
        PoValidationMessage = string.Empty;
        NotifyWorkflowNextButtonStateChanged();
    }

    private static bool TryNormalizePoNumber(
        string? value,
        out string normalizedPoNumber,
        out string validationMessage
    )
    {
        normalizedPoNumber = string.Empty;
        validationMessage = string.Empty;

        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var match = s_canonicalPoNumberPattern.Match(value.Trim());
        if (!match.Success)
        {
            validationMessage =
                "Invalid PO format. Enter: 66868, 66868B, PO-066868, or PO-066868B";
            return false;
        }

        var digits = match.Groups["digits"].Value;
        if (digits.Length > 6)
        {
            validationMessage = "PO number must be 6 digits or less";
            return false;
        }

        var suffix = match.Groups["suffix"].Value.ToUpperInvariant();
        normalizedPoNumber = $"PO-{digits.PadLeft(6, '0')}{suffix}";
        return true;
    }

    partial void OnPartIDChanged(string value)
    {
        if (!_isApplyingLookupResult)
        {
            _lookupVersion++;
        }

        // Auto-detect package type based on Part ID prefix
        if (string.IsNullOrWhiteSpace(value))
        {
            PackageType = "Skids";
            return;
        }

        var upperPart = value.Trim().ToUpper();

        if (upperPart.StartsWith("MMC"))
            PackageType = "Coils";
        else if (upperPart.StartsWith("MMF"))
            PackageType = "Sheets";
        else
            PackageType = "Skids";
    }

    partial void OnIsNonPOItemChanged(bool value)
    {
        _lookupVersion++;

        if (value)
        {
            _ = TryAutoFillPartAsync();
        }
    }

    partial void OnSelectedPartChanged(Model_InforVisualPart? value)
    {
        _workflowService.CurrentPart = value;
        _workflowService.CurrentPODueDate = IsNonPOItem
            ? null
            : value?.DueDate ?? _currentPoHeaderPromiseDate;
        _workflowService.CurrentLocation = value?.DefaultLocationId?.Trim() ?? string.Empty;

        if (_isClearingRestrictedSelection)
        {
            NotifyWorkflowNextButtonStateChanged();
            return;
        }

        // Auto-detect package type when a part is selected from PO
        if (value != null && !string.IsNullOrWhiteSpace(value.PartID))
        {
            var upperPart = value.PartID.Trim().ToUpper();

            if (upperPart.StartsWith("MMC"))
                PackageType = "Coils";
            else if (upperPart.StartsWith("MMF"))
                PackageType = "Sheets";
            else
                PackageType = "Skids";

            _pendingQualityHoldCheck = CheckQualityHoldOnSelectedPartAsync(value);
        }

        NotifyWorkflowNextButtonStateChanged();
    }

    private void NotifyWorkflowNextButtonStateChanged()
    {
        foreach (
            var workflowViewModel in _viewModelRegistry.GetViewModels<ViewModel_Receiving_Workflow>()
        )
        {
            workflowViewModel.RefreshNextButtonEnabled();
        }
    }

    private async Task<bool> CheckQualityHoldOnSelectedPartAsync(
        Model_InforVisualPart selectedPart
    )
    {
        if (_qualityHoldWarning.IsRestrictedPart(selectedPart.PartID) is false)
        {
            return true;
        }

        bool acknowledged = await _qualityHoldWarning.CheckAndWarnAsync(selectedPart.PartID);
        if (acknowledged)
        {
            return true;
        }

        _isClearingRestrictedSelection = true;
        try
        {
            SelectedPart = null;
            _workflowService.CurrentPart = null;
            _workflowService.CurrentLocation = string.Empty;
            _workflowService.CurrentPODueDate = IsNonPOItem
                ? null
                : _currentPoHeaderPromiseDate;

            if (IsNonPOItem)
            {
                PartID = string.Empty;
            }
        }
        finally
        {
            _isClearingRestrictedSelection = false;
        }

        return false;
    }

    /// <summary>
    /// Shows contextual help for PO entry
    /// </summary>
    [RelayCommand]
    private async Task ShowHelpAsync()
    {
        await _helpService.ShowHelpAsync("Receiving.POEntry");
    }

    #region Help Content Helpers

    public string GetTooltip(string key) => _helpService.GetTooltip(key);

    public string GetPlaceholder(string key) => _helpService.GetPlaceholder(key);

    public string GetTip(string key) => _helpService.GetTip(key);

    #endregion

    /// <summary>
    /// Initialize component - autofill PO if mock data enabled
    /// </summary>
    private async Task InitializeAsync()
    {
        try
        {
            var useMockData = _appSettings.GetUseInforVisualMockData();

            if (useMockData)
            {
                if (IsNonPOItem)
                {
                    await TryAutoFillPartAsync();
                    return;
                }

                var defaultPO =
                    _mockDataCatalog.GetDefaultPurchaseOrderNumber()
                    ?? _appSettings.GetDefaultMockPONumber();

                if (string.IsNullOrWhiteSpace(defaultPO))
                {
                    await _logger.LogWarningAsync(
                        "[MOCK DATA MODE] No default mock PO number was found in the mock catalog."
                    );
                    return;
                }

                await _logger.LogInfoAsync(
                    $"[MOCK DATA MODE] Auto-filling PO number: {defaultPO}"
                );

                PoNumber = defaultPO;
                _workflowService.RaiseStatusMessage($"[MOCK DATA] Auto-filled PO: {defaultPO}");

                // Auto-load mock data
                await Task.Delay(500); // Small delay for UI update
                await LoadPOAsync();
            }
        }
        catch (Exception ex)
        {
            await _logger.LogErrorAsync($"Error during initialization: {ex.Message}", ex);
        }
    }

    private async Task TryAutoFillPartAsync()
    {
        try
        {
            if (_appSettings.GetUseInforVisualMockData() is false)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(PartID) is false)
            {
                return;
            }

            var defaultPart = _mockDataCatalog
                .GetCatalog()
                .Parts.FirstOrDefault(static part =>
                    string.IsNullOrWhiteSpace(part.PartID) is false
                );

            if (defaultPart is null)
            {
                await _logger.LogWarningAsync(
                    "[MOCK DATA MODE] No default mock part was found for non-PO guided entry."
                );
                return;
            }

            PartID = defaultPart.PartID.Trim();
            _workflowService.RaiseStatusMessage($"[MOCK DATA] Auto-filled part: {PartID}");
            await LookupPartAsync(advanceWhenFound: false);
        }
        catch (Exception ex)
        {
            await _logger.LogErrorAsync($"Error during part auto-fill initialization: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Loads the part-number prefix padding rules the lookup control applies, from the receiving
    /// settings, falling back to the shipped defaults when the setting is off, unset or unreadable.
    /// </summary>
    public async Task<IReadOnlyList<Model_SharedLookupPrefixPaddingRule>> LoadPrefixPaddingRulesAsync()
    {
        try
        {
            if (
                !await _receivingSettings.GetBoolAsync(
                    ReceivingSettingsKeys.PartNumberPadding.Enabled
                )
            )
            {
                return (Model_SharedLookupPrefixPaddingRule[])[];
            }

            var stored = Model_SharedLookupPrefixPaddingRule.ParseMany(
                await _receivingSettings.GetStringAsync(
                    ReceivingSettingsKeys.PartNumberPadding.RulesJson
                )
            );
            return stored.Count > 0 ? stored : ShippedPrefixPaddingRules();
        }
        catch
        {
            return ShippedPrefixPaddingRules();
        }
    }

    private static IReadOnlyList<Model_SharedLookupPrefixPaddingRule> ShippedPrefixPaddingRules() =>
        Model_SharedLookupPrefixPaddingRule.ParseMany(
            ReceivingSettingsDefaults.StringDefaults[
                ReceivingSettingsKeys.PartNumberPadding.RulesJson
            ]
        );
}
