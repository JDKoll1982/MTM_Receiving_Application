using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Contracts.ViewModels;
using MTM_Receiving_Application.Module_Core.Helpers.UI;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Core.Models.Master;
using MTM_Receiving_Application.Module_Core.Models.UI;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Dialogs;
using MTM_Receiving_Application.Module_Receiving.Helpers;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.Settings;
using MTM_Receiving_Application.Module_Receiving.Views;
using MTM_Receiving_Application.Module_Settings.Core.Helpers;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;
using MTM_Receiving_Application.Module_Settings.Core.Models;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Dialogs;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;
using MTM_Receiving_Application.Module_Shared.ViewModels;
using MTM_Receiving_Application.Module_Shared.Views;
using MTM_Receiving_Application.Module_ShipRec_Tools.Contracts;
using MTM_WinUI3_Library.Workflow_Screenshots.Services;
using InfoBarSeverity = MTM_Receiving_Application.Module_Core.Models.Enums.InfoBarSeverity;

namespace MTM_Receiving_Application.Module_Receiving.ViewModels;
public partial class ViewModel_Receiving_Workflow
    : ViewModel_Shared_Base,
        IViewModel_HeaderTitleProvider,
        IViewModel_HeaderStepBarProvider,
        IViewModel_ShellActionProvider
{
    private readonly IService_ReceivingWorkflow _workflowService;
    private readonly IService_Help _helpService;
    private readonly IService_LabelViewLauncher _labelViewLauncher;
    private readonly IService_ReceivingSettings _receivingSettings;
    private readonly IService_ReceivingLabelPathResolver _labelPathResolver;
    private readonly IService_ViewModelRegistry _viewModelRegistry;
    private readonly IService_UserPreferences _userPreferencesService;
    private readonly IService_UserSessionManager _sessionManager;
    private readonly IService_MySQL_Receiving? _mysqlService;
    private readonly IService_SettingsLabelPathResolver? _masterLabelPathResolver;
    private readonly Func<View_Shared_MasterLabelDialog>? _masterLabelDialogFactory;
    private readonly Func<View_Shared_PrintSavedLabelsDialog>? _savedLabelsDialogFactory;
    private readonly Func<View_Receiving_LotCodeCardsWindow>? _lotCodeCardsWindowFactory;
    private readonly Module_LabelPrinting.Contracts.IService_LabelPrinting? _labelPrinting;
    private readonly IService_InforVisual? _inforVisual;
    private readonly IService_SharedProgressStatus? _progressStatus;
    private readonly IService_UserPrivileges? _userPrivileges;
    private readonly IService_ReceivingPackageEstimate? _packageEstimateService;
    private readonly IService_WorkflowScreenshotService? _workflowScreenshotService;

    /// <summary>
    /// The loads the last successful save queued. The finish page prints from this snapshot rather
    /// than from the session, because the save clears the session and the operator asked for the tags
    /// that save created, never every load the session ever held.
    /// </summary>
    private IReadOnlyList<Model_ReceivingLoad> _labelsFromLastSave = (Model_ReceivingLoad[])[];

    /// <summary>
    /// The rows read for the saved-label print control, kept so a tick can be turned back into the load it
    /// names when the operator prints.
    /// </summary>
    private IReadOnlyList<Model_ReceivingLoad> _savedLabelRows = (Model_ReceivingLoad[])[];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CurrentHeaderTitle))]
    [NotifyPropertyChangedFor(nameof(CurrentHeaderContextSubtitle))]
    public partial string CurrentStepTitle { get; set; } = "Receiving";

    public string CurrentHeaderTitle => CurrentStepTitle;
    public string? CurrentHeaderContextSubtitle =>
        _workflowService.CurrentStep switch
        {
            Enum_ReceivingWorkflowStep.POEntry =>
                "Enter a PO number or switch to the non-PO flow before loading parts.",
            Enum_ReceivingWorkflowStep.PartSelection =>
                "Choose the receiving part that should be used for the loads you are about to create.",
            Enum_ReceivingWorkflowStep.LoadEntry =>
                "Confirm the number of loads and review the selected part context before continuing.",
            Enum_ReceivingWorkflowStep.WeightQuantityEntry =>
                "Enter the weight and quantity details for each generated load.",
            Enum_ReceivingWorkflowStep.HeatLotEntry =>
                "Capture heat and lot information for each load before moving to package type.",
            Enum_ReceivingWorkflowStep.PackageTypeEntry =>
                "Set the package type for each load so labels and saved records use the right packaging.",
            Enum_ReceivingWorkflowStep.Review =>
                "Review every generated load before saving labels and database records.",
            Enum_ReceivingWorkflowStep.ManualEntry =>
                "Enter or revise rows directly when the guided workflow is not the best fit.",
            Enum_ReceivingWorkflowStep.EditMode =>
                "Inspect and update existing receiving rows directly from the edit grid.",
            Enum_ReceivingWorkflowStep.Saving =>
                "Saving labels, queue files, and receiving records now.",
            Enum_ReceivingWorkflowStep.Complete =>
                "Receiving save work is complete. Start a new entry when you are ready.",
            _ => null,
        };

    /// <summary>
    /// Called when CurrentStepTitle changes - ensures MainWindow header updates
    /// </summary>
    partial void OnCurrentStepTitleChanged(string value)
    {
        _logger.LogInfo($"CurrentStepTitle changed to: {value}");
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowWorkflowBackButton))]
    [NotifyPropertyChangedFor(nameof(ShowWorkflowNextButton))]
    [NotifyPropertyChangedFor(nameof(ShowWorkflowNavigationButtons))]
    public partial bool IsManualEntryVisible { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowWorkflowBackButton))]
    [NotifyPropertyChangedFor(nameof(ShowWorkflowNextButton))]
    [NotifyPropertyChangedFor(nameof(ShowWorkflowNavigationButtons))]
    public partial bool IsEditModeVisible { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowWorkflowBackButton))]
    [NotifyPropertyChangedFor(nameof(ShowWorkflowNextButton))]
    [NotifyPropertyChangedFor(nameof(ShowWorkflowNavigationButtons))]
    public partial bool IsPOEntryVisible { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowWorkflowBackButton))]
    [NotifyPropertyChangedFor(nameof(ShowWorkflowNextButton))]
    [NotifyPropertyChangedFor(nameof(ShowWorkflowNavigationButtons))]
    public partial bool IsReceiverSelectionVisible { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowWorkflowBackButton))]
    [NotifyPropertyChangedFor(nameof(ShowWorkflowNextButton))]
    [NotifyPropertyChangedFor(nameof(ShowWorkflowNavigationButtons))]
    public partial bool IsPartSelectionVisible { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowWorkflowBackButton))]
    [NotifyPropertyChangedFor(nameof(ShowWorkflowNextButton))]
    [NotifyPropertyChangedFor(nameof(ShowWorkflowNavigationButtons))]
    public partial bool IsLoadEntryVisible { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowWorkflowBackButton))]
    [NotifyPropertyChangedFor(nameof(ShowWorkflowNextButton))]
    [NotifyPropertyChangedFor(nameof(ShowWorkflowNavigationButtons))]
    public partial bool IsWeightQuantityEntryVisible { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowWorkflowBackButton))]
    [NotifyPropertyChangedFor(nameof(ShowWorkflowNextButton))]
    [NotifyPropertyChangedFor(nameof(ShowWorkflowNavigationButtons))]
    public partial bool IsHeatLotEntryVisible { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowWorkflowBackButton))]
    [NotifyPropertyChangedFor(nameof(ShowWorkflowNextButton))]
    [NotifyPropertyChangedFor(nameof(ShowWorkflowNavigationButtons))]
    public partial bool IsPackageTypeEntryVisible { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowWorkflowBackButton))]
    [NotifyPropertyChangedFor(nameof(ShowWorkflowNextButton))]
    [NotifyPropertyChangedFor(nameof(ShowWorkflowNavigationButtons))]
    public partial bool IsReviewVisible { get; set; }

    [ObservableProperty]
    public partial bool IsSavingVisible { get; set; }

    [ObservableProperty]
    public partial bool IsCompleteVisible { get; set; }

    [ObservableProperty]
    public partial Model_SaveResult? LastSaveResult { get; set; }

    /// <summary>
    /// True on the finish page once the save queued the labels, so the optional Print Labels action
    /// appears only when LabelView has something to print.
    /// </summary>
    public bool CanPrintLabels => IsCompleteVisible && LastSaveResult?.LabelQueueSuccess == true;

    partial void OnLastSaveResultChanged(Model_SaveResult? value) =>
        OnPropertyChanged(nameof(CanPrintLabels));

    partial void OnIsCompleteVisibleChanged(bool value) =>
        OnPropertyChanged(nameof(CanPrintLabels));

    [ObservableProperty]
    public partial string SaveProgressMessage { get; set; } = "Initializing...";

    private bool _isNextButtonEnabled = true;

    /// <summary>
    /// Gets a value indicating whether the workflow Next button is currently available.
    /// </summary>
    public bool IsNextButtonEnabled
    {
        get => _isNextButtonEnabled;
        private set
        {
            if (SetProperty(ref _isNextButtonEnabled, value))
            {
                RefreshShellActions();
            }
        }
    }

    public bool ShowWorkflowBackButton =>
        IsPartSelectionVisible
        || IsLoadEntryVisible
        || IsWeightQuantityEntryVisible
        || IsHeatLotEntryVisible
        || IsPackageTypeEntryVisible
        || IsReviewVisible;

    public bool ShowWorkflowNextButton =>
        IsPOEntryVisible
        || IsPartSelectionVisible
        || IsLoadEntryVisible
        || IsWeightQuantityEntryVisible
        || IsHeatLotEntryVisible
        || IsPackageTypeEntryVisible;

    public bool ShowWorkflowNavigationButtons =>
        ShowWorkflowBackButton || ShowWorkflowNextButton;

    /// <summary>The order of the guided walk, which is also the order the header step bar draws.</summary>
    private static readonly (Enum_ReceivingWorkflowStep Step, string Label)[] s_guidedTrail =
    [
        (Enum_ReceivingWorkflowStep.POEntry, "Enter PO"),
        (Enum_ReceivingWorkflowStep.PartSelection, "Part"),
        (Enum_ReceivingWorkflowStep.LoadEntry, "Loads"),
        (Enum_ReceivingWorkflowStep.WeightQuantityEntry, "Weight/Qty"),
        (Enum_ReceivingWorkflowStep.HeatLotEntry, "Heat/Lot"),
        (Enum_ReceivingWorkflowStep.PackageTypeEntry, "Package"),
        (Enum_ReceivingWorkflowStep.Review, "Review"),
    ];

    /// <summary>
    /// The order of the walk when it started from a receiver row. The receiver list replaces the
    /// PO and part doors, so the trail starts at Receivers and draws the same steps after it.
    /// </summary>
    private static readonly (Enum_ReceivingWorkflowStep Step, string Label)[] s_byReceiverTrail =
    [
        (Enum_ReceivingWorkflowStep.ReceiverSelection, "Receivers"),
        (Enum_ReceivingWorkflowStep.LoadEntry, "Loads"),
        (Enum_ReceivingWorkflowStep.WeightQuantityEntry, "Weight/Qty"),
        (Enum_ReceivingWorkflowStep.HeatLotEntry, "Heat/Lot"),
        (Enum_ReceivingWorkflowStep.PackageTypeEntry, "Package"),
        (Enum_ReceivingWorkflowStep.Review, "Review"),
    ];

    /// <summary>True while the clerk is somewhere in the guided walk.</summary>
    public bool IsHeaderStepBarVisible => HeaderStepBarIndex >= 0;

    /// <summary>The trail the current walk draws, by-receiver or guided.</summary>
    private (Enum_ReceivingWorkflowStep Step, string Label)[] ActiveTrail =>
        _workflowService.IsByReceiverFlow ? s_byReceiverTrail : s_guidedTrail;

    /// <summary>The walk's steps, in order, for the main-window header step bar.</summary>
    public IReadOnlyList<string> HeaderStepBarSteps =>
        ActiveTrail.Select(entry => entry.Label).ToArray();

    /// <summary>
    /// The step the clerk is on, or -1 outside the walk so the header hides the bar rather than
    /// leaving a stale highlight behind.
    /// </summary>
    public int HeaderStepBarIndex =>
        Array.FindIndex(ActiveTrail, entry => entry.Step == _workflowService.CurrentStep);

    /// <summary>
    /// Re-announces the step bar state after a step change, so the header re-reads the index and
    /// the walk's visibility.
    /// </summary>
    private void RefreshHeaderStepBar()
    {
        OnPropertyChanged(nameof(HeaderStepBarIndex));
        OnPropertyChanged(nameof(HeaderStepBarSteps));
        OnPropertyChanged(nameof(IsHeaderStepBarVisible));
    }

    // UI Text Properties (Loaded from Settings)
    [ObservableProperty]
    public partial string WorkflowHelpText { get; set; } = "Help";

    [ObservableProperty]
    public partial string WorkflowBackText { get; set; } = "Back";

    [ObservableProperty]
    public partial string WorkflowNextText { get; set; } = "Next";

    [ObservableProperty]
    public partial string WorkflowResetLabelDataText { get; set; } = "Clear Label Data";

    [ObservableProperty]
    public partial string ShellGuidedText { get; set; } = "Guided";

    [ObservableProperty]
    public partial string ShellByReceiverText { get; set; } = "By Receiver";

    [ObservableProperty]
    public partial string ShellManualText { get; set; } = "Manual";

    [ObservableProperty]
    public partial string ShellEditText { get; set; } = "Edit";


    [ObservableProperty]
    public partial string ShellGuidedDefaultTooltipText { get; set; } =
        "Set Guided as my default.";

    [ObservableProperty]
    public partial string ShellByReceiverDefaultTooltipText { get; set; } =
        "Set By Receiver as my default.";

    [ObservableProperty]
    public partial string ShellManualDefaultTooltipText { get; set; } =
        "Set Manual as my default.";

    [ObservableProperty]
    public partial string ShellEditDefaultTooltipText { get; set; } =
        "Set Edit as my default.";

    [ObservableProperty]
    public partial string ShellDefaultBadgeText { get; set; } = "Default";

    [ObservableProperty]
    public partial bool CanClearLabelData { get; set; }

    [ObservableProperty]
    public partial string CompletionSuccessTitleText { get; set; } = "Success!";

    [ObservableProperty]
    public partial string CompletionFailureTitleText { get; set; } = "Save Failed";

    [ObservableProperty]
    public partial string CompletionLoadsSavedSuffixText { get; set; } = " loads saved successfully.";

    [ObservableProperty]
    public partial string CompletionSaveDetailsTitleText { get; set; } = "Save Details:";

    [ObservableProperty]
    public partial string CompletionLabelQueueLabelText { get; set; } = "Label Queue:";

    [ObservableProperty]
    public partial string CompletionArchiveQueueLabelText { get; set; } = "Archive Queue:";

    [ObservableProperty]
    public partial string CompletionLabelDataLabelText { get; set; } = "Label Data:";

    [ObservableProperty]
    public partial string CompletionDatabaseLabelText { get; set; } = "Database:";

    [ObservableProperty]
    public partial string CompletionSavedText { get; set; } = "Saved";

    [ObservableProperty]
    public partial string CompletionFailedText { get; set; } = "Failed";

    [ObservableProperty]
    public partial string CompletionStartNewEntryText { get; set; } = "Start New Entry";

    [ObservableProperty]
    public partial string CompletionEstimateTitleText { get; set; } = "Remaining on PO";

    [ObservableProperty]
    public partial string CompletionEstimateLineFormatText { get; set; } =
        "{0}: avg {1} per {2} (incl. this receipt), {3} still expected";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasCompletionEstimates))]
    public partial string CompletionEstimateText { get; set; } = string.Empty;

    /// <summary>True when at least one part on this receipt produced an estimate line.</summary>
    public bool HasCompletionEstimates => !string.IsNullOrWhiteSpace(CompletionEstimateText);

    [ObservableProperty]
    public partial double SaveProgressValue { get; set; } = 0;

    [ObservableProperty]
    public partial Microsoft.UI.Xaml.UIElement? HelpContent { get; set; }

    private bool _isSaving = false;

    // The last step the operator worked on before a save started; a failed save returns here.
    private Enum_ReceivingWorkflowStep _originStep = Enum_ReceivingWorkflowStep.POEntry;

    // The rows an outcome-uncertain save submitted, kept so the next attempt reconciles with the
    // stored receipts before it resubmits anything (FR-018).
    private IReadOnlyList<Model_ReceivingLoad>? _uncertainSubmittedLoads;

    /// <summary>
    /// True while a receipt save is running here, in the workflow service or in an Edit Mode save,
    /// including the window where the workflow is already on its Saving step before the save begins.
    /// </summary>
    public bool IsSaveInProgress =>
        _isSaving
        || _workflowService.IsSaving
        || _workflowService.CurrentStep == Enum_ReceivingWorkflowStep.Saving
        || HasEditorSaveRunning();

    /// <summary>
    /// The shared draft check both navigation paths consult: true while a save is running, while
    /// the workflow holds unsaved receipt data, or while the editor holds changed rows or staged
    /// deletions (including filtered-out rows). A running save blocks leaving, and a clean view
    /// does not prompt (FR-029).
    /// </summary>
    public bool HasPendingDraftWork =>
        IsSaveInProgress || HasUnsavedData() || HasEditorDraftWork();

    private bool HasEditorSaveRunning()
    {
        var editModeViewModels = _viewModelRegistry.GetViewModels<ViewModel_Receiving_EditMode>();
        return editModeViewModels is not null
            && editModeViewModels.Any(editMode => editMode?.IsSavingChanges == true);
    }

    private bool HasEditorDraftWork()
    {
        var editModeViewModels = _viewModelRegistry.GetViewModels<ViewModel_Receiving_EditMode>();
        return editModeViewModels is not null
            && editModeViewModels.Any(editMode => editMode?.HasUnsavedDraft == true);
    }

    private readonly IService_Dispatcher _dispatcherService;
    private readonly IService_Window _windowService;
    private readonly System.Collections.Generic.Dictionary<
        Enum_ReceivingWorkflowStep,
        string
    > _stepTitles = new();
    private Enum_ReceivingWorkflowStep _startNewEntryStep = Enum_ReceivingWorkflowStep.POEntry;

    public ViewModel_Receiving_Workflow(
        IService_ReceivingWorkflow workflowService,
        IService_ErrorHandler errorHandler,
        IService_LoggingUtility logger,
        IService_Dispatcher dispatcherService,
        IService_Window windowService,
        IService_Help helpService,
        IService_LabelViewLauncher labelViewLauncher,
        IService_ReceivingSettings receivingSettings,
        IService_ReceivingLabelPathResolver labelPathResolver,
        IService_ViewModelRegistry viewModelRegistry,
        IService_UserPreferences userPreferencesService,
        IService_UserSessionManager sessionManager,
        IService_Notification notificationService,
        IService_MySQL_Receiving? mysqlService = null,
        IService_SettingsLabelPathResolver? masterLabelPathResolver = null,
        Func<View_Shared_MasterLabelDialog>? masterLabelDialogFactory = null,
        Module_LabelPrinting.Contracts.IService_LabelPrinting? labelPrinting = null,
        IService_InforVisual? inforVisual = null,
        Func<View_Shared_PrintSavedLabelsDialog>? savedLabelsDialogFactory = null,
        Func<View_Receiving_LotCodeCardsWindow>? lotCodeCardsWindowFactory = null,
        IService_SharedProgressStatus? progressStatus = null,
        IService_UserPrivileges? userPrivileges = null,
        IService_ReceivingPackageEstimate? packageEstimateService = null,
        IService_WorkflowScreenshotService? workflowScreenshotService = null
    )
        : base(errorHandler, logger, notificationService)
    {
        _dispatcherService = dispatcherService;
        _windowService = windowService;
        _workflowService = workflowService;
        _helpService = helpService;
        _labelViewLauncher = labelViewLauncher;
        _receivingSettings = receivingSettings;
        _labelPathResolver = labelPathResolver;
        _viewModelRegistry = viewModelRegistry;
        _userPreferencesService =
            userPreferencesService
            ?? throw new ArgumentNullException(nameof(userPreferencesService));
        _sessionManager = sessionManager ?? throw new ArgumentNullException(nameof(sessionManager));
        _mysqlService = mysqlService;
        _masterLabelPathResolver = masterLabelPathResolver;
        _masterLabelDialogFactory = masterLabelDialogFactory;
        _savedLabelsDialogFactory = savedLabelsDialogFactory;
        _lotCodeCardsWindowFactory = lotCodeCardsWindowFactory;
        _labelPrinting = labelPrinting;
        _inforVisual = inforVisual;
        _progressStatus = progressStatus;
        _userPrivileges = userPrivileges;
        _packageEstimateService = packageEstimateService;
        _workflowScreenshotService = workflowScreenshotService;

        PrintControl = new ViewModel_Shared_PrintControl(
            PrintTypeCatalog.NormalLabelsKey,
            "This receipt",
            scopeCount: 0,
            labelKey: LabelCatalog.ReceivingKey,
            printAction: PrintReceiptLabelsAsync,
            surfaceItems:
            (Model_PrintControlItem[])[
                new Model_PrintControlItem(
                    "Print Mini Receiving Label(s)",
                    MiniLabelActionKey,
                    IsPrimaryAction: false
                ),
                new Model_PrintControlItem(
                    "Print Master Receiving Label(s)",
                    MasterLabelActionKey,
                    IsPrimaryAction: false
                ),
            ],
            surfaceAction: RunPrintControlSurfaceActionAsync,
            primaryLabel: "Print Receiving Label(s)"
        );

        // A repeat re-sends the snapshot the label service kept, not the queue: the tags and the setup
        // of the job that went out, exactly as it went (FR-057, FR-058).
        PrintControl.RepeatAction = RepeatReceiptLabelsAsync;
        _viewModelRegistry.Register(this);
        Activate();

        _ = InitializeWorkflowAsync();
        _ = InitializeTextAsync();

        // Initialize visibility based on current step
        OnWorkflowStepChanged(this, EventArgs.Empty);
    }

    /// <summary>
    /// Starts listening to the shared workflow. Called on construction and whenever the page loads;
    /// the previous subscription is replaced so a reloaded page cannot double-handle a step change.
    /// </summary>
    public void Activate()
    {
        _workflowService.StepChanged -= OnWorkflowStepChanged;
        _workflowService.StepChanged += OnWorkflowStepChanged;
        _workflowService.StatusMessageRaised -= OnWorkflowStatusMessageRaised;
        _workflowService.StatusMessageRaised += OnWorkflowStatusMessageRaised;
    }

    /// <summary>
    /// Stops listening to the shared workflow when the page unloads. Without this a superseded view
    /// model stays subscribed through the weak event and runs the save a second time.
    /// </summary>
    public void Deactivate()
    {
        _workflowService.StepChanged -= OnWorkflowStepChanged;
        _workflowService.StatusMessageRaised -= OnWorkflowStatusMessageRaised;
    }

    private void OnWorkflowStatusMessageRaised(object? sender, string message) => ShowStatus(message);

    /// <summary>
    /// Initialize the workflow to apply the default mode and clear any stale draft state.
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
                nameof(ViewModel_Receiving_Workflow)
            );
        }
    }

    private async Task InitializeTextAsync()
    {
        try
        {
            WorkflowHelpText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.WorkflowHelp
            );
            WorkflowBackText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.WorkflowBack
            );
            WorkflowNextText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.WorkflowNext
            );
            WorkflowResetLabelDataText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.WorkflowResetLabelData
            );
            ShellGuidedText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.ShellGuided
            );
            ShellByReceiverText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.ShellByReceiver
            );
            ShellManualText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.ShellManual
            );
            ShellEditText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.ShellEdit
            );
            ShellGuidedDefaultTooltipText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.ShellGuidedDefaultTooltip
            );
            ShellByReceiverDefaultTooltipText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.ShellByReceiverDefaultTooltip
            );
            ShellManualDefaultTooltipText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.ShellManualDefaultTooltip
            );
            ShellEditDefaultTooltipText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.ShellEditDefaultTooltip
            );
            ShellDefaultBadgeText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.ShellDefault
            );

            CompletionSuccessTitleText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.CompletionSuccessTitle
            );
            CompletionFailureTitleText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.CompletionFailureTitle
            );
            CompletionLoadsSavedSuffixText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.CompletionLoadsSavedSuffix
            );
            CompletionSaveDetailsTitleText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.CompletionSaveDetailsTitle
            );
            CompletionLabelQueueLabelText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.CompletionLabelQueueLabel
            );
            CompletionArchiveQueueLabelText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.CompletionArchiveQueueLabel
            );
            CompletionLabelDataLabelText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.CompletionLabelDataLabel
            );
            CompletionDatabaseLabelText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.CompletionDatabaseLabel
            );
            CompletionSavedText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.CompletionSaved
            );
            CompletionFailedText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.CompletionFailed
            );
            CompletionStartNewEntryText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.CompletionStartNewEntry
            );
            var estimateTitle = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.ReviewEstimateTitle
            );
            var estimateLineFormat = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.UiText.ReviewEstimateLineFormat
            );

            if (!string.IsNullOrWhiteSpace(estimateTitle))
            {
                CompletionEstimateTitleText = estimateTitle;
            }

            if (!string.IsNullOrWhiteSpace(estimateLineFormat))
            {
                CompletionEstimateLineFormatText = estimateLineFormat;
            }

            SaveProgressMessage = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.Workflow.SaveProgressInitializing
            );

            _dispatcherService.TryEnqueue(() =>
            {
                if (_stepTitles.TryGetValue(_workflowService.CurrentStep, out var title))
                {
                    CurrentStepTitle = title;
                }
            });

            RefreshShellActions();
        }
        catch
        {
            // fall back to existing hardcoded defaults already set in properties
        }
    }

    private void OnWorkflowStepChanged(object? sender, EventArgs e)
    {
        _logger.LogInfo(
            $"StepChanged event received in ViewModel. Current step: {_workflowService.CurrentStep}. Updating visibility."
        );

        // A new receipt starts at PO entry, so the last receipt's labels are no longer printable.
        if (_workflowService.CurrentStep == Enum_ReceivingWorkflowStep.POEntry)
        {
            _labelsFromLastSave = (Model_ReceivingLoad[])[];
            CompletionEstimateText = string.Empty;
            SetReceiptScope(0);
            PrintControl.SetSurfaceItem(LotCodeCardsChoice, false);
        }

        if (_workflowService.CurrentStep == Enum_ReceivingWorkflowStep.Saving && !_isSaving)
        {
            _logger.LogInfo(
                $"Step is Saving and not currently saving. Enqueuing PerformSaveAsync via Dispatcher."
            );
            _dispatcherService.TryEnqueue(async () =>
            {
                await PerformSaveAsync();
            });
        }
        else if (_workflowService.CurrentStep == Enum_ReceivingWorkflowStep.Saving && _isSaving)
        {
            _logger.LogWarning(
                "Step is Saving but already in progress. Skipping duplicate save."
            );
        }

        // The step the operator left for Saving is where a failed save sends them back.
        if (
            _workflowService.CurrentStep
                is not Enum_ReceivingWorkflowStep.Saving
                    and not Enum_ReceivingWorkflowStep.Complete
        )
        {
            _originStep = _workflowService.CurrentStep;
        }

        UpdateStartNewEntryTarget(_workflowService.CurrentStep);

        // Hide all steps
        IsManualEntryVisible = false;
        IsEditModeVisible = false;
        IsPOEntryVisible = false;
        IsReceiverSelectionVisible = false;
        IsPartSelectionVisible = false;
        IsLoadEntryVisible = false;
        IsWeightQuantityEntryVisible = false;
        IsHeatLotEntryVisible = false;
        IsPackageTypeEntryVisible = false;
        IsReviewVisible = false;
        IsSavingVisible = false;
        IsCompleteVisible = false;

        // Show current step and set title (using hardcoded defaults like Dunnage does)
        switch (_workflowService.CurrentStep)
        {
            case Enum_ReceivingWorkflowStep.ManualEntry:
                IsManualEntryVisible = true;
                CurrentStepTitle = "Receiving - Manual Entry";
                break;
            case Enum_ReceivingWorkflowStep.EditMode:
                IsEditModeVisible = true;
                CurrentStepTitle = "Receiving - Edit Mode";
                break;
            case Enum_ReceivingWorkflowStep.POEntry:
                IsPOEntryVisible = true;
                CurrentStepTitle = "Receiving - Enter PO Number";
                break;
            case Enum_ReceivingWorkflowStep.ReceiverSelection:
                IsReceiverSelectionVisible = true;
                CurrentStepTitle = "Receiving - By Receiver";
                break;
            case Enum_ReceivingWorkflowStep.PartSelection:
                IsPartSelectionVisible = true;
                CurrentStepTitle = "Receiving - Select Part";
                break;
            case Enum_ReceivingWorkflowStep.LoadEntry:
                IsLoadEntryVisible = true;
                CurrentStepTitle = "Receiving - Enter Load Information";
                break;
            case Enum_ReceivingWorkflowStep.WeightQuantityEntry:
                IsWeightQuantityEntryVisible = true;
                CurrentStepTitle = "Receiving - Enter Weight & Quantity";
                break;
            case Enum_ReceivingWorkflowStep.HeatLotEntry:
                IsHeatLotEntryVisible = true;
                CurrentStepTitle = "Receiving - Enter Heat & Lot";
                break;
            case Enum_ReceivingWorkflowStep.PackageTypeEntry:
                IsPackageTypeEntryVisible = true;
                CurrentStepTitle = "Receiving - Enter Package Type";
                break;
            case Enum_ReceivingWorkflowStep.Review:
                IsReviewVisible = true;
                CurrentStepTitle = "Receiving - Review & Save";
                break;
            case Enum_ReceivingWorkflowStep.Saving:
                IsSavingVisible = true;
                CurrentStepTitle = "Receiving - Saving";
                break;
            case Enum_ReceivingWorkflowStep.Complete:
                IsCompleteVisible = true;
                CurrentStepTitle = "Receiving - Complete";
                break;
        }

        // Help content relies on WinUI factories and can be unavailable in unit-test contexts.
        try
        {
            HelpContent = Helper_WorkflowHelpContentGenerator.GenerateHelpContent(
                _workflowService.CurrentStep
            );
        }
        catch (COMException ex)
        {
            HelpContent = null;
            _logger.LogWarning(
                $"Skipping workflow help generation for {_workflowService.CurrentStep}: {ex.Message}"
            );
        }

        _logger.LogInfo(
            $"Visibility updated. Current Step: {_workflowService.CurrentStep}, Title: {CurrentStepTitle}"
        );

        UpdateNextButtonEnabled();
        RefreshHeaderStepBar();
        RefreshShellActions();
        _ = RefreshClearLabelDataAvailabilityAsync();

        if (_workflowScreenshotService is not null)
        {
            _ = _workflowScreenshotService.NotifyWorkflowStepAsync(
                CurrentStepTitle,
                _workflowService.CurrentStep == Enum_ReceivingWorkflowStep.Complete
            );
        }
    }

    public async Task RefreshClearLabelDataAvailabilityAsync()
    {
        try
        {
            CanClearLabelData = await _workflowService.HasActiveLabelDataAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(
                $"Failed to refresh receiving label-data availability: {ex.Message}",
                ex
            );
            CanClearLabelData = false;
        }
    }

    private void UpdateNextButtonEnabled()
    {
        // The part page lists the parts of the PO that was actually loaded, so the PO step can
        // only move on once that load produced a list - a typed-in number alone leaves the next
        // page empty. The part page is the one that cannot move on without a part.
        if (IsPartSelectionVisible)
        {
            IsNextButtonEnabled = _workflowService.CurrentPart is not null;
        }
        else if (IsPOEntryVisible)
        {
            IsNextButtonEnabled = _workflowService.IsNonPOItem
                ? _workflowService.CurrentPart is not null
                : _workflowService.IsPoPartListLoaded
                    && !string.IsNullOrWhiteSpace(_workflowService.CurrentPONumber);
        }
        else
        {
            IsNextButtonEnabled = true;
        }

        NotifyWorkflowCommandStates();
    }

    public void RefreshNextButtonEnabled()
    {
        UpdateNextButtonEnabled();
    }

    /// <summary>
    /// Mirrors the workflow Next button so the Next shortcut cannot advance a step that the
    /// button keeps disabled, such as PO entry without a selected part.
    /// </summary>
    private bool CanGoToNextStep() => ShowWorkflowNextButton && IsNextButtonEnabled;

    /// <summary>
    /// Mirrors the workflow Back button visibility so the Back shortcut cannot rewind from
    /// steps that do not offer the button, such as Saving or Complete.
    /// </summary>
    private bool CanGoToPreviousStep() => ShowWorkflowBackButton;

    private void NotifyWorkflowCommandStates()
    {
        NextStepCommand.NotifyCanExecuteChanged();
        PreviousStepCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(CanGoToNextStep))]
    private async Task NextStepAsync()
    {
        try
        {
            _logger.LogInfo("NextStepAsync command triggered.");

            if (!await ConfirmAutoFillPartialEntriesAsync())
            {
                return;
            }

            if (!await EnsureReceivingNonPoReferenceAsync())
            {
                return;
            }

            if (!await ConfirmReceiverQuantityAsync())
            {
                return;
            }

            // Removed Task.Yield() to avoid context switching issues
            // await Task.Yield();

            var result = await _workflowService.AdvanceToNextStepAsync();
            _logger.LogInfo(
                $"AdvanceToNextStepAsync returned. Success: {result.Success}, Step: {_workflowService.CurrentStep}"
            );

            if (!result.Success)
            {
                if (result.ValidationErrors.Count > 0)
                {
                    await _errorHandler.HandleErrorAsync(
                        string.Join("\n", result.ValidationErrors),
                        Enum_ErrorSeverity.Error
                    );
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error in NextStepAsync: {ex.Message}", ex);
            await _errorHandler.HandleErrorAsync(
                $"An error occurred: {ex.Message}",
                Enum_ErrorSeverity.Error
            );
        }
    }

    private async Task<bool> EnsureReceivingNonPoReferenceAsync()
    {
        if (_workflowService.CurrentStep != Enum_ReceivingWorkflowStep.PackageTypeEntry)
        {
            return true;
        }

        if (!_workflowService.IsNonPOItem)
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(_workflowService.CurrentPONumber) is false)
        {
            return true;
        }

        var xamlRoot = _windowService.GetXamlRoot();
        if (xamlRoot == null)
        {
            await _errorHandler.HandleErrorAsync(
                "Unable to open the non-PO reference dialog.",
                Enum_ErrorSeverity.Error
            );
            return false;
        }

        var nonPoDialog = new View_Receiving_Dialog_NonPOEntry(
            _workflowService.CurrentPart?.PartID
        )
        {
            XamlRoot = xamlRoot,
        };

        await nonPoDialog.ShowAsync();

        if (nonPoDialog.Result is null)
        {
            return false;
        }

        ApplyReceivingNonPoReference(nonPoDialog.Result);
        return true;
    }

    private void ApplyReceivingNonPoReference(string reference)
    {
        _workflowService.CurrentPONumber = reference;
        _workflowService.CurrentSession.PoNumber = reference;

        foreach (var load in _workflowService.CurrentSession.Loads)
        {
            load.PoNumber = reference;
        }
    }

    private async Task PerformSaveAsync()
    {
        if (_isSaving)
        {
            _logger.LogInfo("PerformSaveAsync called but already saving. Ignoring.");
            return;
        }
        _isSaving = true;

        try
        {
            _logger.LogInfo("PerformSaveAsync started.");

            // Update UI immediately
            SaveProgressMessage = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.Workflow.SaveProgressSavingLabelData
            );
            SaveProgressValue = 30;

            // Perform save
            var messageProgress = new Progress<string>(msg =>
            {
                _logger.LogInfo($"Save progress message: {msg}");
                SaveProgressMessage = msg;
            });
            var percentProgress = new Progress<int>(pct =>
            {
                _logger.LogInfo($"Save progress percent: {pct}");
                SaveProgressValue = pct;
            });

            // Held before the save, because the workflow clears the session once the receipt is
            // written and the finish page still needs to print the tags this save created.
            var savedLoads = _workflowService.CurrentSession?.Loads.ToList() ?? [];

            // Snapshotted before the save queues this receipt, so the success card uses the same
            // prior history plus this receipt that the review card showed.
            var priorAverages = _packageEstimateService is not null && savedLoads.Count > 0
                ? await _packageEstimateService.GetAveragesByPartAsync()
                : new Dictionary<string, Model_ReceivingPackageAverage>(
                    StringComparer.OrdinalIgnoreCase
                );

            // Nothing is printable until this save finishes, so a stale receipt cannot be reprinted.
            _labelsFromLastSave = (Model_ReceivingLoad[])[];
            CompletionEstimateText = string.Empty;
            PrintControl.SetSurfaceItem(LotCodeCardsChoice, false);

            // An uncertain outcome is reconciled with the stored receipts before anything resubmits.
            var retry = await PrepareUncertainRetryAsync();
            if (retry.Aborted)
            {
                await CompleteFailedSaveAsync(retry.AbortResult ?? CreateUncertainFailureResult());
                return;
            }

            Model_SaveResult saveResult;
            IReadOnlyList<Model_ReceivingLoad> submittedLoads = retry.SkipSubmission
                ? (Model_ReceivingLoad[])[]
                : _workflowService.CurrentSession?.Loads.ToList() ?? [];

            if (retry.SkipSubmission)
            {
                saveResult = CreateReconciledOnlySaveResult(retry);
            }
            else
            {
                _logger.LogInfo("Calling _workflowService.SaveSessionAsync...");
                saveResult =
                    await _workflowService.SaveSessionAsync(messageProgress, percentProgress)
                    ?? new Model_SaveResult
                    {
                        Success = false,
                        ReceiptSaveResult = new Model_ReceivingReceiptSaveResult
                        {
                            IsUncertain = true,
                        },
                    };
            }

            // Conflicted rows stay in the draft even when the remaining rows saved and cleared it.
            RestoreLoadsToSession(retry.ConflictedLoadsToRestore);
            saveResult = MergeReconciledOutcome(saveResult, retry);

            LastSaveResult = saveResult;
            _logger.LogInfo($"SaveSessionAsync returned. Success: {saveResult.Success}");

            _uncertainSubmittedLoads =
                saveResult.ReceiptSaveResult?.IsUncertain == true ? submittedLoads : null;

            if (!saveResult.Success)
            {
                await CompleteFailedSaveAsync(saveResult);
                return;
            }

            // Only the rows the queue confirmed are offered for printing.
            var confirmedLoads = SelectConfirmedLoads(saveResult, savedLoads);
            _labelsFromLastSave = confirmedLoads;
            SetReceiptScope(confirmedLoads.Count);

            // The card page follows the parts that were just saved: a lot-but-no-shape-code part needs
            // no card, and a part off the lot-marking list keeps none.
            SetLotCodeCardsOffered(confirmedLoads, await ReadEnabledLotMarkingPartsAsync());
            RefreshCompletionEstimate(confirmedLoads, priorAverages);

            if (retry.SkipSubmission)
            {
                // Every row was already stored with identical values, so the save is confirmed even
                // though this attempt submitted nothing new.
                _workflowService.GoToStep(Enum_ReceivingWorkflowStep.Complete);
                return;
            }

            var advance = await _workflowService.AdvanceToNextStepAsync();
            if (advance is { Success: false })
            {
                _logger.LogWarning(
                    $"Advance to completion refused: {string.Join("; ", advance.ValidationErrors)}"
                );
            }
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error in PerformSaveAsync: {ex.Message}", ex);
            _uncertainSubmittedLoads = _workflowService.CurrentSession?.Loads.ToList()
                ?? _uncertainSubmittedLoads;
            var failure = await Helper_Receiving_OperatorMessage.DescribeFailureAsync(
                _errorHandler,
                "The receipt was not saved. Select Save to retry",
                ex
            );
            await CompleteFailedSaveAsync(
                new Model_SaveResult
                {
                    Success = false,
                    DatabaseSuccess = false,
                    Errors = [failure.OperatorMessage],
                    ReceiptSaveResult = new Model_ReceivingReceiptSaveResult
                    {
                        IsUncertain = true,
                        Failure = failure,
                    },
                }
            );
        }
        finally
        {
            _isSaving = false;
        }
    }

    private sealed class RetryPreparation
    {
        public bool Aborted { get; init; }

        public Model_SaveResult? AbortResult { get; init; }

        public bool SkipSubmission { get; init; }

        public IReadOnlyList<Guid> ReconciledReplayedLoadIds { get; init; } = (Guid[])[];

        public IReadOnlyList<Guid> ReconciledConflictedLoadIds { get; init; } = (Guid[])[];

        public IReadOnlyList<Model_ReceivingLoad> ConflictedLoadsToRestore { get; init; } =
            (Model_ReceivingLoad[])[];
    }

    /// <summary>
    /// Reconciles an outcome-uncertain save with the stored receipts. Rows already stored are removed
    /// from the retry submission; conflicted rows are held back from it but restored to the draft.
    /// </summary>
    private async Task<RetryPreparation> PrepareUncertainRetryAsync()
    {
        if (_uncertainSubmittedLoads is not { Count: > 0 } uncertainLoads)
        {
            return new RetryPreparation();
        }

        var reconciliation = await _workflowService.ReconcileReceiptsAsync(uncertainLoads);
        if (reconciliation is null || reconciliation.IsUncertain || reconciliation.HasFailure)
        {
            _logger.LogWarning(
                "The previous receipt save outcome could not be reconciled, so resubmission was refused."
            );
            return new RetryPreparation
            {
                Aborted = true,
                AbortResult = new Model_SaveResult
                {
                    Success = false,
                    DatabaseSuccess = false,
                    Errors =
                        reconciliation?.Failure is { OperatorMessage.Length: > 0 } failure
                            ? [failure.OperatorMessage]
                            : ["The previous save outcome could not be confirmed. Select Retry."],
                    ReceiptSaveResult =
                        reconciliation
                        ?? new Model_ReceivingReceiptSaveResult { IsUncertain = true },
                },
            };
        }

        var replayedIds = reconciliation.ReplayedLoadIds.ToList();
        var conflictedIds = reconciliation.ConflictedLoadIds.ToList();
        var settledIds = new HashSet<Guid>(replayedIds.Concat(conflictedIds));
        var sessionLoads = _workflowService.CurrentSession?.Loads;
        var conflictedLoads = new List<Model_ReceivingLoad>();

        if (sessionLoads is not null && settledIds.Count > 0)
        {
            conflictedLoads.AddRange(
                sessionLoads.Where(load => conflictedIds.Contains(load.LoadID))
            );

            foreach (var settled in sessionLoads.Where(load => settledIds.Contains(load.LoadID)).ToList())
            {
                sessionLoads.Remove(settled);
            }
        }

        _uncertainSubmittedLoads = null;

        return new RetryPreparation
        {
            SkipSubmission = (sessionLoads?.Count ?? 0) == 0,
            ReconciledReplayedLoadIds = replayedIds,
            ReconciledConflictedLoadIds = conflictedIds,
            ConflictedLoadsToRestore = conflictedLoads,
        };
    }

    private static Model_SaveResult CreateUncertainFailureResult() =>
        new()
        {
            Success = false,
            DatabaseSuccess = false,
            ReceiptSaveResult = new Model_ReceivingReceiptSaveResult { IsUncertain = true },
        };

    private static Model_SaveResult CreateReconciledOnlySaveResult(RetryPreparation retry)
    {
        var receipt = new Model_ReceivingReceiptSaveResult
        {
            ReplayedLoadIds = retry.ReconciledReplayedLoadIds,
            ConflictedLoadIds = retry.ReconciledConflictedLoadIds,
        };
        var success = receipt.IsSuccess;

        return new Model_SaveResult
        {
            Success = success,
            DatabaseSuccess = success,
            LabelQueueSuccess = success,
            ArchiveQueueSuccess = success,
            LoadsSaved = receipt.ConfirmedLoadIds.Count,
            ReceiptSaveResult = receipt,
        };
    }

    private static Model_SaveResult MergeReconciledOutcome(
        Model_SaveResult retryResult,
        RetryPreparation retry
    )
    {
        if (
            retry.ReconciledReplayedLoadIds.Count == 0
            && retry.ReconciledConflictedLoadIds.Count == 0
        )
        {
            return retryResult;
        }

        var retryReceipt = retryResult.ReceiptSaveResult ?? new Model_ReceivingReceiptSaveResult();
        var receipt = new Model_ReceivingReceiptSaveResult
        {
            InsertedLoadIds = retryReceipt.InsertedLoadIds,
            ReplayedLoadIds = retry
                .ReconciledReplayedLoadIds.Concat(retryReceipt.ReplayedLoadIds)
                .Distinct()
                .ToList(),
            ConflictedLoadIds = retry
                .ReconciledConflictedLoadIds.Concat(retryReceipt.ConflictedLoadIds)
                .Distinct()
                .ToList(),
            UnresolvedMarkingLoadIds = retryReceipt.UnresolvedMarkingLoadIds,
            Failure = retryReceipt.Failure,
            IsUncertain = retryReceipt.IsUncertain,
        };
        var success =
            retryResult.Success
            && !receipt.HasConflicts
            && !receipt.IsUncertain
            && !receipt.HasFailure;
        var confirmedCount = receipt.ConfirmedLoadIds.Count;

        return new Model_SaveResult
        {
            Success = success,
            DatabaseSuccess = success,
            LabelQueueSuccess = success,
            ArchiveQueueSuccess = retryResult.ArchiveQueueSuccess || success,
            LabelQueuePath = retryResult.LabelQueuePath,
            ArchiveQueuePath = retryResult.ArchiveQueuePath,
            LoadsSaved = Math.Max(retryResult.LoadsSaved, confirmedCount),
            Errors = retryResult.Errors,
            Warnings = retryResult.Warnings,
            ErrorMessage = retryResult.ErrorMessage,
            DatabaseErrorMessage = retryResult.DatabaseErrorMessage,
            LabelDataErrorMessage = retryResult.LabelDataErrorMessage,
            ReceiptSaveResult = receipt,
        };
    }

    private static IReadOnlyList<Model_ReceivingLoad> SelectConfirmedLoads(
        Model_SaveResult saveResult,
        IReadOnlyList<Model_ReceivingLoad> submittedLoads
    )
    {
        var receipt = saveResult.ReceiptSaveResult;
        if (receipt is null)
        {
            return submittedLoads;
        }

        var confirmedIds = receipt.ConfirmedLoadIds.ToHashSet();
        return submittedLoads.Where(load => confirmedIds.Contains(load.LoadID)).ToList();
    }

    private void RestoreLoadsToSession(IReadOnlyList<Model_ReceivingLoad> conflictedLoads)
    {
        if (conflictedLoads.Count == 0)
        {
            return;
        }

        var sessionLoads = _workflowService.CurrentSession?.Loads;
        if (sessionLoads is null)
        {
            return;
        }

        foreach (var load in conflictedLoads)
        {
            if (!sessionLoads.Contains(load))
            {
                sessionLoads.Add(load);
            }
        }
    }

    /// <summary>
    /// Keeps the draft, returns the workflow to the step the save started from and shows a safe
    /// message. The completion screen is never reached from here (FR-016).
    /// </summary>
    private async Task CompleteFailedSaveAsync(Model_SaveResult saveResult)
    {
        LastSaveResult = saveResult;
        _labelsFromLastSave = (Model_ReceivingLoad[])[];
        SetReceiptScope(0);
        PrintControl.SetSurfaceItem(LotCodeCardsChoice, false);

        if (_workflowService.CurrentStep != _originStep)
        {
            _workflowService.GoToStep(_originStep);
        }

        var message = ResolveFailureMessage(saveResult);
        if (!string.IsNullOrWhiteSpace(message))
        {
            await _errorHandler.HandleErrorAsync(message, Enum_ErrorSeverity.Error);
        }
    }

    private static string ResolveFailureMessage(Model_SaveResult? saveResult)
    {
        if (
            saveResult?.ReceiptSaveResult?.Failure is
            { OperatorMessage: { Length: > 0 } failureMessage }
        )
        {
            return failureMessage;
        }

        if (saveResult?.Errors is { Count: > 0 } errors)
        {
            return string.Join("\n", errors);
        }

        if (saveResult?.Warnings is { Count: > 0 } warnings)
        {
            return string.Join("\n", warnings);
        }

        return "The receipt was not saved. Select Save to retry.";
    }

    private void RefreshCompletionEstimate(
        IReadOnlyList<Model_ReceivingLoad> loads,
        IReadOnlyDictionary<string, Model_ReceivingPackageAverage> averages
    )
    {
        if (_packageEstimateService is null || loads.Count == 0)
        {
            CompletionEstimateText = string.Empty;
            return;
        }

        try
        {
            var estimates = _packageEstimateService.BuildTransactionEstimates(loads, averages);
            var template = string.IsNullOrWhiteSpace(CompletionEstimateLineFormatText)
                ? "{0}: avg {1} per {2} (incl. this receipt), {3} still expected"
                : CompletionEstimateLineFormatText;
            var lines = new List<string>();

            foreach (var estimate in estimates)
            {
                var packageUnit = Helper_ReceivingPackageEstimate.GetPackageUnit(
                    estimate.PackageTypeName,
                    estimate.PartID,
                    1
                );
                lines.Add(
                    string.Format(
                        CultureInfo.CurrentCulture,
                        template,
                        estimate.PartID,
                        Helper_ReceivingPackageEstimate.FormatAverage(estimate),
                        packageUnit,
                        Helper_ReceivingPackageEstimate.FormatExpectedCount(estimate)
                    )
                );
            }

            CompletionEstimateText = string.Join(Environment.NewLine, lines);
        }
        catch (Exception ex)
        {
            _logger.LogWarning($"Receiving completion estimate could not be built: {ex.Message}");
            CompletionEstimateText = string.Empty;
        }
    }

    /// <summary>
    /// Optional finish-page action: opens the receiving label file the operator configured, so the
    /// labels queued by the save can be printed without leaving the workflow.
    /// </summary>
    [RelayCommand]
    private Task PrintLabelsAsync() =>
        OpenLabelAsync(_labelPathResolver.ResolveAsync, "Receiving Label");

    /// <summary>
    /// Set by the view's code-behind so a print action can parent its print preview to the app window
    /// without the ViewModel taking a dependency on UI types.
    /// </summary>
    public Func<IntPtr>? GetWindowHandle { get; set; }

    /// <summary>The one print control the finish page hosts: ordinary print, preview and this page's labels.</summary>
    public ViewModel_Shared_PrintControl PrintControl { get; }

    /// <summary>
    /// What the queue holds under each name, so a panel can show this receipt's labels beside the shared
    /// queue's without ever adding them up (FR-067, FR-068).
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ReceiptScopeText))]
    [NotifyPropertyChangedFor(nameof(HasReceiptScopeText))]
    public partial Model_ReceivingQueueScopeCounts QueueScopeCounts { get; set; } = Model_ReceivingQueueScopeCounts.Empty;

    /// <summary>The named scope with its count, for the queue panel.</summary>
    public string ReceiptScopeText => QueueScopeCounts.ThisReceiptText;

    /// <summary>True when the receipt has labels, so the panel has a number to show.</summary>
    public bool HasReceiptScopeText => QueueScopeCounts.HasThisReceipt;

    /// <summary>
    /// Keeps the print control's scope and the panel's receipt count in step, so the two can never name
    /// different numbers for the same receipt.
    /// </summary>
    /// <param name="count">How many labels the last save queued.</param>
    private void SetReceiptScope(int count)
    {
        PrintControl.UpdateScope(count);
        QueueScopeCounts = QueueScopeCounts with { ThisReceipt = count };
    }

    private const string MiniLabelActionKey = "mini-receiving-label";

    private const string MasterLabelActionKey = "master-label";

    private const string LotCodeCardsActionKey = "lot-code-cards";

    /// <summary>
    /// Prints this receipt's labels through the application's own layout and answers with the shared job
    /// result, so the print control's strip reports the same thing wherever the action is started.
    /// </summary>
    /// <returns>The job's result; a refused job names the reason and sent nothing.</returns>
    internal async Task<Model_PrintJobResult> PrintReceiptLabelsAsync()
    {
        if (_labelPrinting is null)
        {
            return Refused(
                "The application label printer is not available. Print the labels through LabelView instead."
            );
        }

        if (_labelsFromLastSave.Count == 0 && (_workflowService.CurrentSession?.Loads.Count ?? 0) > 0)
        {
            await PerformSaveAsync();
            SetReceiptScope(_labelsFromLastSave.Count);
        }

        var loads = _labelsFromLastSave;

        if (loads.Count == 0)
        {
            return Refused("There are no queued labels to print. Save the loads first.");
        }

        try
        {
            return await PrintWithStatusAsync(
                "Preparing receiving labels",
                async (progress, previewWindowShown) =>
                {
                    progress?.Report(
                        new Model_SharedProgressStatus(
                            "Reading the lot and welded-coil lists…",
                            $"{loads.Count} saved row(s) are being turned into tags."
                        )
                    );

                    // The two lists are independent reads, so they overlap: the receipt's tags wait once
                    // for both, not twice.
                    var lotMarkingParts = ReadEnabledLotMarkingPartsAsync();
                    var weldedParts = ReadWeldedCoilPartsAsync();

                    var tags = Helper_ReceivingLabelContent.Build(
                        loads,
                        await lotMarkingParts,
                        await weldedParts
                    );

                    progress?.Report(
                        new Model_SharedProgressStatus(
                            "Looking up scrap types in Infor Visual…",
                            "One read per part, looked up together."
                        )
                    );

                    tags = await Helper_ReceivingLabelScrapType.ApplyAsync(_inforVisual, tags);

                    _logger.LogInfo(
                        $"Receiving: showing {tags.Count} label(s) from the receipt that was just saved for printing."
                    );

                    return await _labelPrinting.PreviewReceivingLabelsAsync(
                        tags,
                        GetWindowHandle?.Invoke() ?? IntPtr.Zero,
                        progress: progress,
                        previewWindowShown: previewWindowShown
                    );
                }
            );
        }
        catch (Exception ex)
        {
            _errorHandler.HandleException(
                ex,
                Enum_ErrorSeverity.Medium,
                nameof(PrintReceiptLabelsAsync),
                nameof(ViewModel_Receiving_Workflow)
            );

            return new Model_PrintJobResult
            {
                JobId = Guid.NewGuid().ToString("N"),
                Outcome = Enum_PrintJobOutcome.Failed,
                Message = ex.Message,
            };
        }
    }

    /// <summary>
    /// Runs one finish-page print with the shared status window over it: the window opens before the work
    /// starts, shows each step as the work reports it, and closes as soon as the preview is on screen
    /// (or as soon as the job is refused, when no preview opens at all). A module with no status service,
    /// such as a headless test, simply runs the work.
    /// </summary>
    /// <param name="title">What the status window calls the work.</param>
    /// <param name="work">
    /// The work, given the reporter and the callback that says the preview window is on screen.
    /// </param>
    /// <returns>The job's result.</returns>
    private async Task<Model_PrintJobResult> PrintWithStatusAsync(
        string title,
        Func<IProgress<Model_SharedProgressStatus>?, Action?, Task<Model_PrintJobResult>> work,
        IntPtr? ownerWindowHandle = null
    )
    {
        ArgumentNullException.ThrowIfNull(work);

        if (_progressStatus is null)
        {
            return await work(null, null);
        }

        var owner = ownerWindowHandle ?? GetWindowHandle?.Invoke() ?? IntPtr.Zero;
        var session = await _progressStatus.ShowAsync(title, owner);
        var previewShown = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously
        );

        try
        {
            var preview = work(session, () => previewShown.TrySetResult());

            // Either the preview opens, which is when the status window has done its job, or the work
            // finishes without one (a refusal), which is also when the window should go. Close the
            // status window before waiting for the preview to close; disposing twice is harmless.
            await Task.WhenAny(preview, previewShown.Task);
            await session.DisposeAsync();

            return await preview;
        }
        finally
        {
            await session.DisposeAsync();
        }
    }

    private static Model_PrintJobResult Refused(string reason) =>        new()
        {
            JobId = Guid.NewGuid().ToString("N"),
            Outcome = Enum_PrintJobOutcome.Refused,
            Message = reason,
        };

    /// <summary>
    /// Repeats the receiving job that went out last, from the tags and setup the label service kept, so a
    /// repeat sends exactly what the first job sent and never reads the queue again (FR-057, FR-058).
    /// </summary>
    /// <returns>The job's result.</returns>
    private Task<Model_PrintJobResult> RepeatReceiptLabelsAsync() =>
        _labelPrinting is null
            ? Task.FromResult(
                Refused(
                    "The application label printer is not available. Print the labels through LabelView instead."
                )
            )
            : _labelPrinting.PrintRetainedJobAsync(GetWindowHandle?.Invoke() ?? IntPtr.Zero);

    /// <summary>Runs one of the finish page's own menu items, named by its action key.</summary>
    private async Task RunPrintControlSurfaceActionAsync(string actionKey)
    {
        switch (actionKey)
        {
            case MiniLabelActionKey:
                await OpenMiniReceivingLabelAsync();
                break;

            case MasterLabelActionKey:
                await OpenMasterLabelDialogAsync();
                break;

            case LotCodeCardsActionKey:
                await ShowReceiptLotCodeCardsAsync();
                break;
        }
    }

    /// <summary>
    /// The choice the print window offers when this receipt's part takes a lot code: the marked lots are
    /// cut out as cards, on their own page of the same window as the tags they belong to.
    /// </summary>
    private static Model_PrintControlItem LotCodeCardsChoice =>
        new(
            "Print Lot Code Cards",
            LotCodeCardsActionKey,
            IsPrimaryAction: false
        );

    /// <summary>
    /// Offers or withdraws the lot code card page as the receipt changes, so a receipt whose part needs
    /// no marking never shows a card page and one that does always has it.
    /// </summary>
    /// <param name="loads">The loads the last save wrote.</param>
    /// <param name="enabledLotMarkingParts">
    /// The part numbers that still receive a lot code, or <c>null</c> when that list could not be read.
    /// </param>
    private void SetLotCodeCardsOffered(
        IReadOnlyList<Model_ReceivingLoad> loads,
        IReadOnlySet<string>? enabledLotMarkingParts
    ) =>
        PrintControl.SetSurfaceItem(
            LotCodeCardsChoice,
            loads.Any(load => NeedsLotCodeCard(load, enabledLotMarkingParts))
        );

    /// <summary>
    /// Whether one load's lot needs a card: it has a lot number and a shape code, which is the one rule the
    /// saved-label control uses, and its part still receives a marking.
    /// </summary>
    private static bool NeedsLotCodeCard(
        Model_ReceivingLoad load,
        IReadOnlySet<string>? enabledLotMarkingParts
    ) =>
        !string.IsNullOrWhiteSpace(load.HeatLotNumber)
        && !string.IsNullOrWhiteSpace(load.HeatShapeCode)
        && (
            enabledLotMarkingParts is null
            || enabledLotMarkingParts.Contains(load.PartID?.Trim() ?? string.Empty)
        );

    /// <summary>
    /// Opens the lot code card window for this receipt's loads, so the marked lots can be cut out without
    /// leaving the print window. The cards are the ones this receipt's tags name.
    /// </summary>
    private async Task ShowReceiptLotCodeCardsAsync()
    {
        if (_lotCodeCardsWindowFactory is null)
        {
            ShowStatus(
                "The lot code card window is not available. Print the cards through LabelView instead.",
                InfoBarSeverity.Warning
            );
            return;
        }

        if (_labelsFromLastSave.Count == 0)
        {
            ShowStatus(
                "There are no queued labels to make cards for. Save the loads first.",
                InfoBarSeverity.Warning
            );
            return;
        }

        var window = _lotCodeCardsWindowFactory();

        await window.ShowAsync(
            _labelsFromLastSave,
            GetWindowHandle?.Invoke() ?? IntPtr.Zero,
            await ReadEnabledLotMarkingPartsAsync()
        );
    }

    [RelayCommand]
    private Task OpenMiniReceivingLabelAsync() => PrintMiniReceivingLabelsAsync();

    /// <summary>
    /// Prints this receipt's tags on the miniature receiving label through the one preview. The labels
    /// are the ones the save created, so the small tag and the full tag always describe the same receipt.
    /// </summary>
    private async Task PrintMiniReceivingLabelsAsync()
    {
        if (_labelPrinting is null)
        {
            ShowStatus(
                "The application label printer is not available. Print the mini label through LabelView instead.",
                InfoBarSeverity.Warning
            );
            return;
        }

        if (_labelsFromLastSave.Count == 0 && (_workflowService.CurrentSession?.Loads.Count ?? 0) > 0)
        {
            await PerformSaveAsync();
            SetReceiptScope(_labelsFromLastSave.Count);
        }

        if (_labelsFromLastSave.Count == 0)
        {
            ShowStatus(
                "There are no queued labels to print. Save the loads first.",
                InfoBarSeverity.Warning
            );
            return;
        }

        try
        {
            var result = await PrintWithStatusAsync(
                "Preparing mini receiving labels",
                async (progress, previewWindowShown) =>
                {
                    progress?.Report(
                        new Model_SharedProgressStatus(
                            "Reading the lot and welded-coil lists…",
                            $"{_labelsFromLastSave.Count} saved row(s) are being turned into tags."
                        )
                    );

                    var lotMarkingParts = ReadEnabledLotMarkingPartsAsync();
                    var weldedParts = ReadWeldedCoilPartsAsync();

                    var tags = Helper_ReceivingLabelContent.Build(
                        _labelsFromLastSave,
                        await lotMarkingParts,
                        await weldedParts
                    );

                    progress?.Report(
                        new Model_SharedProgressStatus(
                            "Looking up scrap types in Infor Visual…",
                            "One read per part, looked up together."
                        )
                    );

                    tags = await Helper_ReceivingLabelScrapType.ApplyAsync(_inforVisual, tags);

                    return await _labelPrinting!.PreviewReceivingMiniLabelsAsync(
                        tags,
                        GetWindowHandle?.Invoke() ?? IntPtr.Zero,
                        progress: progress,
                        previewWindowShown: previewWindowShown
                    );
                }
            );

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
            _errorHandler.HandleException(
                ex,
                Enum_ErrorSeverity.Medium,
                nameof(PrintMiniReceivingLabelsAsync),
                nameof(ViewModel_Receiving_Workflow)
            );
        }
    }

    [RelayCommand]
    private async Task OpenMasterLabelDialogAsync()
    {
        if (_masterLabelDialogFactory is null || _mysqlService is null || _labelPathResolver is null)
        {
            return;
        }

        try
        {
            var dialog = _masterLabelDialogFactory();
            var operatorEmployeeNumber = _sessionManager.CurrentSession?.User?.EmployeeNumber ?? 0;
            if (operatorEmployeeNumber <= 0)
            {
                ShowStatus(
                    "No signed-in operator. Sign in before printing a master label.",
                    InfoBarSeverity.Warning
                );
                return;
            }

            var operatorName =
                _sessionManager.CurrentSession?.User?.WindowsUsername ?? Environment.UserName;

            var rowsResult = await _mysqlService.GetCurrentLabelDataAsync();
            if (!rowsResult.IsSuccess)
            {
                ShowStatus(
                    $"Could not load label rows: {rowsResult.ErrorMessage}",
                    InfoBarSeverity.Error
                );
                return;
            }

            var rows = (rowsResult.Data ?? new List<Model_ReceivingLoad>())
                .Where(load => load.EmployeeNumber == operatorEmployeeNumber)
                .Select(
                    load =>
                        new Model_MasterLabelSourceRow
                        {
                            Module = "Receiving",
                            SourceRowId = load.LoadID.ToString(),
                            LoadNumber = load.LoadNumber.ToString(),
                            WeightQuantity = load.WeightQuantity,
                            PackageTypeName = load.PackageTypeDisplayName,
                            PackagesPerLoad = load.PackagesPerLoad,
                            WeightPerPackage = load.WeightPerPackage,
                            UnitOfMeasure = load.UnitOfMeasure,
                            HeatLotNumber = load.HeatLotNumber,
                            InitialLocation = load.InitialLocation,
                            PoNumber = load.PoNumber ?? string.Empty,
                            PartId = load.PartID,
                            Location = load.InitialLocation,
                            WorkDate = DateOnly.FromDateTime(load.ReceivedDate),
                            OperatorEmployeeNumber = load.EmployeeNumber,
                        }
                )
                .ToList();

            var masterLabelPath = await _masterLabelPathResolver!.ResolveAsync(
                Helper_MasterLabelPathRequest.ForReceiving()
            );

            await dialog.ShowAsync(
                "Receiving",
                operatorEmployeeNumber,
                operatorName,
                rows,
                masterLabelPath,
                LoadMasterLabelHistoryAsync,
                LoadMasterLabelPartSuggestionsAsync,
                weldedPartsLoader: ReadWeldedCoilPartsAsync
            );

            if (dialog.ViewModel.WantsLabelPathSettings)
            {
                await RedirectToSettingsPageAsync(
                    typeof(Module_Settings.Receiving.Views.View_Settings_Receiving_LabelPaths),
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
                nameof(ViewModel_Receiving_Workflow)
            );
        }
    }

    /// <summary>
    /// Opens the blank label selection window and prints the chosen count on the selected label layout.
    /// </summary>
    [RelayCommand]
    private async Task OpenBlankLabelDialogAsync()
    {
        if (_labelPrinting is null)
        {
            ShowStatus(
                "The application label printer is not available. Print the blank label through LabelView instead.",
                InfoBarSeverity.Warning
            );
            return;
        }

        var xamlRoot = _windowService.GetXamlRoot();
        if (xamlRoot == null)
        {
            _logger.LogError("Cannot show blank label dialog: XamlRoot is null");
            await _errorHandler.HandleErrorAsync("Unable to display dialog", Enum_ErrorSeverity.Error);
            return;
        }

        var dialogViewModel = new ViewModel_Receiving_BlankLabelDialog();
        var dialog = new Dialog_Receiving_BlankLabel(dialogViewModel) { XamlRoot = xamlRoot };
        var result = await dialog.ShowAsync();
        if (result != ContentDialogResult.Primary)
        {
            return;
        }

        var printResult = await PrintBlankLabelsAsync(
            dialogViewModel.BlankLabelType,
            dialogViewModel.NumberOfLabels
        );

        ShowStatus(
            Helper_SharedPrintResultText.Describe(printResult),
            printResult.Outcome == Enum_PrintJobOutcome.Sent
                ? InfoBarSeverity.Success
                : printResult.Outcome == Enum_PrintJobOutcome.Cancelled
                    ? InfoBarSeverity.Informational
                    : InfoBarSeverity.Warning
        );
    }

    /// <summary>
    /// Prints blank writable labels through the one preview. Exposed for the shell command and for tests
    /// that exercise the print path without opening the selection window.
    /// </summary>
    /// <param name="blankLabelType">The label type selected or typed by the operator.</param>
    /// <param name="numberOfLabels">How many blank labels to print.</param>
    /// <returns>The job's result; a refused job names the reason and sent nothing.</returns>
    public async Task<Model_PrintJobResult> PrintBlankLabelsAsync(
        string? blankLabelType,
        int numberOfLabels
    )
    {
        if (_labelPrinting is null)
        {
            return Refused(
                "The application label printer is not available. Print the blank label through LabelView instead."
            );
        }

        if (numberOfLabels < 1)
        {
            return Refused("Choose at least one blank label to print.");
        }

        try
        {
            return await PrintWithStatusAsync(
                "Preparing blank labels",
                (progress, previewWindowShown) =>
                    _labelPrinting.PreviewBlankLabelsAsync(
                        blankLabelType ?? string.Empty,
                        numberOfLabels,
                        GetWindowHandle?.Invoke() ?? IntPtr.Zero,
                        progress: progress,
                        previewWindowShown: previewWindowShown
                    )
            );
        }
        catch (Exception ex)
        {
            _errorHandler.HandleException(
                ex,
                Enum_ErrorSeverity.Medium,
                nameof(PrintBlankLabelsAsync),
                nameof(ViewModel_Receiving_Workflow)
            );

            return new Model_PrintJobResult
            {
                JobId = Guid.NewGuid().ToString("N"),
                Outcome = Enum_PrintJobOutcome.Failed,
                Message = ex.Message,
            };
        }
    }

    /// <summary>
    /// Opens the print control for the labels currently saved on the receiving label data table, so rows
    /// that were already saved can be printed again without touching the queue.
    /// </summary>
    /// <returns>A task that completes when the control has been closed.</returns>
    [RelayCommand]
    private async Task PrintSavedLabelsAsync()
    {
        if (_savedLabelsDialogFactory is null || _mysqlService is null || _labelPrinting is null)
        {
            ShowStatus(
                "The saved label control is not available. Print the labels through LabelView instead.",
                InfoBarSeverity.Warning
            );
            return;
        }

        try
        {
            var dialog = _savedLabelsDialogFactory();

            await dialog.ShowAsync(
                "Receiving",
                offersMiniLabel: true,
                LoadSavedLabelRowsAsync,
                PrintSavedLabelRowsWithStatusAsync,
                ShowLotCodeCardsAsync,
                GetWindowHandle?.Invoke() ?? IntPtr.Zero
            );
        }
        catch (Exception ex)
        {
            _errorHandler.HandleException(
                ex,
                Enum_ErrorSeverity.Medium,
                nameof(PrintSavedLabelsAsync),
                nameof(ViewModel_Receiving_Workflow)
            );
        }
    }

    /// <summary>
    /// Reads the lot-marking tool's enabled part list, or <c>null</c> when it cannot be read. A list that
    /// cannot be read leaves every tag printing the marking its row carries, because hiding a lot code on a
    /// failed read would be worse than printing one that is still valid.
    /// </summary>
    private async Task<IReadOnlySet<string>?> ReadEnabledLotMarkingPartsAsync()
    {
        if (_mysqlService is null)
        {
            return null;
        }

        var result = await _mysqlService.GetLotMarkingEnabledPartsAsync();

        if (!result.IsSuccess)
        {
            _logger.LogWarning(
                $"The lot-marking enabled part list could not be read, so tags print the markings their rows carry: {result.ErrorMessage}",
                nameof(ViewModel_Receiving_Workflow)
            );

            return null;
        }

        return result.Data;
    }

    /// <summary>
    /// Reads the welded-coil list, or <c>null</c> when it cannot be read. An unreadable list prints the
    /// company logo, because the weld graphic is an instruction to the material handler: it is only printed
    /// for a part the list names.
    /// </summary>
    private async Task<IReadOnlySet<string>?> ReadWeldedCoilPartsAsync()
    {
        if (_mysqlService is null)
        {
            return null;
        }

        var result = await _mysqlService.GetWeldedCoilPartsAsync();

        if (result is not { IsSuccess: true, Data: not null })
        {
            _logger.LogWarning(
                "The welded coil list could not be read, so tags print the company logo.",
                nameof(ViewModel_Receiving_Workflow)
            );

            return null;
        }

        return result.Data;
    }

    /// <summary>Reads the rows currently saved on the receiving label data table.</summary>
    private async Task<IReadOnlyList<Model_PrintSavedLabelRow>> LoadSavedLabelRowsAsync(
        System.Threading.CancellationToken cancellationToken
    )
    {
        var result = await _mysqlService!.GetCurrentLabelDataAsync();

        if (!result.IsSuccess)
        {
            throw new InvalidOperationException(result.ErrorMessage);
        }

        _savedLabelRows = result.Data ?? [];

        // A part taken off the lot-marking list keeps the shape code it was saved with, so the list is read
        // here too: a disabled part's label prints no lot code, and its row offers no cards.
        var enabledParts = await ReadEnabledLotMarkingPartsAsync();

        return _savedLabelRows
            .Select(load => new Model_PrintSavedLabelRow
            {
                SourceRowId = load.LoadID.ToString(),
                LabelNumber = load.LoadNumber.ToString(),
                PartId = load.PartID,
                VendorName = load.PoVendor ?? string.Empty,
                Quantity = load.WeightQuantity,
                Location = load.InitialLocation,
                PoNumber = load.PoNumber ?? string.Empty,
                HeatLotNumber = load.HeatLotNumber ?? string.Empty,
                PackageTypeName = load.PackageTypeName ?? string.Empty,
                PackagesPerLoad = load.PackagesPerLoad,
                WeightPerPackage = load.WeightPerPackage,
                UnitOfMeasure = load.UnitOfMeasure ?? string.Empty,
                WorkDate = DateOnly.FromDateTime(load.ReceivedDate),
                GroupKey = load.BatchKey,
                GroupTimestamp = load.CreatedAt ?? load.ReceivedDate,
                OperatorEmployeeNumber = load.EmployeeNumber,

                // A row needs cards when its lot carries a marking and its part still gets one: the shape
                // code says the lot was marked, and the enabled list says that part is still marked.
                RequiresLotCode =
                    !string.IsNullOrWhiteSpace(load.HeatLotNumber)
                    && !string.IsNullOrWhiteSpace(load.HeatShapeCode)
                    && (
                        enabledParts is null
                        || enabledParts.Contains(load.PartID?.Trim() ?? string.Empty)
                    ),
            })
            .ToList();
    }

    /// <summary>
    /// Opens the lot code card window for the rows the operator ticked, so the marked lots can be cut out
    /// without leaving the print control.
    /// </summary>
    /// <param name="rows">The rows ticked in the print control.</param>
    /// <returns>A task that completes when the card window has closed.</returns>
    private async Task ShowLotCodeCardsAsync(IReadOnlyList<Model_PrintSavedLabelRow> rows)
    {
        if (_lotCodeCardsWindowFactory is null)
        {
            ShowStatus(
                "The lot code card window is not available. Print the cards through LabelView instead.",
                InfoBarSeverity.Warning
            );
            return;
        }

        var chosen = rows.Select(row => row.SourceRowId).ToHashSet(StringComparer.Ordinal);
        var loads = _savedLabelRows
            .Where(load => chosen.Contains(load.LoadID.ToString()))
            .ToList();

        if (loads.Count == 0)
        {
            ShowStatus("No saved row matched what was ticked, so there are no cards.", InfoBarSeverity.Warning);
            return;
        }

        var window = _lotCodeCardsWindowFactory();

        await window.ShowAsync(
            loads,
            GetWindowHandle?.Invoke() ?? IntPtr.Zero,
            await ReadEnabledLotMarkingPartsAsync()
        );
    }

    private Task<Model_PrintJobResult> PrintSavedLabelRowsWithStatusAsync(
        IReadOnlyList<Model_PrintSavedLabelRow> rows,
        bool isMini,
        IntPtr ownerWindowHandle
    ) =>
        PrintWithStatusAsync(
            "Preparing saved labels",
            (progress, previewWindowShown) =>
                PrintSavedLabelRowsAsync(
                    rows,
                    isMini,
                    ownerWindowHandle,
                    progress,
                    previewWindowShown
                ),
            ownerWindowHandle
        );

    /// <summary>
    /// Prints the ticked saved rows on the receiving label, or its miniature, through the one preview.
    /// </summary>
    private async Task<Model_PrintJobResult> PrintSavedLabelRowsAsync(
        IReadOnlyList<Model_PrintSavedLabelRow> rows,
        bool isMini,
        IntPtr ownerWindowHandle,
        IProgress<Model_SharedProgressStatus>? progress = null,
        Action? previewWindowShown = null
    )
    {
        var chosen = rows.Select(row => row.SourceRowId).ToHashSet(StringComparer.Ordinal);
        var loads = _savedLabelRows
            .Where(load => chosen.Contains(load.LoadID.ToString()))
            .ToList();

        if (loads.Count == 0)
        {
            return Refused("No saved row matched what was ticked, so nothing was printed.");
        }

        progress?.Report(
            new Model_SharedProgressStatus(
                "Reading the lot and welded-coil lists…",
                $"{loads.Count} saved row(s) are being turned into tags."
            )
        );

        var lotMarkingParts = ReadEnabledLotMarkingPartsAsync();
        var weldedParts = ReadWeldedCoilPartsAsync();

        var tags = Helper_ReceivingLabelContent.Build(
            loads,
            await lotMarkingParts,
            await weldedParts
        );

        if (_inforVisual is not null)
        {
            progress?.Report(
                new Model_SharedProgressStatus(
                    "Looking up scrap types in Infor Visual…",
                    "One read per part, looked up together."
                )
            );

            tags = await Helper_ReceivingLabelScrapType.ApplyAsync(_inforVisual, tags);
        }

        // The saved-label window hands over its own handle, so the preview is modal over the rows rather
        // than over the page behind them; a caller with no window falls back to this page's own.
        var owner =
            ownerWindowHandle != IntPtr.Zero
                ? ownerWindowHandle
                : GetWindowHandle?.Invoke() ?? IntPtr.Zero;

        return isMini
            ? await _labelPrinting!.PreviewReceivingMiniLabelsAsync(
                tags,
                owner,
                progress: progress,
                previewWindowShown: previewWindowShown
            )
            : await _labelPrinting!.PreviewReceivingLabelsAsync(
                tags,
                owner,
                progress: progress,
                previewWindowShown: previewWindowShown
            );
    }

    /// <summary>
    /// Supplies archived receiving rows to the master label dialog. A failed read throws, so the
    /// dialog reports why instead of presenting an empty range as "no rows matched".
    /// </summary>
    private async Task<IReadOnlyList<Model_MasterLabelSourceRow>> LoadMasterLabelHistoryAsync(
        DateOnly from,
        DateOnly to,
        string? partId
    )
    {
        var result = await _mysqlService!.GetMasterLabelHistoryAsync(from, to, partId);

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
        var result = await _mysqlService!.GetMasterLabelPartSuggestionsAsync(from, to);

        return result.IsSuccess ? result.Data ?? new List<string>() : new List<string>();
    }

    [RelayCommand]
    private async Task StartNewEntryAsync()
    {
        // The reset clears the flow flag and announces its own step, which overwrites the
        // remembered starting point, so the door the clerk just came through is read first.
        var targetStep = _workflowService.IsByReceiverFlow
            ? Enum_ReceivingWorkflowStep.ReceiverSelection
            : _startNewEntryStep;

        await _workflowService.ResetWorkflowAsync();
        _workflowService.GoToStep(targetStep);
    }

    // The strip binds this command with no parameter, and a command that takes a value type
    // reports CanExecute(null) as false, which would leave the button disabled forever. Keeping
    // a parameterless command is what lets the strip enable it from CanClearLabelData alone.
    [RelayCommand]
    private Task ResetLabelDataAsync() => ResetLabelDataCoreAsync(clearAllRows: false);

    /// <summary>Clears the active label data and the archive queue as well.</summary>
    [RelayCommand]
    private Task ResetLabelDataAllAsync() => ResetLabelDataCoreAsync(clearAllRows: true);

    private async Task ResetLabelDataCoreAsync(bool clearAllRows)
    {
        var xamlRoot = _windowService.GetXamlRoot();
        if (xamlRoot == null)
        {
            _logger.LogError("Cannot show dialog: XamlRoot is null");
            await _errorHandler.HandleErrorAsync(
                await _receivingSettings.GetStringAsync(
                    ReceivingSettingsKeys.Messages.ErrorUnableToDisplayDialog
                ),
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
        if (_mysqlService is null)
        {
            previewNotice =
                "Queued rows could not be previewed. Clearing still archives every row in scope.";
        }
        else
        {
            var rowsResult = await _mysqlService.GetCurrentLabelDataAsync();
            if (rowsResult.IsSuccess && rowsResult.Data is not null)
            {
                items = Helper_ReceivingClearLabelData.BuildItems(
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
            title: await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.Workflow.ResetLabelDataDialogTitle
            ),
            message: await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.Workflow.ResetLabelDataDialogContent
            ),
            confirmText: await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.Workflow.ResetLabelDataDialogDelete
            ),
            cancelText: await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.Workflow.ResetLabelDataDialogCancel
            ),
            clearAllRowsRequested: clearAllRows,
            hasClearAllAccess: hasClearAllAccess,
            items: items,
            notice: previewNotice
        );

        var dialog = new View_Shared_ClearLabelDataDialog(request) { XamlRoot = xamlRoot };

        var result = await dialog.ShowAsync();
        if (result == ContentDialogResult.Primary)
        {
            // Clear active label data by moving it to history.
            var deleteResult = await _workflowService.ResetLabelDataAsync(effectiveClearAllRows);
            if (deleteResult.LabelQueueCleared || deleteResult.ArchiveQueueCleared)
            {
                foreach (
                    var editModeViewModel in _viewModelRegistry.GetViewModels<ViewModel_Receiving_EditMode>()
                )
                {
                    editModeViewModel.HandleCurrentLabelQueueCleared();
                }

                ShowStatus(
                    await _receivingSettings.GetStringAsync(
                        ReceivingSettingsKeys.Workflow.StatusLabelDataClearedSuccess
                    ),
                    InfoBarSeverity.Success
                );
                await RefreshClearLabelDataAvailabilityAsync();
            }
            else
            {
                ShowStatus(
                    deleteResult.ArchiveQueueError
                        ?? deleteResult.LabelQueueError
                        ?? await _receivingSettings.GetStringAsync(
                            ReceivingSettingsKeys.Workflow.StatusLabelDataClearedFailed
                        ),
                    InfoBarSeverity.Warning
                );
            }
        }
    }

    [RelayCommand(CanExecute = nameof(CanGoToPreviousStep))]
    private void PreviousStep()
    {
        var result = _workflowService.GoToPreviousStep();
    }

    private async Task OpenLabelAsync(Func<Task<string>> resolveLabelPath, string labelName)
    {
        var executablePath = await _labelViewLauncher.ResolveExecutablePathAsync();
        if (string.IsNullOrWhiteSpace(executablePath))
        {
            await RedirectToSettingsPageAsync(
                typeof(Module_Settings.Core.Views.View_Settings_LabelViewExecutable),
                "LabelView is not configured. Opening LabelView settings."
            );
            return;
        }

        var labelPath = await resolveLabelPath();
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

        ShowStatus(
            $"{labelName} opened in LabelView.",
            InfoBarSeverity.Success
        );
    }

    private async Task RedirectToSettingsPageAsync(Type pageType, string statusMessage)
    {
        var navigationSucceeded = await _windowService.NavigateToSettingsPageAsync(pageType);
        if (navigationSucceeded)
        {
            ShowStatus(statusMessage, InfoBarSeverity.Warning);
            return;
        }

        await _errorHandler.HandleErrorAsync(
            "Unable to open the required settings page.",
            Enum_ErrorSeverity.Warning
        );
    }
    /// <summary>
    /// Shows contextual help for current workflow step
    /// </summary>
    [RelayCommand]
    private async Task ShowHelpAsync()
    {
        // Help topics are keyed per step (Receiving.POEntry, Receiving.Review, ...); there is no
        // single "Receiving.Workflow" topic, so ask for the step the operator is actually on.
        await _helpService.ShowContextualHelpAsync(_workflowService.CurrentStep);
    }

    #region Shell action bar

    private Model_ShellActionBarState _shellActions = Model_ShellActionBarState.Empty;
    private string _activeMode = "guided";
    private ViewModel_Receiving_ManualEntry? _manualEntryViewModel;
    private ViewModel_Receiving_EditMode? _editModeViewModel;
    private ViewModel_Receiving_Review? _reviewViewModel;
    private EventHandler? _editModeSaveCanExecuteChangedHandler;

    /// <summary>
    /// Gets the snapshot the shared shell action bar renders.
    /// </summary>
    public Model_ShellActionBarState ShellActions
    {
        get => _shellActions;
        private set
        {
            if (ReferenceEquals(_shellActions, value))
            {
                return;
            }

            _shellActions = value;
            OnPropertyChanged(nameof(ShellActions));
        }
    }

    /// <summary>
    /// Hands the hosted mode view models over so their save verbs can occupy the shell's Back
    /// and Next slots, since only the page can see them.
    /// </summary>
    /// <param name="manualEntry">The hosted Manual Entry view model.</param>
    /// <param name="editMode">The hosted Edit Mode view model.</param>
    /// <param name="review">The hosted Review and Save view model.</param>
    public void AttachShellActionHosts(
        ViewModel_Receiving_ManualEntry manualEntry,
        ViewModel_Receiving_EditMode editMode,
        ViewModel_Receiving_Review review
    )
    {
        if (_editModeViewModel is not null && _editModeSaveCanExecuteChangedHandler is not null)
        {
            _editModeViewModel.SaveCommand.CanExecuteChanged -=
                _editModeSaveCanExecuteChangedHandler;
        }

        _manualEntryViewModel = manualEntry;
        _editModeViewModel = editMode;
        _reviewViewModel = review;

        // Edit Mode only allows saving once its grid has rows, and it announces that change
        // long after the step arrived, so the Next slot has to be re-read when it does.
        _editModeSaveCanExecuteChangedHandler = (_, _) =>
            _dispatcherService.TryEnqueue(RefreshShellActions);
        _editModeViewModel.SaveCommand.CanExecuteChanged += _editModeSaveCanExecuteChangedHandler;

        RefreshShellActions();
    }

    /// <summary>
    /// Persists the signed-in user's default receiving mode. Ticking a default checkbox is the
    /// only caller, so this never changes the active page.
    /// </summary>
    /// <param name="storedModeValue">guided, manual, edit, or null to clear the default.</param>
    public void SetDefaultMode(string? storedModeValue) =>
        _ = SetDefaultModeAsync(storedModeValue);

    [RelayCommand]
    private async Task EnterGuidedModeAsync()
    {
        if (IsGuidedWalkStep(_workflowService.CurrentStep) && !_workflowService.IsByReceiverFlow)
        {
            // Already in the guided walk: pressing Guided must not restart it. A by-receiver
            // walk shares the guided steps, so switching back must still open the PO door.
            return;
        }

        if (await ConfirmModeChangeAsync())
        {
            await _workflowService.ResetWorkflowAsync();
            _workflowService.GoToStep(Enum_ReceivingWorkflowStep.POEntry);
        }
    }

    [RelayCommand]
    private async Task EnterByReceiverModeAsync()
    {
        if (_workflowService.CurrentStep == Enum_ReceivingWorkflowStep.ReceiverSelection)
        {
            return;
        }

        if (await ConfirmModeChangeAsync())
        {
            await _workflowService.ResetWorkflowAsync();
            _workflowService.GoToStep(Enum_ReceivingWorkflowStep.ReceiverSelection);
        }
    }

    [RelayCommand]
    private async Task EnterManualModeAsync()
    {
        if (_workflowService.CurrentStep == Enum_ReceivingWorkflowStep.ManualEntry)
        {
            return;
        }

        if (await ConfirmModeChangeAsync())
        {
            await _workflowService.ResetWorkflowAsync();
            _workflowService.GoToStep(Enum_ReceivingWorkflowStep.ManualEntry);
        }
    }

    [RelayCommand]
    private async Task EnterEditModeAsync()
    {
        if (_workflowService.CurrentStep == Enum_ReceivingWorkflowStep.EditMode)
        {
            return;
        }

        if (await ConfirmModeChangeAsync())
        {
            await _workflowService.ResetWorkflowAsync();
            _workflowService.RequestedEditDataSource = Enum_DataSourceType.CurrentLabels;
            _workflowService.GoToStep(Enum_ReceivingWorkflowStep.EditMode);
        }
    }

    private static bool IsGuidedWalkStep(Enum_ReceivingWorkflowStep step) =>
        Array.Exists(s_guidedTrail, entry => entry.Step == step);

    partial void OnCanClearLabelDataChanged(bool value) => RefreshShellActions();

    private void RefreshShellActions() => ShellActions = BuildShellActions();

    private Model_ShellActionBarState BuildShellActions()
    {
        var step = _workflowService.CurrentStep;
        var showsActions = step != Enum_ReceivingWorkflowStep.Saving;
        var activeMode = ResolveActiveMode(step);

        return new Model_ShellActionBarState
        {
            IsVisible = showsActions,
            ShowModeGroup = showsActions,
            Guided = CreateModeAction(
                "guided",
                ShellGuidedText,
                ShellGuidedDefaultTooltipText,
                EnterGuidedModeCommand,
                canBeDefault: true,
                ShellDefaultBadgeText,
                activeMode == "guided"
            ),
            ByReceiver = CreateModeAction(
                "by-receiver",
                ShellByReceiverText,
                ShellByReceiverDefaultTooltipText,
                EnterByReceiverModeCommand,
                canBeDefault: true,
                ShellDefaultBadgeText,
                activeMode == "by-receiver"
            ),
            Manual = CreateModeAction(
                "manual",
                ShellManualText,
                ShellManualDefaultTooltipText,
                EnterManualModeCommand,
                canBeDefault: true,
                ShellDefaultBadgeText,
                activeMode == "manual"
            ),
            Edit = CreateModeAction(
                "edit",
                ShellEditText,
                ShellEditDefaultTooltipText,
                EnterEditModeCommand,
                canBeDefault: true,
                ShellDefaultBadgeText,
                activeMode == "edit"
            ),
            Back = BuildBackSlot(step),
            Next = BuildNextSlot(),
            ClearLabelData = CreateSlot(
                showsActions,
                CanClearLabelData,
                WorkflowResetLabelDataText,
                WorkflowResetLabelDataText,
                ResetLabelDataCommand,
                shiftCommand: ResetLabelDataAllCommand
            ),
            MasterLabel = CreateSlot(
                showsActions,
                true,
                "Print Master Label",
                "Print Master Label",
                OpenMasterLabelDialogCommand
            ),
            PrintBlankLabel = CreateSlot(
                showsActions,
                true,
                "Print Blank Label",
                "Print a blank label for writing information when the system is down",
                OpenBlankLabelDialogCommand
            ),
            PrintSavedLabels = CreateSlot(
                showsActions,
                CanClearLabelData,
                "Print Saved Labels",
                "Print labels already saved on the label data table",
                PrintSavedLabelsCommand
            ),
            Help = CreateSlot(
                showsActions,
                true,
                WorkflowHelpText,
                WorkflowHelpText,
                ShowHelpCommand
            ),
            IsGuidedDefault = CurrentDefaultMode == "guided",
            IsByReceiverDefault = CurrentDefaultMode == "by-receiver",
            IsManualDefault = CurrentDefaultMode == "manual",
            IsEditDefault = CurrentDefaultMode == "edit",
        };
    }

    private Model_ShellActionSlot BuildBackSlot(Enum_ReceivingWorkflowStep step)
    {
        if (step == Enum_ReceivingWorkflowStep.Complete)
        {
            return CreateSlot(
                true,
                true,
                CompletionStartNewEntryText,
                CompletionStartNewEntryText,
                StartNewEntryCommand
            );
        }

        if (!ShowWorkflowBackButton)
        {
            return Model_ShellActionSlot.Hidden;
        }

        return CreateSlot(
            true,
            true,
            WorkflowBackText,
            WorkflowBackText,
            PreviousStepCommand,
            kind: Enum_ShellActionKind.Back
        );
    }

    private Model_ShellActionSlot BuildNextSlot()
    {
        if (ShowWorkflowNextButton)
        {
            return CreateSlot(
                true,
                IsNextButtonEnabled,
                WorkflowNextText,
                WorkflowNextText,
                NextStepCommand
            );
        }

        return BuildHostedSaveSlot();
    }

    /// <summary>
    /// Puts a mode page's own save verb where Next normally sits, so the page stops drawing it.
    /// </summary>
    private Model_ShellActionSlot BuildHostedSaveSlot()
    {
        if (_manualEntryViewModel is not null && IsManualEntryVisible)
        {
            return CreateSlot(
                true,
                _manualEntryViewModel.SaveCommand.CanExecute(null),
                _manualEntryViewModel.ManualEntrySaveAndFinishText,
                _manualEntryViewModel.ManualEntrySaveAndFinishText,
                _manualEntryViewModel.SaveCommand,
                kind: Enum_ShellActionKind.Save
            );
        }

        if (_editModeViewModel is not null && IsEditModeVisible)
        {
            return CreateSlot(
                true,
                _editModeViewModel.SaveCommand.CanExecute(null),
                _editModeViewModel.EditModeSaveAndFinishText,
                _editModeViewModel.EditModeSaveAndFinishText,
                _editModeViewModel.SaveCommand,
                kind: Enum_ShellActionKind.Save
            );
        }

        if (_reviewViewModel is not null && IsReviewVisible)
        {
            return CreateSlot(
                true,
                _reviewViewModel.SaveCommand.CanExecute(null),
                _reviewViewModel.ReviewSaveToDatabaseText,
                _reviewViewModel.ReviewSaveToDatabaseText,
                _reviewViewModel.SaveCommand,
                kind: Enum_ShellActionKind.Save
            );
        }

        return Model_ShellActionSlot.Hidden;
    }

    private static Model_ShellActionSlot CreateSlot(
        bool isVisible,
        bool isEnabled,
        string label,
        string tooltip,
        System.Windows.Input.ICommand? command,
        bool showDividerAfter = false,
        Enum_ShellActionKind kind = Enum_ShellActionKind.Plain,
        System.Windows.Input.ICommand? shiftCommand = null
    ) =>
        new()
        {
            IsVisible = isVisible,
            IsEnabled = isEnabled,
            Label = label,
            Tooltip = tooltip,
            AccessibilityName = label,
            Command = command,
            ShiftCommand = shiftCommand,
            ShowDividerAfter = showDividerAfter,
            Kind = kind,
        };

    private static Model_ShellModeAction CreateModeAction(
        string mode,
        string label,
        string defaultTooltip,
        System.Windows.Input.ICommand? command,
        bool canBeDefault,
        string defaultBadge,
        bool isActive
    ) =>
        new()
        {
            Mode = mode,
            Label = label,
            Tooltip = label,
            AccessibilityName = label,
            Command = command,
            CanBeDefault = canBeDefault,
            DefaultBadge = canBeDefault ? defaultBadge : string.Empty,
            DefaultTooltip = defaultTooltip,
            ShowDividerAfter = canBeDefault,
            IsActive = isActive,
        };

    private string? CurrentDefaultMode =>
        _sessionManager.CurrentSession?.User?.DefaultReceivingMode;

    /// <summary>
    /// Works out which mode the operator is in right now, so the bar can mark it. Saving and the
    /// Result page keep the door they came through, because neither names a mode of its own.
    /// </summary>
    private string ResolveActiveMode(Enum_ReceivingWorkflowStep step)
    {
        if (_workflowService.IsByReceiverFlow)
        {
            _activeMode = "by-receiver";
        }
        else if (step == Enum_ReceivingWorkflowStep.ManualEntry)
        {
            _activeMode = "manual";
        }
        else if (step == Enum_ReceivingWorkflowStep.EditMode)
        {
            _activeMode = "edit";
        }
        else if (IsGuidedWalkStep(step))
        {
            _activeMode = "guided";
        }

        return _activeMode;
    }

    private async Task SetDefaultModeAsync(string? storedModeValue)
    {
        try
        {
            var currentUser = _sessionManager.CurrentSession?.User;
            if (currentUser is null)
            {
                return;
            }

            var mode = NormalizeDefaultMode(storedModeValue);
            var result = await _userPreferencesService.UpdateDefaultReceivingModeAsync(
                currentUser.WindowsUsername,
                mode
            );

            if (result.IsSuccess)
            {
                currentUser.DefaultReceivingMode = mode;
                RefreshShellActions();
            }
            else
            {
                await _errorHandler.ShowErrorDialogAsync(
                    "Save Error",
                    result.ErrorMessage,
                    Enum_ErrorSeverity.Error
                );
            }
        }
        catch (Exception ex)
        {
            _errorHandler.HandleException(
                ex,
                Enum_ErrorSeverity.Error,
                nameof(SetDefaultModeAsync),
                nameof(ViewModel_Receiving_Workflow)
            );
        }
    }

    private static string? NormalizeDefaultMode(string? storedModeValue) =>
        storedModeValue?.Trim().ToLowerInvariant() switch
        {
            "guided" => "guided",
            "by-receiver" => "by-receiver",
            "manual" => "manual",
            "edit" => "edit",
            _ => null,
        };

    /// <summary>
    /// True when the loads entered so far do not add up to the quantity the chosen receiver
    /// recorded, which is what the Next warning asks the operator about.
    /// </summary>
    public bool HasReceiverQuantityMismatch(out decimal currentTotal, out decimal receiverQty)
    {
        currentTotal = 0m;
        receiverQty = 0m;

        var receiver = _workflowService.SelectedReceiver;
        var loads = _workflowService.CurrentSession?.Loads;

        if (receiver is null || loads is null || loads.Count == 0)
        {
            return false;
        }

        currentTotal = loads.Sum(load => load.WeightQuantity);
        receiverQty = receiver.QtyReceived;

        return currentTotal != receiverQty;
    }

    /// <summary>
    /// When some loads have a value and others are blank on the Weight/Quantity, Heat/Lot, or
    /// Package Type step, asks whether to auto-fill the blanks before going on. Answering No (or
    /// leaving a blank row auto-fill cannot reach) keeps the operator on the page.
    /// </summary>
    private async Task<bool> ConfirmAutoFillPartialEntriesAsync()
    {
        var loads = _workflowService.CurrentSession?.Loads;
        if (loads is null || loads.Count < 2)
        {
            return true;
        }

        Func<IReadOnlyList<Model_ReceivingLoad>?, bool> hasPartial;
        Action<IList<Model_ReceivingLoad>> autoFill;

        switch (_workflowService.CurrentStep)
        {
            case Enum_ReceivingWorkflowStep.WeightQuantityEntry:
                hasPartial = Helper_ReceivingAutoFill.HasPartialWeightQuantity;
                autoFill = Helper_ReceivingAutoFill.AutoFillWeightQuantity;
                break;
            case Enum_ReceivingWorkflowStep.HeatLotEntry:
                hasPartial = Helper_ReceivingAutoFill.HasPartialHeatLot;
                autoFill = Helper_ReceivingAutoFill.AutoFillHeatLot;
                break;
            case Enum_ReceivingWorkflowStep.PackageTypeEntry:
                hasPartial = Helper_ReceivingAutoFill.HasPartialPackagesPerLoad;
                autoFill = Helper_ReceivingAutoFill.AutoFillPackagesPerLoad;
                break;
            default:
                return true;
        }

        if (!hasPartial(loads))
        {
            return true;
        }

        var xamlRoot = _windowService.GetXamlRoot();
        if (xamlRoot is null)
        {
            _logger.LogWarning(
                "XamlRoot is null, proceeding without the partial-entry auto-fill prompt"
            );
            return true;
        }

        try
        {
            var dialog = new ContentDialog
            {
                Title = await _receivingSettings.GetStringAsync(
                    ReceivingSettingsKeys.Dialogs.AutoFillPartialTitle
                ),
                Content = await _receivingSettings.GetStringAsync(
                    ReceivingSettingsKeys.Dialogs.AutoFillPartialContent
                ),
                PrimaryButtonText = await _receivingSettings.GetStringAsync(
                    ReceivingSettingsKeys.Dialogs.AutoFillPartialContinue
                ),
                CloseButtonText = await _receivingSettings.GetStringAsync(
                    ReceivingSettingsKeys.Dialogs.AutoFillPartialCancel
                ),
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = xamlRoot,
            };

            MTM_Receiving_Application.Module_Core.Helpers.Helper_UI_ContentDialogTheme.ApplyTheme(
                dialog,
                xamlRoot
            );

            if (await dialog.ShowAsync() != ContentDialogResult.Primary)
            {
                return false;
            }

            autoFill(loads);

            if (hasPartial(loads))
            {
                await _errorHandler.HandleErrorAsync(
                    "Auto-fill could not fill every blank row. Fill the remaining values, then continue.",
                    Enum_ErrorSeverity.Warning
                );
                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                $"Error showing the partial-entry auto-fill prompt: {ex.Message}",
                ex
            );
            return false;
        }
    }

    /// <summary>
    /// Warns when the loads do not total what the receiver recorded, and lets the operator go
    /// back to the quantities or continue as entered.
    /// </summary>
    private async Task<bool> ConfirmReceiverQuantityAsync()
    {
        if (_workflowService.CurrentStep != Enum_ReceivingWorkflowStep.WeightQuantityEntry)
        {
            return true;
        }

        if (!HasReceiverQuantityMismatch(out var currentTotal, out var receiverQty))
        {
            return true;
        }

        var xamlRoot = _windowService.GetXamlRoot();
        if (xamlRoot is null)
        {
            _logger.LogWarning(
                "XamlRoot is null, proceeding without the receiver quantity warning"
            );
            return true;
        }

        try
        {
            var dialog = new ContentDialog
            {
                Title = await _receivingSettings.GetStringAsync(
                    ReceivingSettingsKeys.Dialogs.ReceiverQtyMismatchTitle
                ),
                Content = await _receivingSettings.FormatAsync(
                    ReceivingSettingsKeys.Dialogs.ReceiverQtyMismatchContent,
                    currentTotal,
                    receiverQty
                ),
                PrimaryButtonText = await _receivingSettings.GetStringAsync(
                    ReceivingSettingsKeys.Dialogs.ReceiverQtyMismatchContinue
                ),
                CloseButtonText = await _receivingSettings.GetStringAsync(
                    ReceivingSettingsKeys.Dialogs.ReceiverQtyMismatchChangeValues
                ),
                DefaultButton = ContentDialogButton.Close,
                XamlRoot = xamlRoot,
            };

            MTM_Receiving_Application.Module_Core.Helpers.Helper_UI_ContentDialogTheme.ApplyTheme(
                dialog,
                xamlRoot
            );

            return await dialog.ShowAsync() == ContentDialogResult.Primary;
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error showing the receiver quantity warning: {ex.Message}", ex);
            return true;
        }
    }

    /// <summary>
    /// Asks before a mode change discards data that has not been saved yet.
    /// </summary>
    private async Task<bool> ConfirmModeChangeAsync()
    {
        if (IsSaveInProgress)
        {
            ShowStatus(
                "Please wait for the current Receiving save to finish before changing modes.",
                InfoBarSeverity.Warning
            );
            return false;
        }

        var shouldConfirm = await _receivingSettings.GetBoolAsync(
            ReceivingSettingsKeys.BusinessRules.ConfirmModeChange,
            _sessionManager.CurrentSession?.User?.EmployeeNumber
        );

        if (!shouldConfirm || !HasPendingDraftWork)
        {
            return true;
        }

        var xamlRoot = _windowService.GetXamlRoot();
        if (xamlRoot is null)
        {
            _logger.LogWarning(
                "XamlRoot is null, keeping the unsaved work without a mode-change prompt"
            );
            return false;
        }

        try
        {
            var dialog = new ContentDialog
            {
                Title = await _receivingSettings.GetStringAsync(
                    ReceivingSettingsKeys.Dialogs.ConfirmModeSelectionTitle
                ),
                Content = await _receivingSettings.GetStringAsync(
                    ReceivingSettingsKeys.Dialogs.ConfirmModeSelectionContent
                ),
                PrimaryButtonText = await _receivingSettings.GetStringAsync(
                    ReceivingSettingsKeys.Dialogs.ConfirmModeSelectionContinue
                ),
                CloseButtonText = await _receivingSettings.GetStringAsync(
                    ReceivingSettingsKeys.Dialogs.ConfirmModeSelectionCancel
                ),
                DefaultButton = ContentDialogButton.Close,
                XamlRoot = xamlRoot,
            };

            MTM_Receiving_Application.Module_Core.Helpers.Helper_UI_ContentDialogTheme.ApplyTheme(
                dialog,
                xamlRoot
            );

            var result = await dialog.ShowAsync();
            return result == ContentDialogResult.Primary;
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error showing mode-change confirmation: {ex.Message}", ex);
            return false;
        }
    }

    private bool HasUnsavedData()
    {
        if (_workflowService.CurrentSession is null)
        {
            return false;
        }

        if (_workflowService.CurrentSession.Loads?.Count > 0)
        {
            return true;
        }

        return !string.IsNullOrEmpty(_workflowService.CurrentSession.PoNumber)
            || _workflowService.CurrentPart is not null;
    }

    #endregion

    #region Help Content Helpers

    public string GetTooltip(string key) => _helpService.GetTooltip(key);

    public string GetPlaceholder(string key) => _helpService.GetPlaceholder(key);

    public string GetTip(string key) => _helpService.GetTip(key);

    private void UpdateStartNewEntryTarget(Enum_ReceivingWorkflowStep currentStep)
    {
        switch (currentStep)
        {
            case Enum_ReceivingWorkflowStep.ManualEntry:
                _startNewEntryStep = Enum_ReceivingWorkflowStep.ManualEntry;
                break;
            case Enum_ReceivingWorkflowStep.EditMode:
                _startNewEntryStep = Enum_ReceivingWorkflowStep.EditMode;
                break;
            case Enum_ReceivingWorkflowStep.ReceiverSelection:
                _startNewEntryStep = Enum_ReceivingWorkflowStep.ReceiverSelection;
                break;

            case Enum_ReceivingWorkflowStep.Review:
                // Review keeps whatever door the clerk came in through, so a manual receipt
                // starts over in the grid rather than in the guided walk.
                break;

            case Enum_ReceivingWorkflowStep.POEntry:
            case Enum_ReceivingWorkflowStep.PartSelection:
            case Enum_ReceivingWorkflowStep.LoadEntry:
            case Enum_ReceivingWorkflowStep.WeightQuantityEntry:
            case Enum_ReceivingWorkflowStep.HeatLotEntry:
            case Enum_ReceivingWorkflowStep.PackageTypeEntry:
                // A by-receiver walk shares these steps with the guided walk, so the flow flag
                // decides which door the next receipt opens on.
                _startNewEntryStep = _workflowService.IsByReceiverFlow
                    ? Enum_ReceivingWorkflowStep.ReceiverSelection
                    : Enum_ReceivingWorkflowStep.POEntry;
                break;
        }
    }

    #endregion
}
