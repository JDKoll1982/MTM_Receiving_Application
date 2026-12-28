using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using MediatR;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Contracts.ViewModels;
using MTM_Receiving_Application.Module_Core.Models.Master;
using MTM_Receiving_Application.Module_Dunnage.Contracts;
using MTM_Receiving_Application.Module_Dunnage.Helpers;
using MTM_Receiving_Application.Module_Dunnage.Models;
using MTM_Receiving_Application.Module_Dunnage.Views;
using MTM_Receiving_Application.Module_LabelPrinting.Contracts;
using MTM_Receiving_Application.Module_LabelPrinting.Dialogs;
using MTM_Receiving_Application.Module_LabelPrinting.Helpers;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Dialogs;
using MTM_Receiving_Application.Module_Receiving.Helpers;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.ViewModels;
using MTM_Receiving_Application.Module_Receiving.Views;
using MTM_Receiving_Application.Module_Settings.Core.Helpers;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.ViewModels;
using MTM_Receiving_Application.Module_Shared.Views;
using MTM_Receiving_Application.Module_ShipRec_Tools.Models;
using MTM_Receiving_Application.Module_Volvo.Models;
using MTM_Receiving_Application.Module_Volvo.Requests.Queries;
using InfoBarSeverity = MTM_Receiving_Application.Module_Core.Models.Enums.InfoBarSeverity;

namespace MTM_Receiving_Application.Module_LabelPrinting.ViewModels;

/// <summary>
/// The Print Labels directory page: five category panels that open every label page, window,
/// dialog, and printable document, with the workflow gates applied on load.
/// </summary>
public partial class ViewModel_LabelPrinting_OtherLabels
    : ViewModel_Shared_Base,
        IViewModel_HeaderTitleProvider
{
    private const string HubTitle = "Print Labels";

    private const string BackToHubTooltip = "Back to Print Labels";

    private const string RackLabelTitle = "MTM Rack Label";

    private const string HomeAndDieLocationTitle = "MTM Home / Die Location Labels";

    private readonly IService_HeaderBackNavigation _headerBackNavigation;
    private readonly IService_Window? _windowService;
    private readonly IService_UserSessionManager? _sessionManager;
    private readonly IService_MySQL_Receiving? _receivingService;
    private readonly IService_MySQL_Dunnage? _dunnageService;
    private readonly IService_ReceivingWorkflow? _receivingWorkflow;
    private readonly IService_DunnageWorkflow? _dunnageWorkflow;
    private readonly IService_SettingsLabelPathResolver? _labelPathResolver;
    private readonly IMediator? _mediator;
    private readonly IService_LabelPrinting? _labelPrinting;
    private readonly IService_LabelPrinting_PrintDocuments? _printDocuments;
    private readonly IService_InforVisual? _inforVisual;
    private readonly Func<View_Shared_MasterLabelDialog>? _masterLabelDialogFactory;
    private readonly Func<View_Shared_PrintSavedLabelsDialog>? _savedLabelsDialogFactory;
    private readonly Func<View_Receiving_LotCodeCardsWindow>? _lotCodeCardsWindowFactory;
    private readonly Func<View_Dunnage_MiniPartLabelsWindow>? _miniPartLabelsWindowFactory;

    private IReadOnlyList<Model_ReceivingLoad> _savedReceivingRows = (Model_ReceivingLoad[])[];

    private IReadOnlyList<Model_DunnageLoad> _savedDunnageRows = (Model_DunnageLoad[])[];

    /// <summary>Creates the Print Labels page view model.</summary>
    /// <param name="headerBackNavigation">The shared header's back action.</param>
    /// <param name="errorHandler">The shared error handler.</param>
    /// <param name="logger">The application log.</param>
    /// <param name="notificationService">The shared notification service.</param>
    /// <param name="windowService">Main window navigation and XamlRoot access.</param>
    /// <param name="sessionManager">The signed-in operator session.</param>
    /// <param name="receivingService">Receiving label queue and helper reads.</param>
    /// <param name="dunnageService">Dunnage label queue reads.</param>
    /// <param name="receivingWorkflow">Receiving queue availability.</param>
    /// <param name="dunnageWorkflow">Dunnage queue availability.</param>
    /// <param name="labelPathResolver">Resolves each module's master label path.</param>
    /// <param name="mediator">Volvo MediatR queries.</param>
    /// <param name="labelPrinting">The label printing facade.</param>
    /// <param name="printDocuments">The document modal service.</param>
    /// <param name="inforVisual">Infor Visual reads for scrap types and vendor names.</param>
    /// <param name="masterLabelDialogFactory">Creates a fresh master label dialog per use.</param>
    /// <param name="savedLabelsDialogFactory">Creates a fresh saved labels window per use.</param>
    /// <param name="lotCodeCardsWindowFactory">Creates a fresh lot code cards window per use.</param>
    /// <param name="miniPartLabelsWindowFactory">Creates a fresh mini part labels window per use.</param>
    public ViewModel_LabelPrinting_OtherLabels(
        IService_HeaderBackNavigation headerBackNavigation,
        IService_ErrorHandler errorHandler,
        IService_LoggingUtility logger,
        IService_Notification notificationService,
        IService_Window? windowService = null,
        IService_UserSessionManager? sessionManager = null,
        IService_MySQL_Receiving? receivingService = null,
        IService_MySQL_Dunnage? dunnageService = null,
        IService_ReceivingWorkflow? receivingWorkflow = null,
        IService_DunnageWorkflow? dunnageWorkflow = null,
        IService_SettingsLabelPathResolver? labelPathResolver = null,
        IMediator? mediator = null,
        IService_LabelPrinting? labelPrinting = null,
        IService_LabelPrinting_PrintDocuments? printDocuments = null,
        IService_InforVisual? inforVisual = null,
        Func<View_Shared_MasterLabelDialog>? masterLabelDialogFactory = null,
        Func<View_Shared_PrintSavedLabelsDialog>? savedLabelsDialogFactory = null,
        Func<View_Receiving_LotCodeCardsWindow>? lotCodeCardsWindowFactory = null,
        Func<View_Dunnage_MiniPartLabelsWindow>? miniPartLabelsWindowFactory = null
    )
        : base(errorHandler, logger, notificationService)
    {
        _headerBackNavigation =
            headerBackNavigation ?? throw new ArgumentNullException(nameof(headerBackNavigation));
        _windowService = windowService;
        _sessionManager = sessionManager;
        _receivingService = receivingService;
        _dunnageService = dunnageService;
        _receivingWorkflow = receivingWorkflow;
        _dunnageWorkflow = dunnageWorkflow;
        _labelPathResolver = labelPathResolver;
        _mediator = mediator;
        _labelPrinting = labelPrinting;
        _printDocuments = printDocuments;
        _inforVisual = inforVisual;
        _masterLabelDialogFactory = masterLabelDialogFactory;
        _savedLabelsDialogFactory = savedLabelsDialogFactory;
        _lotCodeCardsWindowFactory = lotCodeCardsWindowFactory;
        _miniPartLabelsWindowFactory = miniPartLabelsWindowFactory;
        Panels = Helper_PrintLabelsCatalog.CreatePanels();
        PrimaryPanels = Panels.Take(3).ToArray();
        SecondaryPanels = Panels.Skip(3).ToArray();
    }

    /// <summary>The five panels shown on the page.</summary>
    public IReadOnlyList<Model_PrintLabelsPanel> Panels { get; }

    /// <summary>The left-hand category groups in wide mode: Location, Saved & Reprint, Reporting.</summary>
    public Model_PrintLabelsPanel[] PrimaryPanels { get; }

    /// <summary>The right-hand category groups in wide mode: Analysis, Utilities.</summary>
    public Model_PrintLabelsPanel[] SecondaryPanels { get; }

    /// <summary>Raised when a hosted location label page should select a tab.</summary>
    public event EventHandler<Enum_PrintLabels_LocationTab>? LocationTabRequested;

    /// <summary>Supplies the shell window handle a preview or child window is centred on.</summary>
    public Func<IntPtr>? GetWindowHandle { get; set; }

    /// <summary>The title the shell header shows for the active hub or label page.</summary>
    public string CurrentHeaderTitle => CurrentTitle;

    /// <summary>The title the shell header shows for the active hub or label page.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CurrentHeaderTitle))]
    public partial string CurrentTitle { get; set; } = HubTitle;

    /// <summary>True while the directory panels are the visible content.</summary>
    [ObservableProperty]
    public partial bool IsHubVisible { get; set; } = true;

    /// <summary>True while the rack label page is the visible content.</summary>
    [ObservableProperty]
    public partial bool IsRackLabelVisible { get; set; }

    /// <summary>True while the home location label page is the visible content.</summary>
    [ObservableProperty]
    public partial bool IsHomeLocationVisible { get; set; }

    /// <summary>
    /// Evaluates the workflow gates asynchronously and applies each disabled reason to its button.
    /// Service failures never escape; the affected buttons are disabled with a reason instead.
    /// </summary>
    public async Task LoadGatesAsync()
    {
        try
        {
            var unavailable = new HashSet<string>(StringComparer.Ordinal);
            CollectUnavailableKeys(unavailable);

            var operatorEmployeeNumber =
                _sessionManager?.CurrentSession?.User?.EmployeeNumber ?? 0;
            var isSignedIn = operatorEmployeeNumber > 0;
            var hasReceivingQueueRows = await TryReadReceivingQueueAsync(unavailable);
            var hasDunnageQueueRows = await TryReadDunnageQueueAsync(unavailable);
            var hasLotCodeCardRows = await TryReadLotCodeCardRowsAsync(unavailable);

            var inputs = new Model_PrintLabelsGateInputs(
                isSignedIn,
                hasReceivingQueueRows,
                hasDunnageQueueRows,
                hasLotCodeCardRows,
                unavailable
            );

            Helper_PrintLabelsGate.Apply(Panels, inputs);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                $"Print Labels gates could not be evaluated: {ex.Message}",
                ex,
                nameof(ViewModel_LabelPrinting_OtherLabels)
            );
            Helper_PrintLabelsGate.Apply(
                Panels,
                new Model_PrintLabelsGateInputs(false, false, false, false)
            );
        }
    }

    /// <summary>Runs the action behind one panel button.</summary>
    /// <param name="key">The button's stable key.</param>
    /// <returns>A task that completes when the action finishes.</returns>
    public async Task HandleItemAsync(string key)
    {
        try
        {
            switch (key)
            {
                case Helper_PrintLabelsCatalog.ReceivingLabelKey:
                case Helper_PrintLabelsCatalog.MiniReceivingLabelKey:
                    await NavigateToRouteAsync("ReceivingWorkflowView");
                    break;

                case Helper_PrintLabelsCatalog.NonInventoriedLabelKey:
                case Helper_PrintLabelsCatalog.MiniNonInventoriedLabelKey:
                    await NavigateToRouteAsync("DunnageLabelPage");
                    break;

                case Helper_PrintLabelsCatalog.VolvoLabelKey:
                    await NavigateToRouteAsync("VolvoShipmentEntry");
                    break;

                case Helper_PrintLabelsCatalog.ReprintLabelsKey:
                    await NavigateToRouteAsync("ReprintLabelsPage");
                    break;

                case Helper_PrintLabelsCatalog.RackLabelKey:
                    ShowHostedLocation(RackLabelTitle, () => IsRackLabelVisible = true);
                    _logger.LogInfo("Opened the MTM Rack Label page.");
                    break;

                case Helper_PrintLabelsCatalog.HomeLocationLabelKey:
                    ShowHostedLocation(
                        HomeAndDieLocationTitle,
                        () => IsHomeLocationVisible = true
                    );
                    LocationTabRequested?.Invoke(this, Enum_PrintLabels_LocationTab.HomeLocation);
                    break;

                case Helper_PrintLabelsCatalog.DieLocationLabelKey:
                    ShowHostedLocation(
                        HomeAndDieLocationTitle,
                        () => IsHomeLocationVisible = true
                    );
                    LocationTabRequested?.Invoke(this, Enum_PrintLabels_LocationTab.DieLocation);
                    break;

                case Helper_PrintLabelsCatalog.MasterReceivingLabelKey:
                    await OpenMasterLabelAsync("Receiving");
                    break;

                case Helper_PrintLabelsCatalog.MasterNonInventoriedLabelKey:
                    await OpenMasterLabelAsync("Dunnage");
                    break;

                case Helper_PrintLabelsCatalog.MasterVolvoLabelKey:
                    await OpenMasterLabelAsync("Volvo");
                    break;

                case Helper_PrintLabelsCatalog.LotCodeCardsKey:
                    await OpenLotCodeCardsAsync();
                    break;

                case Helper_PrintLabelsCatalog.BlankLabelsKey:
                    await OpenBlankLabelDialogAsync();
                    break;

                case Helper_PrintLabelsCatalog.MiniPartLabelsKey:
                    await OpenMiniPartLabelsAsync();
                    break;

                case Helper_PrintLabelsCatalog.PrintSavedLabelsReceivingKey:
                    await OpenSavedLabelsAsync("Receiving");
                    break;

                case Helper_PrintLabelsCatalog.PrintSavedLabelsDunnageKey:
                    await OpenSavedLabelsAsync("Dunnage");
                    break;

                case Helper_PrintLabelsCatalog.EndOfDayReportKey:
                    await ShowEndOfDayReportDialogAsync();
                    break;

                case Helper_PrintLabelsCatalog.DeliveryScheduleKey:
                    await ShowDeliveryScheduleDialogAsync();
                    break;

                case Helper_PrintLabelsCatalog.ReceivingAnalyticsKey:
                    await ShowReceivingAnalyticsDialogAsync();
                    break;

                case Helper_PrintLabelsCatalog.PartDossierKey:
                    await ShowPartDossierDialogAsync();
                    break;

                case Helper_PrintLabelsCatalog.TransactionSheetKey:
                    await ShowTransactionSheetDialogAsync();
                    break;

                case Helper_PrintLabelsCatalog.HeatLotReportKey:
                    await ShowHeatLotReportDialogAsync();
                    break;

                case Helper_PrintLabelsCatalog.NonInventoriedBookKey:
                    await ShowNonInventoriedBookDialogAsync();
                    break;

                case Helper_PrintLabelsCatalog.MessageLabelKey:
                    await ShowMessageLabelDialogAsync();
                    break;

                default:
                    _logger.LogWarning($"Unknown Print Labels item '{key}'.");
                    break;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(
                $"Print Labels action '{key}' failed: {ex.Message}",
                ex,
                nameof(ViewModel_LabelPrinting_OtherLabels)
            );
            ShowStatus("The action could not be completed.", InfoBarSeverity.Error);
        }
    }

    /// <summary>Returns to the directory panels and clears the header back action.</summary>
    public void ShowHub()
    {
        HideAllViews();
        IsHubVisible = true;
        CurrentTitle = HubTitle;
        _headerBackNavigation.ClearBackAction();
    }

    private void CollectUnavailableKeys(HashSet<string> unavailable)
    {
        if (_windowService is null)
        {
            unavailable.Add(Helper_PrintLabelsCatalog.ReceivingLabelKey);
            unavailable.Add(Helper_PrintLabelsCatalog.MiniReceivingLabelKey);
            unavailable.Add(Helper_PrintLabelsCatalog.NonInventoriedLabelKey);
            unavailable.Add(Helper_PrintLabelsCatalog.MiniNonInventoriedLabelKey);
            unavailable.Add(Helper_PrintLabelsCatalog.VolvoLabelKey);
            unavailable.Add(Helper_PrintLabelsCatalog.ReprintLabelsKey);
            unavailable.Add(Helper_PrintLabelsCatalog.EndOfDayReportKey);
            unavailable.Add(Helper_PrintLabelsCatalog.DeliveryScheduleKey);
            unavailable.Add(Helper_PrintLabelsCatalog.ReceivingAnalyticsKey);
            unavailable.Add(Helper_PrintLabelsCatalog.PartDossierKey);
            unavailable.Add(Helper_PrintLabelsCatalog.TransactionSheetKey);
            unavailable.Add(Helper_PrintLabelsCatalog.HeatLotReportKey);
            unavailable.Add(Helper_PrintLabelsCatalog.NonInventoriedBookKey);
        }

        if (_masterLabelDialogFactory is null || _labelPathResolver is null)
        {
            unavailable.Add(Helper_PrintLabelsCatalog.MasterReceivingLabelKey);
            unavailable.Add(Helper_PrintLabelsCatalog.MasterNonInventoriedLabelKey);
            unavailable.Add(Helper_PrintLabelsCatalog.MasterVolvoLabelKey);
        }

        if (_receivingService is null)
        {
            unavailable.Add(Helper_PrintLabelsCatalog.MasterReceivingLabelKey);
            unavailable.Add(Helper_PrintLabelsCatalog.LotCodeCardsKey);
            unavailable.Add(Helper_PrintLabelsCatalog.PrintSavedLabelsReceivingKey);
        }

        if (_dunnageService is null)
        {
            unavailable.Add(Helper_PrintLabelsCatalog.MasterNonInventoriedLabelKey);
            unavailable.Add(Helper_PrintLabelsCatalog.PrintSavedLabelsDunnageKey);
        }

        if (_mediator is null)
        {
            unavailable.Add(Helper_PrintLabelsCatalog.MasterVolvoLabelKey);
        }

        if (_savedLabelsDialogFactory is null || _labelPrinting is null)
        {
            unavailable.Add(Helper_PrintLabelsCatalog.PrintSavedLabelsReceivingKey);
            unavailable.Add(Helper_PrintLabelsCatalog.PrintSavedLabelsDunnageKey);
        }

        if (_labelPrinting is null)
        {
            unavailable.Add(Helper_PrintLabelsCatalog.BlankLabelsKey);
            unavailable.Add(Helper_PrintLabelsCatalog.MessageLabelKey);
        }

        if (_lotCodeCardsWindowFactory is null)
        {
            unavailable.Add(Helper_PrintLabelsCatalog.LotCodeCardsKey);
        }

        if (_miniPartLabelsWindowFactory is null)
        {
            unavailable.Add(Helper_PrintLabelsCatalog.MiniPartLabelsKey);
        }

        if (_printDocuments is null)
        {
            unavailable.Add(Helper_PrintLabelsCatalog.EndOfDayReportKey);
            unavailable.Add(Helper_PrintLabelsCatalog.DeliveryScheduleKey);
            unavailable.Add(Helper_PrintLabelsCatalog.ReceivingAnalyticsKey);
            unavailable.Add(Helper_PrintLabelsCatalog.PartDossierKey);
            unavailable.Add(Helper_PrintLabelsCatalog.TransactionSheetKey);
            unavailable.Add(Helper_PrintLabelsCatalog.HeatLotReportKey);
            unavailable.Add(Helper_PrintLabelsCatalog.NonInventoriedBookKey);
        }
    }

    private async Task<bool> TryReadReceivingQueueAsync(HashSet<string> unavailable)
    {
        if (_receivingWorkflow is null)
        {
            unavailable.Add(Helper_PrintLabelsCatalog.PrintSavedLabelsReceivingKey);
            return false;
        }

        try
        {
            return await _receivingWorkflow.HasActiveLabelDataAsync();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                $"Could not read receiving queue availability: {ex.Message}",
                nameof(ViewModel_LabelPrinting_OtherLabels)
            );
            unavailable.Add(Helper_PrintLabelsCatalog.PrintSavedLabelsReceivingKey);
            return false;
        }
    }

    private async Task<bool> TryReadDunnageQueueAsync(HashSet<string> unavailable)
    {
        if (_dunnageWorkflow is null)
        {
            unavailable.Add(Helper_PrintLabelsCatalog.PrintSavedLabelsDunnageKey);
            return false;
        }

        try
        {
            return await _dunnageWorkflow.HasActiveLabelDataAsync();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                $"Could not read non-inventoried queue availability: {ex.Message}",
                nameof(ViewModel_LabelPrinting_OtherLabels)
            );
            unavailable.Add(Helper_PrintLabelsCatalog.PrintSavedLabelsDunnageKey);
            return false;
        }
    }

    private async Task<bool> TryReadLotCodeCardRowsAsync(HashSet<string> unavailable)
    {
        if (_receivingService is null)
        {
            unavailable.Add(Helper_PrintLabelsCatalog.LotCodeCardsKey);
            return false;
        }

        try
        {
            var rowsResult = await _receivingService.GetCurrentLabelDataAsync();
            if (!rowsResult.IsSuccess)
            {
                unavailable.Add(Helper_PrintLabelsCatalog.LotCodeCardsKey);
                return false;
            }

            var enabledParts = await ReadEnabledLotMarkingPartsAsync();
            return Helper_PrintLabelsLabelRows.HasLotCodeCardRows(
                rowsResult.Data,
                enabledParts
            );
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                $"Could not evaluate lot code card availability: {ex.Message}",
                nameof(ViewModel_LabelPrinting_OtherLabels)
            );
            unavailable.Add(Helper_PrintLabelsCatalog.LotCodeCardsKey);
            return false;
        }
    }

    private async Task NavigateToRouteAsync(string routeTag)
    {
        if (_windowService is null)
        {
            ShowStatus("Navigation is not available.", InfoBarSeverity.Warning);
            return;
        }

        var succeeded = await _windowService.NavigateToRouteTagAsync(routeTag);
        if (!succeeded)
        {
            ShowStatus("Unable to open the page.", InfoBarSeverity.Warning);
        }
    }

    private void ShowHostedLocation(string title, Action showView)
    {
        HideAllViews();
        showView();
        CurrentTitle = title;
        _headerBackNavigation.RegisterBackAction(
            () =>
            {
                ShowHub();
                return Task.CompletedTask;
            },
            BackToHubTooltip
        );
    }

    private void HideAllViews()
    {
        IsHubVisible = false;
        IsRackLabelVisible = false;
        IsHomeLocationVisible = false;
    }

    private async Task OpenMasterLabelAsync(string module)
    {
        if (_masterLabelDialogFactory is null || _labelPathResolver is null)
        {
            ShowStatus("The master label dialog is not available.", InfoBarSeverity.Warning);
            return;
        }

        var operatorEmployeeNumber =
            _sessionManager?.CurrentSession?.User?.EmployeeNumber ?? 0;
        if (operatorEmployeeNumber <= 0)
        {
            ShowStatus(
                "No signed-in operator. Sign in before printing a master label.",
                InfoBarSeverity.Warning
            );
            return;
        }

        var operatorName =
            _sessionManager?.CurrentSession?.User?.WindowsUsername ?? Environment.UserName;
        var dialog = _masterLabelDialogFactory();

        if (string.Equals(module, "Receiving", StringComparison.Ordinal))
        {
            if (_receivingService is null)
            {
                ShowStatus("The receiving label service is not available.", InfoBarSeverity.Warning);
                return;
            }

            var rowsResult = await _receivingService.GetCurrentLabelDataAsync();
            if (!rowsResult.IsSuccess)
            {
                ShowStatus(
                    $"Could not load label rows: {rowsResult.ErrorMessage}",
                    InfoBarSeverity.Warning
                );
                return;
            }

            var rows = Helper_PrintLabelsLabelRows.BuildReceivingMasterRows(
                rowsResult.Data ?? new List<Model_ReceivingLoad>(),
                operatorEmployeeNumber
            );
            var path = await _labelPathResolver.ResolveAsync(
                Helper_MasterLabelPathRequest.ForReceiving()
            );
            await dialog.ShowAsync(
                "Receiving",
                operatorEmployeeNumber,
                operatorName,
                rows,
                path,
                LoadReceivingMasterHistoryAsync,
                LoadReceivingMasterPartSuggestionsAsync,
                ReadWeldedCoilPartsAsync
            );

            if (dialog.ViewModel.WantsLabelPathSettings)
            {
                await RedirectToSettingsAsync(
                    typeof(Module_Settings.Receiving.Views.View_Settings_Receiving_LabelPaths)
                );
            }

            return;
        }

        if (string.Equals(module, "Dunnage", StringComparison.Ordinal))
        {
            if (_dunnageService is null)
            {
                ShowStatus(
                    "The non-inventoried label service is not available.",
                    InfoBarSeverity.Warning
                );
                return;
            }

            var rowsResult = await _dunnageService.GetActiveLabelDataAsync();
            if (!rowsResult.IsSuccess)
            {
                ShowStatus(
                    $"Could not load label rows: {rowsResult.ErrorMessage}",
                    InfoBarSeverity.Warning
                );
                return;
            }

            var rows = Helper_PrintLabelsLabelRows.BuildDunnageMasterRows(
                rowsResult.Data ?? new List<Model_DunnageLoad>(),
                operatorEmployeeNumber
            );
            var path = await _labelPathResolver.ResolveAsync(
                Helper_MasterLabelPathRequest.ForDunnage()
            );
            await dialog.ShowAsync(
                "Dunnage",
                operatorEmployeeNumber,
                operatorName,
                rows,
                path,
                LoadDunnageMasterHistoryAsync,
                LoadDunnageMasterPartSuggestionsAsync
            );

            if (dialog.ViewModel.WantsLabelPathSettings)
            {
                await RedirectToSettingsAsync(
                    typeof(Module_Settings.Dunnage.Views.View_Settings_Dunnage_LabelPaths)
                );
            }

            return;
        }

        if (_mediator is null)
        {
            ShowStatus("The Volvo label service is not available.", InfoBarSeverity.Warning);
            return;
        }

        var generatedResult = await _mediator.Send(new GetVolvoGeneratedLabelDataQuery());
        if (!generatedResult.IsSuccess)
        {
            ShowStatus(
                $"Could not load generated label rows: {generatedResult.ErrorMessage}",
                InfoBarSeverity.Warning
            );
            return;
        }

        var generatedRows = generatedResult.Data ?? new List<Model_VolvoGeneratedLabelData>();
        var ownRows = generatedRows
            .Where(row => row.EmployeeNumber == operatorEmployeeNumber)
            .ToList();
        var poNumberByShipment = new Dictionary<int, string>();
        foreach (var shipmentId in ownRows.Select(row => row.ShipmentId).Distinct())
        {
            var detail = await _mediator.Send(
                new GetShipmentDetailQuery { ShipmentId = shipmentId }
            );
            poNumberByShipment[shipmentId] = detail.IsSuccess
                ? detail.Data?.Shipment.PONumber ?? string.Empty
                : string.Empty;
        }

        var volvoRows = Helper_PrintLabelsLabelRows.BuildVolvoMasterRows(
            generatedRows,
            operatorEmployeeNumber,
            poNumberByShipment
        );
        var volvoPath = await _labelPathResolver.ResolveAsync(
            Helper_MasterLabelPathRequest.ForVolvo()
        );
        await dialog.ShowAsync(
            "Volvo",
            operatorEmployeeNumber,
            operatorName,
            volvoRows,
            volvoPath,
            LoadVolvoMasterHistoryAsync,
            LoadVolvoMasterPartSuggestionsAsync
        );

        if (dialog.ViewModel.WantsLabelPathSettings)
        {
            await RedirectToSettingsAsync(
                typeof(Module_Settings.Volvo.Views.View_Settings_Volvo_LabelPaths)
            );
        }
    }

    private async Task<IReadOnlyList<Model_MasterLabelSourceRow>> LoadReceivingMasterHistoryAsync(
        DateOnly from,
        DateOnly to,
        string? partId
    )
    {
        var result = await _receivingService!.GetMasterLabelHistoryAsync(from, to, partId);

        return result.IsSuccess
            ? result.Data ?? new List<Model_MasterLabelSourceRow>()
            : throw new InvalidOperationException(result.ErrorMessage);
    }

    private async Task<IReadOnlyList<string>> LoadReceivingMasterPartSuggestionsAsync(
        DateOnly from,
        DateOnly to
    )
    {
        var result = await _receivingService!.GetMasterLabelPartSuggestionsAsync(from, to);

        return result.IsSuccess ? result.Data ?? new List<string>() : new List<string>();
    }

    private async Task<IReadOnlyList<Model_MasterLabelSourceRow>> LoadDunnageMasterHistoryAsync(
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

    private async Task<IReadOnlyList<string>> LoadDunnageMasterPartSuggestionsAsync(
        DateOnly from,
        DateOnly to
    )
    {
        var result = await _dunnageService!.GetMasterLabelPartSuggestionsAsync(from, to);

        return result.IsSuccess ? result.Data ?? new List<string>() : new List<string>();
    }

    private async Task<IReadOnlyList<Model_MasterLabelSourceRow>> LoadVolvoMasterHistoryAsync(
        DateOnly from,
        DateOnly to,
        string? partId
    )
    {
        var result = await _mediator!.Send(new GetVolvoMasterLabelHistoryQuery(from, to, partId));

        return result.IsSuccess
            ? result.Data ?? new List<Model_MasterLabelSourceRow>()
            : throw new InvalidOperationException(result.ErrorMessage);
    }

    private async Task<IReadOnlyList<string>> LoadVolvoMasterPartSuggestionsAsync(
        DateOnly from,
        DateOnly to
    )
    {
        var result = await _mediator!.Send(new GetVolvoMasterLabelPartSuggestionsQuery(from, to));

        return result.IsSuccess ? result.Data ?? new List<string>() : new List<string>();
    }

    private async Task RedirectToSettingsAsync(Type pageType)
    {
        if (_windowService is null)
        {
            return;
        }

        await _windowService.NavigateToSettingsPageAsync(pageType);
    }

    private async Task<IReadOnlySet<string>?> ReadEnabledLotMarkingPartsAsync()
    {
        if (_receivingService is null)
        {
            return null;
        }

        try
        {
            var result = await _receivingService.GetLotMarkingEnabledPartsAsync();
            return result.IsSuccess ? result.Data : null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                $"The lot-marking enabled part list could not be read: {ex.Message}",
                nameof(ViewModel_LabelPrinting_OtherLabels)
            );
            return null;
        }
    }

    private async Task<IReadOnlySet<string>?> ReadWeldedCoilPartsAsync()
    {
        if (_receivingService is null)
        {
            return null;
        }

        try
        {
            var result = await _receivingService.GetWeldedCoilPartsAsync();
            return result.IsSuccess ? result.Data : null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                $"The welded-coil list could not be read: {ex.Message}",
                nameof(ViewModel_LabelPrinting_OtherLabels)
            );
            return null;
        }
    }

    private async Task OpenLotCodeCardsAsync()
    {
        if (_lotCodeCardsWindowFactory is null || _receivingService is null)
        {
            ShowStatus("The lot code card window is not available.", InfoBarSeverity.Warning);
            return;
        }

        var rowsResult = await _receivingService.GetCurrentLabelDataAsync();
        if (!rowsResult.IsSuccess)
        {
            ShowStatus(
                $"Could not load label rows: {rowsResult.ErrorMessage}",
                InfoBarSeverity.Warning
            );
            return;
        }

        var enabledParts = await ReadEnabledLotMarkingPartsAsync();
        var wanted = (rowsResult.Data ?? new List<Model_ReceivingLoad>())
            .Where(load => Helper_PrintLabelsLabelRows.NeedsLotCodeCard(load, enabledParts))
            .ToList();

        if (wanted.Count == 0)
        {
            ShowStatus(
                "There are no queued labels that need lot code cards.",
                InfoBarSeverity.Warning
            );
            return;
        }

        var window = _lotCodeCardsWindowFactory();
        await window.ShowAsync(wanted, GetOwnerHandle(), enabledParts);
    }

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

        var xamlRoot = _windowService?.GetXamlRoot();
        if (xamlRoot is null)
        {
            ShowStatus("Unable to display the blank label dialog.", InfoBarSeverity.Warning);
            return;
        }

        var dialogViewModel = new ViewModel_Receiving_BlankLabelDialog();
        var dialog = new Dialog_Receiving_BlankLabel(dialogViewModel) { XamlRoot = xamlRoot };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary)
        {
            return;
        }

        var result = await _labelPrinting.PreviewBlankLabelsAsync(
            dialogViewModel.BlankLabelType,
            dialogViewModel.NumberOfLabels,
            GetOwnerHandle()
        );
        ShowPrintResult(result);
    }

    private async Task OpenMiniPartLabelsAsync()
    {
        if (_miniPartLabelsWindowFactory is null)
        {
            ShowStatus("The mini part label window is not available.", InfoBarSeverity.Warning);
            return;
        }

        var window = _miniPartLabelsWindowFactory();
        await window.ShowAsync(GetOwnerHandle());
    }

    private async Task OpenSavedLabelsAsync(string module)
    {
        if (_savedLabelsDialogFactory is null || _labelPrinting is null)
        {
            ShowStatus("The saved label control is not available.", InfoBarSeverity.Warning);
            return;
        }

        var dialog = _savedLabelsDialogFactory();
        if (string.Equals(module, "Receiving", StringComparison.Ordinal))
        {
            if (_receivingService is null)
            {
                ShowStatus(
                    "The receiving label service is not available.",
                    InfoBarSeverity.Warning
                );
                return;
            }

            await dialog.ShowAsync(
                "Receiving",
                offersMiniLabel: true,
                LoadReceivingSavedRowsAsync,
                PrintReceivingSavedRowsAsync,
                ShowReceivingLotCodeCardsAsync,
                GetOwnerHandle()
            );
            return;
        }

        if (_dunnageService is null)
        {
            ShowStatus(
                "The non-inventoried label service is not available.",
                InfoBarSeverity.Warning
            );
            return;
        }

        await dialog.ShowAsync(
            "Dunnage",
            offersMiniLabel: true,
            LoadDunnageSavedRowsAsync,
            PrintDunnageSavedRowsAsync,
            showLotCodeCards: null,
            GetOwnerHandle()
        );
    }

    private async Task<IReadOnlyList<Model_PrintSavedLabelRow>> LoadReceivingSavedRowsAsync(
        CancellationToken cancellationToken
    )
    {
        _ = cancellationToken;
        var result = await _receivingService!.GetCurrentLabelDataAsync();
        if (!result.IsSuccess)
        {
            throw new InvalidOperationException(result.ErrorMessage);
        }

        _savedReceivingRows = result.Data ?? new List<Model_ReceivingLoad>();
        var enabledParts = await ReadEnabledLotMarkingPartsAsync();

        return Helper_PrintLabelsLabelRows.BuildReceivingSavedRows(
            _savedReceivingRows,
            enabledParts
        );
    }

    private async Task<Model_PrintJobResult> PrintReceivingSavedRowsAsync(
        IReadOnlyList<Model_PrintSavedLabelRow> rows,
        bool isMini,
        IntPtr ownerWindowHandle
    )
    {
        var chosen = rows.Select(row => row.SourceRowId).ToHashSet(StringComparer.Ordinal);
        var loads = _savedReceivingRows
            .Where(load => chosen.Contains(load.LoadID.ToString()))
            .ToList();

        if (loads.Count == 0)
        {
            return Refused("No saved row matched what was ticked, so nothing was printed.");
        }

        var lotMarkingParts = await ReadEnabledLotMarkingPartsAsync();
        var weldedParts = await ReadWeldedCoilPartsAsync();
        var tags = Helper_ReceivingLabelContent.Build(loads, lotMarkingParts, weldedParts);

        if (_inforVisual is not null)
        {
            try
            {
                tags = await Helper_ReceivingLabelScrapType.ApplyAsync(_inforVisual, tags);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    $"Scrap type lookup failed for saved receiving labels: {ex.Message}",
                    nameof(ViewModel_LabelPrinting_OtherLabels)
                );
            }
        }

        var owner = ownerWindowHandle != IntPtr.Zero ? ownerWindowHandle : GetOwnerHandle();

        return isMini
            ? await _labelPrinting!.PreviewReceivingMiniLabelsAsync(tags, owner)
            : await _labelPrinting!.PreviewReceivingLabelsAsync(tags, owner);
    }

    private async Task ShowReceivingLotCodeCardsAsync(
        IReadOnlyList<Model_PrintSavedLabelRow> rows
    )
    {
        if (_lotCodeCardsWindowFactory is null)
        {
            return;
        }

        var chosen = rows.Select(row => row.SourceRowId).ToHashSet(StringComparer.Ordinal);
        var loads = _savedReceivingRows
            .Where(load => chosen.Contains(load.LoadID.ToString()))
            .ToList();

        if (loads.Count == 0)
        {
            return;
        }

        var window = _lotCodeCardsWindowFactory();
        await window.ShowAsync(loads, GetOwnerHandle(), await ReadEnabledLotMarkingPartsAsync());
    }

    private async Task<IReadOnlyList<Model_PrintSavedLabelRow>> LoadDunnageSavedRowsAsync(
        CancellationToken cancellationToken
    )
    {
        _ = cancellationToken;
        var result = await _dunnageService!.GetActiveLabelDataAsync();
        if (!result.IsSuccess)
        {
            throw new InvalidOperationException(result.ErrorMessage);
        }

        _savedDunnageRows = result.Data ?? new List<Model_DunnageLoad>();
        var vendorNames = await ResolveVendorNamesAsync(_savedDunnageRows);

        return Helper_PrintLabelsLabelRows.BuildDunnageSavedRows(
            _savedDunnageRows,
            vendorNames
        );
    }

    private async Task<Model_PrintJobResult> PrintDunnageSavedRowsAsync(
        IReadOnlyList<Model_PrintSavedLabelRow> rows,
        bool isMini,
        IntPtr ownerWindowHandle
    )
    {
        var chosen = rows.Select(row => row.SourceRowId).ToHashSet(StringComparer.Ordinal);
        var loads = _savedDunnageRows
            .Where(load => chosen.Contains(load.LoadUuid.ToString()))
            .ToList();

        if (loads.Count == 0)
        {
            return Refused("No saved row matched what was ticked, so nothing was printed.");
        }

        var tags = Helper_DunnageLabelContent.BuildAll(loads);
        var owner = ownerWindowHandle != IntPtr.Zero ? ownerWindowHandle : GetOwnerHandle();

        return isMini
            ? await _labelPrinting!.PreviewDunnageMiniLabelsAsync(tags, owner)
            : await _labelPrinting!.PreviewDunnageLabelsAsync(tags, owner);
    }

    private async Task<IReadOnlyDictionary<string, string>> ResolveVendorNamesAsync(
        IReadOnlyList<Model_DunnageLoad> loads
    )
    {
        var vendorNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (_inforVisual is null)
        {
            return vendorNames;
        }

        foreach (
            var poNumber in loads
                .Select(load => load.PoNumber?.Trim() ?? string.Empty)
                .Distinct()
        )
        {
            if (
                poNumber.Length == 0
                || vendorNames.ContainsKey(poNumber)
                || Helper_DunnagePoNumber.IsValidLookupInput(poNumber) is false
            )
            {
                continue;
            }

            try
            {
                var result = await _inforVisual.GetPOWithPartsAsync(poNumber);
                vendorNames[poNumber] = result.IsSuccess
                    ? result.Data?.Vendor?.Trim() ?? string.Empty
                    : string.Empty;
            }
            catch (Exception ex)
            {
                vendorNames[poNumber] = string.Empty;
                _logger.LogWarning(
                    $"Vendor lookup failed for dunnage PO {poNumber}: {ex.Message}",
                    nameof(ViewModel_LabelPrinting_OtherLabels)
                );
            }
        }

        return vendorNames;
    }

    private async Task ShowEndOfDayReportDialogAsync()
    {
        if (_printDocuments is null)
        {
            ShowStatus("The report printer is not available.", InfoBarSeverity.Warning);
            return;
        }

        var xamlRoot = TryGetXamlRoot();
        if (xamlRoot is null)
        {
            return;
        }

        var dialogViewModel = new ViewModel_LabelPrinting_EndOfDayReportDialog();
        var dialog = new Dialog_LabelPrinting_EndOfDayReport(dialogViewModel)
        {
            XamlRoot = xamlRoot,
        };

        if (await dialog.ShowAsync() != ContentDialogResult.Primary)
        {
            return;
        }

        var result = await _printDocuments.PreviewEndOfDayReportAsync(
            dialogViewModel.BuildInput(),
            GetOwnerHandle()
        );
        ShowPrintResult(result);
    }

    private async Task ShowDeliveryScheduleDialogAsync()
    {
        if (_printDocuments is null)
        {
            ShowStatus("The report printer is not available.", InfoBarSeverity.Warning);
            return;
        }

        var xamlRoot = TryGetXamlRoot();
        if (xamlRoot is null)
        {
            return;
        }

        var dialogViewModel = new ViewModel_LabelPrinting_DeliveryScheduleDialog();
        var dialog = new Dialog_LabelPrinting_DeliverySchedule(dialogViewModel)
        {
            XamlRoot = xamlRoot,
        };

        if (await dialog.ShowAsync() != ContentDialogResult.Primary)
        {
            return;
        }

        var result = await _printDocuments.PreviewDeliveryScheduleAsync(
            dialogViewModel.BuildInput(),
            GetOwnerHandle()
        );
        ShowPrintResult(result);
    }

    private async Task ShowReceivingAnalyticsDialogAsync()
    {
        if (_printDocuments is null)
        {
            ShowStatus("The report printer is not available.", InfoBarSeverity.Warning);
            return;
        }

        var xamlRoot = TryGetXamlRoot();
        if (xamlRoot is null)
        {
            return;
        }

        var dialogViewModel = new ViewModel_LabelPrinting_ReceivingAnalyticsDialog();
        var dialog = new Dialog_LabelPrinting_ReceivingAnalytics(dialogViewModel)
        {
            XamlRoot = xamlRoot,
        };

        if (await dialog.ShowAsync() != ContentDialogResult.Primary)
        {
            return;
        }

        var result = await _printDocuments.PreviewReceivingAnalyticsAsync(
            dialogViewModel.BuildInput(),
            GetOwnerHandle()
        );
        ShowPrintResult(result);
    }

    private async Task ShowPartDossierDialogAsync()
    {
        if (_printDocuments is null)
        {
            ShowStatus("The report printer is not available.", InfoBarSeverity.Warning);
            return;
        }

        var xamlRoot = TryGetXamlRoot();
        if (xamlRoot is null)
        {
            return;
        }

        var dialogViewModel = new ViewModel_LabelPrinting_PartDossierDialog();
        var dialog = new Dialog_LabelPrinting_PartDossier(dialogViewModel)
        {
            XamlRoot = xamlRoot,
        };

        if (await dialog.ShowAsync() != ContentDialogResult.Primary)
        {
            return;
        }

        var result = await _printDocuments.PreviewPartDossierAsync(
            dialogViewModel.BuildInput(),
            GetOwnerHandle()
        );
        ShowPrintResult(result);
    }

    private async Task ShowTransactionSheetDialogAsync()
    {
        if (_printDocuments is null)
        {
            ShowStatus("The report printer is not available.", InfoBarSeverity.Warning);
            return;
        }

        var xamlRoot = TryGetXamlRoot();
        if (xamlRoot is null)
        {
            return;
        }

        var dialogViewModel = new ViewModel_LabelPrinting_TransactionSheetDialog();
        var dialog = new Dialog_LabelPrinting_TransactionSheet(dialogViewModel)
        {
            XamlRoot = xamlRoot,
        };

        if (await dialog.ShowAsync() != ContentDialogResult.Primary)
        {
            return;
        }

        var result = await _printDocuments.PreviewTransactionSheetAsync(
            dialogViewModel.BuildInput(),
            GetOwnerHandle()
        );
        ShowPrintResult(result);
    }

    private async Task ShowHeatLotReportDialogAsync()
    {
        if (_printDocuments is null)
        {
            ShowStatus("The report printer is not available.", InfoBarSeverity.Warning);
            return;
        }

        var xamlRoot = TryGetXamlRoot();
        if (xamlRoot is null)
        {
            return;
        }

        var partOptions = new List<string>();
        try
        {
            var partsResult = await _printDocuments.LoadHeatLotPartOptionsAsync();
            if (partsResult.IsSuccess && partsResult.Data is not null)
            {
                partOptions.AddRange(partsResult.Data);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                $"Could not load the enabled lot-marking parts: {ex.Message}",
                nameof(ViewModel_LabelPrinting_OtherLabels)
            );
        }

        var dialogViewModel = new ViewModel_LabelPrinting_HeatLotReportDialog(partOptions);
        var dialog = new Dialog_LabelPrinting_HeatLotReport(dialogViewModel)
        {
            XamlRoot = xamlRoot,
        };

        if (await dialog.ShowAsync() != ContentDialogResult.Primary)
        {
            return;
        }

        var result = await _printDocuments.PreviewHeatLotReportAsync(
            dialogViewModel.BuildInput(),
            GetOwnerHandle()
        );
        ShowPrintResult(result);
    }

    private async Task ShowNonInventoriedBookDialogAsync()
    {
        if (_printDocuments is null)
        {
            ShowStatus("The report printer is not available.", InfoBarSeverity.Warning);
            return;
        }

        var xamlRoot = TryGetXamlRoot();
        if (xamlRoot is null)
        {
            return;
        }

        var groupsResult = await _printDocuments.LoadDunnageBookGroupsAsync();
        if (!groupsResult.IsSuccess || groupsResult.Data is null)
        {
            ShowStatus(
                groupsResult.ErrorMessage ?? "The non-inventoried parts could not be loaded.",
                InfoBarSeverity.Warning
            );
            return;
        }

        var dialogViewModel = new ViewModel_LabelPrinting_NonInventoriedBookDialog(
            groupsResult.Data
        );
        var dialog = new Dialog_LabelPrinting_NonInventoriedBook(dialogViewModel)
        {
            XamlRoot = xamlRoot,
        };

        if (await dialog.ShowAsync() != ContentDialogResult.Primary)
        {
            return;
        }

        var result = await _printDocuments.PreviewNonInventoriedBookAsync(
            dialogViewModel.BuildInput(),
            GetOwnerHandle()
        );
        ShowPrintResult(result);
    }

    private async Task ShowMessageLabelDialogAsync()
    {
        if (_labelPrinting is null)
        {
            ShowStatus(
                "The application label printer is not available. Print the message label through LabelView instead.",
                InfoBarSeverity.Warning
            );
            return;
        }

        var xamlRoot = TryGetXamlRoot();
        if (xamlRoot is null)
        {
            return;
        }

        var dialogViewModel = new ViewModel_LabelPrinting_MessageLabelDialog(
            _labelPrinting,
            _inforVisual,
            _logger
        );
        var dialog = new Dialog_LabelPrinting_MessageLabel(dialogViewModel)
        {
            XamlRoot = xamlRoot,
        };

        if (await dialog.ShowAsync() != ContentDialogResult.Primary)
        {
            return;
        }

        var result = await _labelPrinting.PreviewMessageLabelsAsync(
            dialogViewModel.BuildLabels(),
            GetOwnerHandle()
        );
        ShowPrintResult(result);
    }

    private Microsoft.UI.Xaml.XamlRoot? TryGetXamlRoot()
    {
        var xamlRoot = _windowService?.GetXamlRoot();
        if (xamlRoot is null)
        {
            ShowStatus("Unable to display the dialog.", InfoBarSeverity.Warning);
        }

        return xamlRoot;
    }

    private IntPtr GetOwnerHandle() => GetWindowHandle?.Invoke() ?? IntPtr.Zero;

    private void ShowPrintResult(Model_PrintJobResult result) =>
        ShowStatus(
            Helper_SharedPrintResultText.Describe(result),
            result.Outcome == Enum_PrintJobOutcome.Sent
                ? InfoBarSeverity.Success
                : result.Outcome == Enum_PrintJobOutcome.Cancelled
                    ? InfoBarSeverity.Informational
                    : InfoBarSeverity.Warning
        );

    private static Model_PrintJobResult Refused(string message) =>
        new()
        {
            JobId = Guid.NewGuid().ToString("N"),
            Outcome = Enum_PrintJobOutcome.Refused,
            Message = message,
        };
}
