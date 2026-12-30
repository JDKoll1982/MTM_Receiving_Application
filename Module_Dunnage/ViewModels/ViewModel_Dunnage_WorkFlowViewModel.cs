using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Material.Icons;
using Microsoft.UI.Xaml.Media;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Contracts.ViewModels;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Core.Models.Master;
using MTM_Receiving_Application.Module_Dunnage.Contracts;
using MTM_Receiving_Application.Module_Dunnage.Enums;
using MTM_Receiving_Application.Module_Dunnage.Helpers;
using MTM_Receiving_Application.Module_Dunnage.Models;
using MTM_Receiving_Application.Module_Dunnage.Settings;
using MTM_Receiving_Application.Module_Dunnage.Views;
using MTM_Receiving_Application.Module_LabelPrinting.Contracts;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Dialogs;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.ViewModels;
using MTM_Receiving_Application.Module_Shared.Views;
using MTM_Receiving_Application.Module_Settings.Core.Helpers;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;
using MTM_Receiving_Application.Module_Settings.Core.Models;
using MTM_WinUI3_Library.Workflow_Screenshots.Services;

namespace MTM_Receiving_Application.Module_Dunnage.ViewModels;

/// <summary>
/// ViewModel for Dunnage Label entry page - Orchestrates workflow step visibility
/// </summary>
public partial class ViewModel_Dunnage_WorkFlowViewModel
    : ViewModel_Shared_Base,
        IViewModel_HeaderTitleProvider,
        IViewModel_HeaderStepBarProvider
{
    private readonly IService_DunnageWorkflow _workflowService;
    private readonly IService_DunnageSettings _dunnageSettings;
    private readonly IService_LabelViewLauncher _labelViewLauncher;
    private readonly IService_LabelPrinting? _labelPrinting;

    /// <summary>
    /// Set by the view so a print can be parented to the window the page sits in.
    /// </summary>
    public Func<IntPtr>? GetWindowHandle { get; set; }
    private readonly IService_Window _windowService;
    private readonly IService_Dispatcher _dispatcherService;
    private readonly IService_UserPreferences _userPreferencesService;
    private readonly IService_Help _shellHelpService;
    private readonly IService_UserSessionManager _sessionManager;
    private readonly IService_UserPrivileges? _userPrivileges;
    private readonly IService_MySQL_Dunnage? _dunnageService;
    private readonly IService_SettingsLabelPathResolver? _labelPathResolver;
    private readonly Func<View_Shared_MasterLabelDialog>? _masterLabelDialogFactory;
    private readonly Func<View_Shared_PrintSavedLabelsDialog>? _savedLabelsDialogFactory;
    private readonly Func<View_Dunnage_MiniPartLabelsWindow>? _miniPartLabelsWindowFactory;
    private readonly IService_InforVisual? _inforVisualService;
    private readonly IService_WorkflowScreenshotService? _workflowScreenshotService;

    /// <summary>Rows read for the saved-label print control, kept so a tick maps back to its load.</summary>
    private IReadOnlyList<Model_DunnageLoad> _savedLabelRows = (Model_DunnageLoad[])[];

    private Model_DunnageSession? _boundSession;

    private static readonly Model_LabelPathSource s_dunnageLabelSource = new()
    {
        ButtonId = "dunnage",
        UserCategory = DunnageSettingsKeys.UserLabels.Category,
        UserKey = DunnageSettingsKeys.UserLabels.DunnageLabelPath,
        SystemCategory = "Dunnage",
        SystemKey = DunnageSettingsKeys.Labels.DunnageLabelPath,
    };

    private static readonly Model_LabelPathSource s_miniDunnageLabelSource = new()
    {
        ButtonId = "mini-dunnage",
        ButtonLabel = "Mini Dunnage Label",
        UserCategory = DunnageSettingsKeys.UserLabels.Category,
        UserKey = DunnageSettingsKeys.UserLabels.MiniDunnageLabelPath,
        SystemCategory = "Dunnage",
        SystemKey = DunnageSettingsKeys.Labels.MiniDunnageLabelPath,
    };

    public ViewModel_Dunnage_WorkFlowViewModel(
        IService_DunnageWorkflow workflowService,
        IService_DunnageSettings dunnageSettings,
        IService_LabelViewLauncher labelViewLauncher,
        IService_ErrorHandler errorHandler,
        IService_LoggingUtility logger,
        IService_Window windowService,
        IService_Notification notificationService,
        IService_Dispatcher dispatcherService,
        IService_UserPreferences userPreferencesService,
        IService_Help helpService,
        IService_UserSessionManager sessionManager,
        IService_MySQL_Dunnage? dunnageService = null,
        IService_SettingsLabelPathResolver? labelPathResolver = null,
        Func<View_Shared_MasterLabelDialog>? masterLabelDialogFactory = null,
        IService_LabelPrinting? labelPrinting = null,
        Func<View_Shared_PrintSavedLabelsDialog>? savedLabelsDialogFactory = null,
        IService_UserPrivileges? userPrivileges = null,
        Func<View_Dunnage_MiniPartLabelsWindow>? miniPartLabelsWindowFactory = null,
        IService_InforVisual? inforVisualService = null,
        IService_WorkflowScreenshotService? workflowScreenshotService = null
    )
        : base(errorHandler, logger, notificationService)
    {
        _workflowService = workflowService;
        _dunnageSettings = dunnageSettings;
        _labelViewLauncher = labelViewLauncher;
        _labelPrinting = labelPrinting;
        _windowService = windowService;
        _dispatcherService = dispatcherService;
        _userPreferencesService = userPreferencesService;
        _shellHelpService = helpService;
        _sessionManager = sessionManager;
        _userPrivileges = userPrivileges;
        _dunnageService = dunnageService;
        _labelPathResolver = labelPathResolver;
        _masterLabelDialogFactory = masterLabelDialogFactory;
        _savedLabelsDialogFactory = savedLabelsDialogFactory;
        _miniPartLabelsWindowFactory = miniPartLabelsWindowFactory;
        _inforVisualService = inforVisualService;
        _workflowScreenshotService = workflowScreenshotService;
        Activate();

        DunnageLines = new ObservableCollection<Model_DunnageLine>();
        CurrentLine = new Model_DunnageLine();
        IsNavigationLocked = _workflowService.IsNavigationLocked;

        // Start the workflow - it will check for default mode and navigate accordingly
        _ = InitializeWorkflowAsync();
        _ = InitializeShellTextAsync();
    }

    /// <summary>
    /// Initialize the workflow - checks for default mode and navigates to appropriate step
    /// </summary>
    private async Task InitializeWorkflowAsync()
    {
        try
        {
            await _workflowService.StartWorkflowAsync();
            await RefreshClearLabelDataAvailabilityAsync();
        }
        catch (Exception ex)
        {
            _errorHandler.HandleException(
                ex,
                Enum_ErrorSeverity.Medium,
                nameof(InitializeWorkflowAsync),
                nameof(ViewModel_Dunnage_WorkFlowViewModel)
            );
        }
    }

    public ObservableCollection<Model_DunnageLine> DunnageLines { get; }

    [ObservableProperty]
    public partial Model_DunnageLine CurrentLine { get; set; }

    #region Step Visibility Properties

    [ObservableProperty]
    public partial bool IsTypeSelectionVisible { get; set; }

    [ObservableProperty]
    public partial bool IsPartSelectionVisible { get; set; }

    [ObservableProperty]
    public partial bool IsQuantityEntryVisible { get; set; }

    [ObservableProperty]
    public partial bool IsDetailsEntryVisible { get; set; }

    [ObservableProperty]
    public partial bool IsReviewVisible { get; set; }

    [ObservableProperty]
    public partial bool IsEditModeVisible { get; set; }

    [ObservableProperty]
    public partial bool IsImagePartSearchVisible { get; set; }

    [ObservableProperty]
    public partial bool IsCompleteVisible { get; set; }

    [ObservableProperty]
    public partial Model_SaveResult LastSaveResult { get; set; } = new();

    [ObservableProperty]
    public partial string CompletionSuccessTitleText { get; set; } = "Success!";

    [ObservableProperty]
    public partial string CompletionFailureTitleText { get; set; } = "Save Failed";

    [ObservableProperty]
    public partial string CompletionLoadsSavedSuffixText { get; set; } =
        " loads saved successfully.";

    [ObservableProperty]
    public partial string CompletionSaveDetailsTitleText { get; set; } = "Save Details:";

    [ObservableProperty]
    public partial string CompletionLabelDataLabelText { get; set; } = "Label Queue:";

    [ObservableProperty]
    public partial string CompletionDatabaseLabelText { get; set; } = "Database:";

    [ObservableProperty]
    public partial string CompletionSavedText { get; set; } = "Saved";

    [ObservableProperty]
    public partial string CompletionFailedText { get; set; } = "Failed";

    [ObservableProperty]
    public partial string CompletionStartNewEntryText { get; set; } = "Start New Entry";

    [ObservableProperty]
    public partial string CompletionNoLabelNoteText { get; set; } =
        "No printed label required — loads were saved straight to history.";

    /// <summary>True when the selected part is on the no-label list, so nothing is queued to print.</summary>
    public bool IsNoLabelPart => _workflowService.CurrentSession.SelectedPart?.NeedsNoLabel == true;

    /// <summary>True on the finish page when the save produced labels that can be printed.</summary>
    public bool CanPrintLabels =>
        IsCompleteVisible && LastSaveResult.LabelQueueSuccess && !IsNoLabelPart;

    /// <summary>True on the finish page when a no-label part was saved straight to history.</summary>
    public bool ShowCompletionNoLabelNote =>
        IsCompleteVisible && LastSaveResult.Success && IsNoLabelPart;

    partial void OnIsCompleteVisibleChanged(bool value) => NotifyCompletionStateChanged();

    partial void OnLastSaveResultChanged(Model_SaveResult value) => NotifyCompletionStateChanged();

    private void NotifyCompletionStateChanged()
    {
        OnPropertyChanged(nameof(CanPrintLabels));
        OnPropertyChanged(nameof(ShowCompletionNoLabelNote));
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CurrentHeaderTitle))]
    [NotifyPropertyChangedFor(nameof(CurrentHeaderContextTitle))]
    [NotifyPropertyChangedFor(nameof(CurrentHeaderContextSubtitle))]
    [NotifyPropertyChangedFor(nameof(CurrentHeaderContextImageSource))]
    [NotifyPropertyChangedFor(nameof(CurrentHeaderContextIconKind))]
    public partial string CurrentStepTitle { get; set; } = "Non-Inventoried Labels - Select Type";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanNavigate))]
    public partial bool IsNavigationLocked { get; set; }

    [ObservableProperty]
    public partial bool CanClearLabelData { get; set; }

    public string CurrentHeaderTitle => CurrentStepTitle;
    public string? CurrentHeaderContextTitle => GetHeaderContextTitle();
    public string? CurrentHeaderContextSubtitle => GetHeaderContextSubtitle();

    public ImageSource? CurrentHeaderContextImageSource =>
        !IsPartSelectionVisible
            ? null
            : Helper_DunnageImagePaths.CreateImageSource(
                _workflowService.CurrentSession.SelectedType?.ImagePath
            );

    public MaterialIconKind? CurrentHeaderContextIconKind
    {
        get
        {
            if (!IsPartSelectionVisible)
            {
                return null;
            }

            var selectedIcon = _workflowService.CurrentSession.SelectedType?.Icon;
            if (
                !string.IsNullOrWhiteSpace(selectedIcon)
                && Enum.TryParse(selectedIcon, true, out MaterialIconKind kind)
            )
            {
                return kind;
            }

            return MaterialIconKind.PackageVariantClosed;
        }
    }

    public bool CanNavigate => !IsNavigationLocked;

    /// <summary>The dunnage walk, in the order the header step bar draws it.</summary>
    private static readonly (Enum_DunnageWorkflowStep Step, string Label)[] s_guidedWalk =
    [
        (Enum_DunnageWorkflowStep.TypeSelection, "Type"),
        (Enum_DunnageWorkflowStep.PartSelection, "Part"),
        (Enum_DunnageWorkflowStep.QuantityEntry, "Loads"),
        (Enum_DunnageWorkflowStep.DetailsEntry, "Details"),
        (Enum_DunnageWorkflowStep.Review, "Review"),
    ];

    /// <summary>True while the clerk is somewhere in the guided dunnage walk.</summary>
    public bool IsHeaderStepBarVisible => HeaderStepBarIndex >= 0;

    /// <summary>The walk's steps, in order, for the main-window header step bar.</summary>
    public IReadOnlyList<string> HeaderStepBarSteps =>
        s_guidedWalk.Select(entry => entry.Label).ToArray();

    /// <summary>
    /// The step the clerk is on, or -1 outside the walk (edit mode, image search) so the header
    /// hides the bar rather than keeping a stale highlight.
    /// </summary>
    public int HeaderStepBarIndex =>
        Array.FindIndex(s_guidedWalk, entry => entry.Step == _workflowService.CurrentStep);

    private void NotifyHeaderStepBarChanged()
    {
        OnPropertyChanged(nameof(HeaderStepBarIndex));
        OnPropertyChanged(nameof(HeaderStepBarSteps));
        OnPropertyChanged(nameof(IsHeaderStepBarVisible));
    }

    private string? GetHeaderContextTitle()
    {
        if (IsPartSelectionVisible)
        {
            return string.IsNullOrWhiteSpace(_workflowService.CurrentSession.SelectedTypeName)
                ? "Select Part"
                : $"Select Part - {_workflowService.CurrentSession.SelectedTypeName}";
        }

        if (IsQuantityEntryVisible)
        {
            return "Enter Loads";
        }

        if (IsDetailsEntryVisible)
        {
            return "Enter Details";
        }

        return null;
    }

    private string? GetHeaderContextSubtitle()
    {
        if (IsPartSelectionVisible)
        {
            return "Use the search function to quickly find parts. Parts with a green badge are tracked in inventory.";
        }

        if (IsQuantityEntryVisible)
        {
            return "Set the number of loads and enter the quantity for each load.";
        }

        if (IsDetailsEntryVisible)
        {
            return "Enter the PO number, confirm the location, and review per-load details before saving.";
        }

        return null;
    }

    #endregion

    #region Event Handlers

    /// <summary>Listens to the shared workflow while the hosting page is loaded.</summary>
    public void Activate()
    {
        _workflowService.StepChanged -= OnWorkflowStepChanged;
        _workflowService.StepChanged += OnWorkflowStepChanged;
        _workflowService.NavigationLockChanged -= OnNavigationLockChanged;
        _workflowService.NavigationLockChanged += OnNavigationLockChanged;

        var session = _workflowService.CurrentSession;
        if (!ReferenceEquals(_boundSession, session))
        {
            if (_boundSession is not null)
            {
                _boundSession.PropertyChanged -= OnCurrentSessionPropertyChanged;
            }

            _boundSession = session;
            _boundSession.PropertyChanged += OnCurrentSessionPropertyChanged;
        }
    }

    /// <summary>Stops listening when the hosting page unloads.</summary>
    public void Deactivate()
    {
        _workflowService.StepChanged -= OnWorkflowStepChanged;
        _workflowService.NavigationLockChanged -= OnNavigationLockChanged;

        if (_boundSession is not null)
        {
            _boundSession.PropertyChanged -= OnCurrentSessionPropertyChanged;
            _boundSession = null;
        }
    }

    private void OnWorkflowStepChanged(object? sender, EventArgs e)
    {
        // Hide all steps
        IsTypeSelectionVisible = false;
        IsPartSelectionVisible = false;
        IsQuantityEntryVisible = false;
        IsDetailsEntryVisible = false;
        IsReviewVisible = false;
        IsEditModeVisible = false;
        IsImagePartSearchVisible = false;
        IsCompleteVisible = false;

        // Show current step
        switch (_workflowService.CurrentStep)
        {
            case Enum_DunnageWorkflowStep.TypeSelection:
                IsTypeSelectionVisible = true;
                CurrentStepTitle = "Non-Inventoried Labels - Select Type";
                break;
            case Enum_DunnageWorkflowStep.PartSelection:
                IsPartSelectionVisible = true;
                CurrentStepTitle = "Non-Inventoried Labels - Select Part";
                break;
            case Enum_DunnageWorkflowStep.QuantityEntry:
                IsQuantityEntryVisible = true;
                CurrentStepTitle = "Non-Inventoried Labels - Enter Loads";
                break;
            case Enum_DunnageWorkflowStep.DetailsEntry:
                IsDetailsEntryVisible = true;
                CurrentStepTitle = "Non-Inventoried Labels - Enter Details";
                break;
            case Enum_DunnageWorkflowStep.Review:
                IsReviewVisible = true;
                CurrentStepTitle = "Non-Inventoried Labels - Review & Save";
                break;
            case Enum_DunnageWorkflowStep.EditMode:
                IsEditModeVisible = true;
                CurrentStepTitle = "Non-Inventoried Labels - Edit Mode";
                break;
            case Enum_DunnageWorkflowStep.ImagePartSearch:
                IsImagePartSearchVisible = true;
                CurrentStepTitle = "Non-Inventoried Labels - Search Parts by Image";
                break;
            case Enum_DunnageWorkflowStep.Complete:
                LastSaveResult = _workflowService.LastSaveResult ?? new Model_SaveResult();
                IsCompleteVisible = true;
                CurrentStepTitle = "Non-Inventoried Labels - Complete";
                break;
        }

        OnPropertyChanged(nameof(IsNoLabelPart));
        NotifyCompletionStateChanged();
        NotifyHeaderContextChanged();
        NotifyHeaderStepBarChanged();
        RefreshShellActions();

        _ = RefreshClearLabelDataAvailabilityAsync();

        if (_workflowScreenshotService is not null)
        {
            _ = _workflowScreenshotService.NotifyWorkflowStepAsync(
                CurrentStepTitle,
                _workflowService.CurrentStep == Enum_DunnageWorkflowStep.Complete
            );
        }
    }

    private void OnCurrentSessionPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        // The Select Type page's Next slot depends on the session, so it re-reads the snapshot
        // whenever the chosen type changes, not only while a part page is showing.
        if (
            string.IsNullOrEmpty(e.PropertyName)
            || e.PropertyName == nameof(Model_DunnageSession.SelectedTypeId)
        )
        {
            RefreshShellActions();
        }

        if (!IsPartSelectionVisible)
        {
            return;
        }

        if (
            string.IsNullOrEmpty(e.PropertyName)
            || e.PropertyName == nameof(Model_DunnageSession.SelectedType)
            || e.PropertyName == nameof(Model_DunnageSession.SelectedTypeName)
        )
        {
            NotifyHeaderContextChanged();
        }
    }

    private void NotifyHeaderContextChanged()
    {
        OnPropertyChanged(nameof(CurrentHeaderContextTitle));
        OnPropertyChanged(nameof(CurrentHeaderContextSubtitle));
        OnPropertyChanged(nameof(CurrentHeaderContextImageSource));
        OnPropertyChanged(nameof(CurrentHeaderContextIconKind));
    }

    private async Task RefreshClearLabelDataAvailabilityAsync()
    {
        try
        {
            CanClearLabelData = await _workflowService.HasActiveLabelDataAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(
                $"Failed to refresh non-inventoried label-data availability: {ex.Message}",
                ex
            );
            CanClearLabelData = false;
        }
    }

    private void OnNavigationLockChanged(object? sender, EventArgs e)
    {
        IsNavigationLocked = _workflowService.IsNavigationLocked;
        RefreshShellActions();
    }

    partial void OnCanClearLabelDataChanged(bool value) => RefreshShellActions();

    [RelayCommand]
    private async Task StartNewEntryAsync()
    {
        await _workflowService.StartWorkflowAsync();
    }

    [RelayCommand]
    private async Task ClearLabelDataAsync(bool clearAllRows = false)
    {
        var xamlRoot = _windowService.GetXamlRoot();
        if (xamlRoot == null)
        {
            _logger.LogError("Cannot show dialog: XamlRoot is null");
            await _errorHandler.HandleErrorAsync(
                "Unable to display dialog",
                Enum_ErrorSeverity.Error
            );
            return;
        }

        var employeeNumber = _sessionManager.CurrentSession?.User?.EmployeeNumber ?? 0;
        var hasClearAllAccess = await Helper_ClearLabelDataDialog.CanClearAllRowsAsync(
            _userPrivileges,
            employeeNumber
        );
        var effectiveClearAllRows = clearAllRows && hasClearAllAccess;

        IReadOnlyList<Model_Shared_ClearLabelDataDialogItem> items =
            (Model_Shared_ClearLabelDataDialogItem[])[];
        string? previewNotice = null;
        if (_dunnageService is null)
        {
            previewNotice =
                "Queued rows could not be previewed. Clearing still archives every row in scope.";
        }
        else
        {
            var rowsResult = await _dunnageService.GetActiveLabelDataAsync();
            if (rowsResult.IsSuccess && rowsResult.Data is not null)
            {
                items = Helper_DunnageClearLabelData.BuildItems(
                    rowsResult.Data,
                    effectiveClearAllRows,
                    employeeNumber
                );
            }
            else
            {
                previewNotice =
                    "Queued rows could not be previewed. Clearing still archives every row in scope.";
            }
        }

        var request = Helper_ClearLabelDataDialog.BuildRequest(
            title: "Clear Label Data",
            message:
                "Are you sure you want to archive and clear the active label queue? All queued rows will be moved to history. This action cannot be undone.",
            confirmText: "Clear Label Data",
            cancelText: "Cancel",
            clearAllRowsRequested: clearAllRows,
            hasClearAllAccess: hasClearAllAccess,
            items: items,
            notice: previewNotice
        );

        var dialog = new View_Shared_ClearLabelDataDialog(request) { XamlRoot = xamlRoot };

        var result = await dialog.ShowAsync();
        if (result == Microsoft.UI.Xaml.Controls.ContentDialogResult.Primary)
        {
            IsBusy = true;
            try
            {
                var clearResult = await _workflowService.ClearLabelDataAsync(
                    effectiveClearAllRows
                );
                StatusMessage = clearResult.IsSuccess
                    ? $"Label data cleared — {clearResult.Data} row(s) archived to history."
                    : $"Clear Label Data failed: {clearResult.ErrorMessage}";
                await RefreshClearLabelDataAvailabilityAsync();
            }
            finally
            {
                IsBusy = false;
            }
        }
    }
    #endregion

    #region Commands

    [RelayCommand]
    private Task OpenDunnageLabelAsync() =>
        PrintDunnageLabelsAsync(mini: false);

    /// <summary>
    /// Opens the dunnage label file in LABELVIEW, which stays offered while the native layout waits on
    /// sign-off.
    /// </summary>
    [RelayCommand]
    private Task OpenDunnageLabelFileAsync() =>
        OpenLabelAsync(s_dunnageLabelSource, "Dunnage Label");

    [RelayCommand]
    private async Task OpenMasterLabelDialogAsync()
    {
        if (_masterLabelDialogFactory is null || _dunnageService is null || _labelPathResolver is null)
        {
            return;
        }

        try
        {
            var dialog = _masterLabelDialogFactory();
            var operatorEmployeeNumber = _sessionManager.CurrentSession?.User?.EmployeeNumber ?? 0;
            if (operatorEmployeeNumber <= 0)
            {
                StatusMessage = "No signed-in operator. Sign in before printing a master label.";
                return;
            }

            var operatorName =
                _sessionManager.CurrentSession?.User?.WindowsUsername ?? Environment.UserName;

            var rowsResult = await _dunnageService.GetActiveLabelDataAsync();
            if (!rowsResult.IsSuccess)
            {
                StatusMessage = $"Could not load label rows: {rowsResult.ErrorMessage}";
                return;
            }

            var rows = (rowsResult.Data ?? new List<Model_DunnageLoad>())
                .Where(load => (load.EmployeeNumber ?? 0) == operatorEmployeeNumber)
                .Select(
                    load =>
                        new Model_MasterLabelSourceRow
                        {
                            Module = "Dunnage",
                            SourceRowId = load.LoadUuid.ToString(),
                            LoadNumber = load.LabelNumber ?? string.Empty,
                            WeightQuantity = load.Quantity,
                            HeatLotNumber = string.Empty,
                            InitialLocation = load.Location ?? string.Empty,
                            PoNumber = load.PoNumber,
                            PartId = load.PartId,
                            Location = load.Location ?? string.Empty,
                            WorkDate = DateOnly.FromDateTime(load.ReceivedDate),
                            OperatorEmployeeNumber = load.EmployeeNumber ?? 0,
                        }
                )
                .ToList();

            var masterLabelPath = await _labelPathResolver.ResolveAsync(
                Helper_MasterLabelPathRequest.ForDunnage()
            );

            await dialog.ShowAsync(
                "Dunnage",
                operatorEmployeeNumber,
                operatorName,
                rows,
                masterLabelPath,
                LoadMasterLabelHistoryAsync,
                LoadMasterLabelPartSuggestionsAsync
            );

            if (dialog.ViewModel.WantsLabelPathSettings)
            {
                await RedirectToSettingsPageAsync(
                    typeof(Module_Settings.Dunnage.Views.View_Settings_Dunnage_LabelPaths),
                    "Opening the label path settings so the master label file can be set."
                );
            }
        }
        catch (Exception ex)
        {
            _errorHandler.HandleException(
                ex,
                Enum_ErrorSeverity.Medium,
                nameof(OpenMasterLabelDialogAsync),
                nameof(ViewModel_Dunnage_WorkFlowViewModel)
            );
        }
    }

    /// <summary>
    /// Supplies archived dunnage rows to the master label dialog. A failed read throws, so the
    /// dialog reports why instead of presenting an empty range as "no rows matched".
    /// </summary>
    private async Task<IReadOnlyList<Model_MasterLabelSourceRow>> LoadMasterLabelHistoryAsync(
        DateOnly from,
        DateOnly to,
        string? partId
    )
    {
        var result = await _dunnageService!.GetMasterLabelHistoryAsync(from, to, partId);

        return result.IsSuccess
            ? result.Data ?? new List<Model_MasterLabelSourceRow>()
            : throw new InvalidOperationException(result.ErrorMessage);
    }

    /// <summary>
    /// Supplies the part numbers the live queue and the archive hold for a range, which is what the
    /// dialog suggests while the operator types. An empty list is enough for a failed read.
    /// </summary>
    private async Task<IReadOnlyList<string>> LoadMasterLabelPartSuggestionsAsync(
        DateOnly from,
        DateOnly to
    )
    {
        var result = await _dunnageService!.GetMasterLabelPartSuggestionsAsync(from, to);

        return result.IsSuccess ? result.Data ?? new List<string>() : new List<string>();
    }

    [RelayCommand]
    private Task OpenMiniDunnageLabelAsync() =>
        PrintDunnageLabelsAsync(mini: true);

    /// <summary>
    /// Opens the Mini Part Labels window for the cut-apart part label sheets, where the operator chooses
    /// the queued or archived lines to print and sees how many cut labels and sheets each makes.
    /// </summary>
    [RelayCommand]
    private async Task PrintMiniPartLabelsAsync()
    {
        if (_miniPartLabelsWindowFactory is null || _labelPrinting is null)
        {
            ShowStatus(
                "The mini part label printer is not available. Print the labels through LabelView instead.",
                InfoBarSeverity.Warning
            );
            return;
        }

        try
        {
            var window = _miniPartLabelsWindowFactory();

            await window.ShowAsync(GetWindowHandle?.Invoke() ?? IntPtr.Zero);
        }
        catch (Exception ex)
        {
            await _errorHandler.HandleErrorAsync(
                "The mini part labels could not be opened.",
                Enum_ErrorSeverity.Error,
                ex
            );
        }
    }

    /// <summary>Opens the miniature dunnage label file in LABELVIEW, kept while the native layout waits.</summary>
    [RelayCommand]
    private Task OpenMiniDunnageLabelFileAsync() =>
        OpenLabelAsync(s_miniDunnageLabelSource, "Mini Dunnage Label");

    /// <summary>
    /// Prints only the dunnage loads written by the save that just completed on the application's own
    /// tag through the one preview, so older rows in the label queue are never included.
    /// </summary>
    /// <param name="mini">True for the miniature tag, false for the full one.</param>
    private async Task PrintDunnageLabelsAsync(bool mini)
    {
        if (_labelPrinting is null || _dunnageService is null)
        {
            ShowStatus(
                "The application label printer is not available. Print the labels through LabelView instead.",
                InfoBarSeverity.Warning
            );
            return;
        }

        var operatorEmployeeNumber = _sessionManager.CurrentSession?.User?.EmployeeNumber ?? 0;
        if (operatorEmployeeNumber <= 0)
        {
            ShowStatus("No signed-in operator. Sign in before printing a dunnage label.", InfoBarSeverity.Warning);
            return;
        }

        try
        {
            var savedLoadUuids = (_workflowService.LastSavedLoads ?? (Model_DunnageLoad[])[])
                .Where(load => load.LoadUuid != Guid.Empty)
                .Select(load => load.LoadUuid)
                .ToHashSet();

            if (savedLoadUuids.Count == 0)
            {
                ShowStatus(
                    "There are no labels from the completed save to print.",
                    InfoBarSeverity.Warning
                );
                return;
            }

            var rowsResult = await _dunnageService.GetActiveLabelDataAsync();

            if (!rowsResult.IsSuccess)
            {
                ShowStatus($"Could not load label rows: {rowsResult.ErrorMessage}", InfoBarSeverity.Warning);
                return;
            }

            var loads = (rowsResult.Data ?? new List<Model_DunnageLoad>())
                .Where(load => savedLoadUuids.Contains(load.LoadUuid))
                .ToList();

            if (loads.Count == 0)
            {
                ShowStatus(
                    "There are no labels from the completed save to print.",
                    InfoBarSeverity.Warning
                );
                return;
            }

            var tags = Helper_DunnageLabelContent.BuildAll(loads);

            var result = mini
                ? await _labelPrinting.PreviewDunnageMiniLabelsAsync(tags, GetWindowHandle?.Invoke() ?? IntPtr.Zero)
                : await _labelPrinting.PreviewDunnageLabelsAsync(tags, GetWindowHandle?.Invoke() ?? IntPtr.Zero);

            ShowStatus(
                Helper_SharedPrintResultText.Describe(result),
                result.Outcome == Enum_PrintJobOutcome.Sent
                    ? InfoBarSeverity.Success
                    : result.Outcome == Enum_PrintJobOutcome.Cancelled
                        ? InfoBarSeverity.Informational
                        : InfoBarSeverity.Warning
            );
        }
        catch (Exception ex)
        {
            await _errorHandler.HandleErrorAsync(
                "The dunnage labels could not be printed.",
                Enum_ErrorSeverity.Error,
                ex
            );
        }
    }

    /// <summary>
    /// Opens the print control for the loads currently saved on the dunnage label data table, so rows that
    /// were already saved can be printed again without touching the queue.
    /// </summary>
    /// <returns>A task that completes when the control has been closed.</returns>
    [RelayCommand]
    private async Task PrintSavedLabelsAsync()
    {
        if (_savedLabelsDialogFactory is null || _dunnageService is null || _labelPrinting is null)
        {
            StatusMessage =
                "The saved label control is not available. Print the labels through LabelView instead.";
            return;
        }

        try
        {
            var dialog = _savedLabelsDialogFactory();

            await dialog.ShowAsync(
                "Dunnage",
                offersMiniLabel: true,
                LoadSavedLabelRowsAsync,
                PrintSavedLabelRowsAsync,
                showLotCodeCards: null,
                GetWindowHandle?.Invoke() ?? IntPtr.Zero
            );
        }
        catch (Exception ex)
        {
            await _errorHandler.HandleErrorAsync(
                "The saved label rows could not be shown.",
                Enum_ErrorSeverity.Error,
                ex
            );
        }
    }

    /// <summary>Reads the rows currently saved on the dunnage label data table.</summary>
    private async Task<IReadOnlyList<Model_PrintSavedLabelRow>> LoadSavedLabelRowsAsync(
        System.Threading.CancellationToken cancellationToken
    )
    {
        var result = await _dunnageService!.GetActiveLabelDataAsync();

        if (!result.IsSuccess)
        {
            throw new InvalidOperationException(result.ErrorMessage);
        }

        _savedLabelRows = result.Data ?? [];
        var vendorNames = await ResolveVendorNamesAsync(_savedLabelRows);

        return _savedLabelRows
            .Select(load =>
            {
                var savedAt = load.CreatedDate == default ? load.ReceivedDate : load.CreatedDate;
                var poNumber = load.PoNumber?.Trim() ?? string.Empty;

                return new Model_PrintSavedLabelRow
                {
                    SourceRowId = load.LoadUuid.ToString(),
                    LabelNumber = load.LabelNumber ?? string.Empty,
                    PartId = load.PartId ?? string.Empty,
                    VendorName = vendorNames.GetValueOrDefault(poNumber, string.Empty),
                    Quantity = load.Quantity,
                    Location = load.Location ?? string.Empty,
                    PoNumber = load.PoNumber ?? string.Empty,
                    WorkDate = DateOnly.FromDateTime(load.ReceivedDate),
                    GroupKey = $"{load.PartId}|{savedAt.Ticks / TimeSpan.TicksPerSecond}",
                    GroupTimestamp = savedAt,
                    OperatorEmployeeNumber = load.EmployeeNumber ?? 0,
                };
            })
            .ToList();
    }

    /// <summary>
    /// Looks each purchase order in the saved dunnage rows up in Infor Visual once, so the saved-label search
    /// can find a row by its vendor name. A failed lookup leaves that row without a vendor rather than
    /// stopping the list from opening.
    /// </summary>
    private async Task<IReadOnlyDictionary<string, string>> ResolveVendorNamesAsync(
        IReadOnlyList<Model_DunnageLoad> loads
    )
    {
        var vendorNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        if (_inforVisualService is null)
        {
            return vendorNames;
        }

        foreach (var load in loads)
        {
            var poNumber = load.PoNumber?.Trim() ?? string.Empty;

            if (
                poNumber.Length == 0
                || vendorNames.ContainsKey(poNumber)
                || !Helper_DunnagePoNumber.IsValidLookupInput(poNumber)
            )
            {
                continue;
            }

            try
            {
                var result = await _inforVisualService.GetPOWithPartsAsync(poNumber);
                vendorNames[poNumber] = result.IsSuccess
                    ? result.Data?.Vendor?.Trim() ?? string.Empty
                    : string.Empty;
            }
            catch (Exception ex)
            {
                vendorNames[poNumber] = string.Empty;
                _logger.LogWarning(
                    $"Vendor lookup failed for dunnage PO {poNumber}: {ex.Message}",
                    nameof(ResolveVendorNamesAsync)
                );
            }
        }

        return vendorNames;
    }

    /// <summary>Prints the ticked saved rows on the dunnage tag, or its miniature, through the one preview.</summary>
    private async Task<Model_PrintJobResult> PrintSavedLabelRowsAsync(
        IReadOnlyList<Model_PrintSavedLabelRow> rows,
        bool isMini,
        IntPtr ownerWindowHandle
    )
    {
        var chosen = rows.Select(row => row.SourceRowId).ToHashSet(StringComparer.Ordinal);
        var loads = _savedLabelRows
            .Where(load => chosen.Contains(load.LoadUuid.ToString()))
            .ToList();

        if (loads.Count == 0)
        {
            return new Model_PrintJobResult
            {
                JobId = Guid.NewGuid().ToString("N"),
                Outcome = Enum_PrintJobOutcome.Refused,
                Message = "No saved row matched what was ticked, so nothing was printed.",
            };
        }

        var tags = Helper_DunnageLabelContent.BuildAll(loads);

        // The saved-label window's own handle keeps the preview over the rows rather than over the page.
        var owner =
            ownerWindowHandle != IntPtr.Zero
                ? ownerWindowHandle
                : GetWindowHandle?.Invoke() ?? IntPtr.Zero;

        return isMini
            ? await _labelPrinting!.PreviewDunnageMiniLabelsAsync(tags, owner)
            : await _labelPrinting!.PreviewDunnageLabelsAsync(tags, owner);
    }

    private async Task OpenLabelAsync(Model_LabelPathSource source, string labelName)
    {        var executablePath = await _labelViewLauncher.ResolveExecutablePathAsync();
        if (string.IsNullOrWhiteSpace(executablePath))
        {
            await RedirectToSettingsPageAsync(
                typeof(Module_Settings.Core.Views.View_Settings_LabelViewExecutable),
                "LabelView is not configured. Opening LabelView settings."
            );
            return;
        }

        if (_labelPathResolver is null)
        {
            return;
        }

        var labelPath = await _labelPathResolver.ResolveAsync(source);
        if (!_labelViewLauncher.IsLabelFilePathValid(labelPath))
        {
            await RedirectToSettingsPageAsync(
                typeof(Module_Settings.Core.Views.View_Settings_LabelViewExecutable),
                $"{labelName} path is missing or invalid. Opening LabelView settings."
            );
            return;
        }

        var launchResult = await _labelViewLauncher.LaunchOrFocusLabelAsync(labelPath);
        if (!launchResult.IsSuccess)
        {
            await _errorHandler.HandleDaoErrorAsync(launchResult, nameof(OpenLabelAsync));
            return;
        }

        StatusMessage = $"{labelName} opened in LabelView.";
    }

    private async Task RedirectToSettingsPageAsync(Type pageType, string statusMessage)
    {
        var navigationSucceeded = await _windowService.NavigateToSettingsPageAsync(pageType);
        StatusMessage = navigationSucceeded
            ? statusMessage
            : $"{statusMessage} Unable to navigate automatically.";
    }

    #endregion
}

