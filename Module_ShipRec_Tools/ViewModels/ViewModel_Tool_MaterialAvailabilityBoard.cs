using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;
using MTM_Receiving_Application.Module_Core.Models.Reporting;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_ShipRec_Tools.Helpers;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;
using MTM_Receiving_Application.Module_Receiving.Settings;
using MTM_Receiving_Application.Module_Shared.Contracts.Lookup;
using MTM_Receiving_Application.Module_Shared.Models.Lookup;
using MTM_Receiving_Application.Module_Shared.ViewModels;
using MTM_Receiving_Application.Module_ShipRec_Tools.Contracts;
using MTM_Receiving_Application.Module_ShipRec_Tools.Models;

namespace MTM_Receiving_Application.Module_ShipRec_Tools.ViewModels;

/// <summary>
/// ViewModel for the location and part-based material availability board.
/// </summary>
public partial class ViewModel_Tool_MaterialAvailabilityBoard : ViewModel_Shared_Base
{
    private const string DefaultWarehouseCode = "002";
    private const string MockModalLocationSearchTerm = "T-00";
    private const string MockModalPartSearchTerm = "MMF0005007";

    private readonly IService_Tool_MaterialAvailabilityBoard _service;
    private readonly IService_ShipRecToolsSettings _shipRecToolsSettings;
    private readonly IService_SharedLocationRange _locationRangeService;
    private readonly IService_ReceivingSettings _receivingSettings;
    private readonly IService_SharedPrintPreviewLauncher _printPreviewLauncher;

    private readonly IService_SharedHtmlPrinter _htmlPrinter;

    /// <summary>The one result strip: it reports this page's prints and sends the last one again on request.</summary>
    public ViewModel_Shared_PrintControl PrintControl { get; }
    private readonly bool _isMockDataEnabled;

    /// <summary>
    /// Supplies the window a print is parented to, set by the view so the preview belongs to this page
    /// rather than to the application's main window.
    /// </summary>
    public Func<IntPtr>? GetWindowHandle { get; set; }

    /// <summary>
    /// Part-number prefix padding rules loaded from the same Receiving setting the Scanner
    /// Workbench lookup uses, so both boxes format a typed part number identically.
    /// </summary>
    private IReadOnlyList<Model_SharedLookupPrefixPaddingRule> _partNumberPaddingRules = (Model_SharedLookupPrefixPaddingRule[])[];

    private bool _partNumberPaddingRulesLoaded;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SearchLabel))]
    [NotifyPropertyChangedFor(nameof(SearchPlaceholder))]
    [NotifyPropertyChangedFor(nameof(IsSearchByLocation))]
    [NotifyPropertyChangedFor(nameof(IsSearchByPart))]
    [NotifyPropertyChangedFor(nameof(MockDataHintText))]
    [NotifyPropertyChangedFor(nameof(IsLocationRangeToggleVisible))]
    [NotifyPropertyChangedFor(nameof(IsLocationRangeInputVisible))]
    [NotifyPropertyChangedFor(nameof(IsSingleLocationSearchVisible))]
    public partial bool IsSearchByLocationMode { get; set; } = true;

    [ObservableProperty]
    public partial string SearchTerm { get; set; } = string.Empty;

    /// <summary>
    /// When on, the single warehouse-location box is swapped for the Start/Stop range inputs.
    /// Location mode only; switching to Part Number clears it.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsLocationRangeInputVisible))]
    [NotifyPropertyChangedFor(nameof(IsSingleLocationSearchVisible))]
    public partial bool IsLocationRangeEnabled { get; set; }

    [ObservableProperty]
    public partial string RangeStartLocation { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string RangeStopLocation { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasCards))]
    [NotifyPropertyChangedFor(nameof(ShowFlatCards))]
    [NotifyPropertyChangedFor(nameof(ShowGroupedCards))]
    public partial ObservableCollection<Model_Tool_MaterialAvailabilityCard> Cards { get; set; } = new();

    /// <summary>
    /// Collapsible per-location sections. Populated only when the board was loaded from a
    /// location range; the flat <see cref="Cards"/> list holds the same cards for printing.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowFlatCards))]
    [NotifyPropertyChangedFor(nameof(ShowGroupedCards))]
    public partial ObservableCollection<Model_Tool_MaterialAvailabilityLocationGroup> CardGroups { get; set; } = new();

    [ObservableProperty]
    public partial string SelectedLookAheadOption { get; set; } = "30";

    /// <summary>
    /// First day of the receipt window used for the skids / packages count printed on the
    /// transaction sheet. Unset means "today" (see <see cref="ResolveReceiptDateRange"/>).
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasReceiptDateRange))]
    [NotifyPropertyChangedFor(nameof(ReceiptDateRangeButtonLabel))]
    public partial DateTimeOffset? ReceiptsFromDate { get; set; }

    /// <summary>Last day of the receipt window; also defaults to today when unset.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasReceiptDateRange))]
    [NotifyPropertyChangedFor(nameof(ReceiptDateRangeButtonLabel))]
    public partial DateTimeOffset? ReceiptsToDate { get; set; }

    public Func<
        IReadOnlyList<Model_FuzzySearchResult>,
        string,
        Task<Model_FuzzySearchResult?>
    >? ShowFuzzyPickerAsync { get; set; }

    /// <summary>
    /// Asks what to print — the part dossier or the write-in transaction sheet — before the preview opens.
    /// </summary>
    public Func<Task<bool?>>? SelectPrintModeAsync { get; set; }

    public Func<
        ViewModel_Dialog_MaterialAvailabilityIncomingDetails,
        Task
    >? ShowIncomingMaterialDetailsAsync { get; set; }

    public Func<
        ViewModel_Dialog_MaterialAvailabilityWorkOrderDetails,
        Task
    >? ShowWorkOrderDetailsDialogAsync { get; set; }

    public IReadOnlyList<string> LookAheadOptions { get; } = (string[])["30", "60", "90", "All"];

    public bool IsSearchByLocation => IsSearchByLocationMode;

    public bool IsSearchByPart => !IsSearchByLocationMode;

    public string SearchLabel => IsSearchByLocationMode ? "Location:" : "Part Number:";

    public string SearchPlaceholder => IsSearchByLocationMode ? "e.g. RECV" : "e.g. MMC0000658";

    /// <summary>True when the range toggle should be offered (warehouse-location mode only).</summary>
    public bool IsLocationRangeToggleVisible => IsSearchByLocationMode;

    /// <summary>True when the Start/Stop range inputs replace the single location box.</summary>
    public bool IsLocationRangeInputVisible => IsSearchByLocationMode && IsLocationRangeEnabled;

    /// <summary>True when the single search box should be shown instead.</summary>
    public bool IsSingleLocationSearchVisible => !IsLocationRangeInputVisible;

    /// <summary>
    /// The selector does not hide rows; it marks dates that fall beyond the chosen window. The
    /// label says "Highlight" so it does not promise a filter.
    /// </summary>
    public string LookAheadLabel => "Highlight window:";

    /// <summary>True when the operator picked a receipt window for the skid / package counts.</summary>
    public bool HasReceiptDateRange => ReceiptsFromDate.HasValue || ReceiptsToDate.HasValue;

    /// <summary>
    /// Date range flyout button caption. Shows the active receipt window so the operator can see
    /// which window the printed skid / package counts will use.
    /// </summary>
    public string ReceiptDateRangeButtonLabel
    {
        get
        {
            if (HasReceiptDateRange is false)
            {
                return "Date Range";
            }

            var (start, end) = ResolveReceiptDateRange();
            return start == end
                ? $"Receipts {FormatReceiptDateShort(start)}"
                : $"Receipts {FormatReceiptDateShort(start)}-{FormatReceiptDateShort(end)}";
        }
    }

    private static string FormatReceiptDate(DateTime date)
    {
        return date.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture);
    }

    private static string FormatReceiptDateShort(DateTime date)
    {
        return date.ToString("MM/dd", CultureInfo.InvariantCulture);
    }

    public bool HasCards => Cards.Count > 0;

    /// <summary>
    /// True when the board was loaded from a location range, so results are shown as one
    /// collapsible section per location instead of a flat card list.
    /// </summary>
    public bool ShowGroupedCards => CardGroups.Count > 0;

    /// <summary>True when the flat card list should be shown instead of the location sections.</summary>
    public bool ShowFlatCards => ShowGroupedCards is false && Cards.Count > 0;

    public bool IsMockDataHintVisible => _isMockDataEnabled;

    public string MockDataHintText =>
        _isMockDataEnabled is false ? string.Empty
        : IsSearchByLocationMode
            ? $"Mock data is enabled. Search location {MockModalLocationSearchTerm} to load a card that supports both detail windows."
        : $"Mock data is enabled. Search part {MockModalPartSearchTerm} to load a card that supports both detail windows.";

    public ViewModel_Tool_MaterialAvailabilityBoard(
        IService_Tool_MaterialAvailabilityBoard service,
        IService_ShipRecToolsSettings shipRecToolsSettings,
        IService_SharedLocationRange locationRangeService,
        IService_AppSettings appSettings,
        IService_ReceivingSettings receivingSettings,
        IService_ErrorHandler errorHandler,
        IService_LoggingUtility logger,
        IService_Notification notificationService,
        IService_SharedPrintPreviewLauncher printPreviewLauncher,
        IService_SharedHtmlPrinter htmlPrinter
    )
        : base(errorHandler, logger, notificationService)
    {
        ArgumentNullException.ThrowIfNull(service);
        ArgumentNullException.ThrowIfNull(shipRecToolsSettings);
        ArgumentNullException.ThrowIfNull(locationRangeService);
        ArgumentNullException.ThrowIfNull(appSettings);
        ArgumentNullException.ThrowIfNull(receivingSettings);
        _service = service;
        _shipRecToolsSettings = shipRecToolsSettings;
        _locationRangeService = locationRangeService;
        _receivingSettings = receivingSettings;
        _printPreviewLauncher =
            printPreviewLauncher ?? throw new ArgumentNullException(nameof(printPreviewLauncher));
        _htmlPrinter = htmlPrinter ?? throw new ArgumentNullException(nameof(htmlPrinter));

        // This board prints by asking what to print and handing the document to the browser, so its button
        // is a plain print button like every other surface's.
        PrintControl = ViewModel_Shared_PrintControl.ForSurface(
            PrintTypeCatalog.NormalPrintPaperKey,
            "This board",
            _printPreviewLauncher,
            printAction: PrintFromControlAsync
        );
        _isMockDataEnabled = appSettings.GetUseInforVisualMockData();

        // An empty board has nothing to print, so the strip starts disabled until a search loads cards.
        PrintControl.SetPrintableContent(Cards.Count > 0);
    }

    partial void OnCardsChanged(ObservableCollection<Model_Tool_MaterialAvailabilityCard> value)
    {
        PrintControl.SetPrintableContent(value.Count > 0);
    }

    /// <summary>
    /// Shows the shared guidance message for the Material Availability Board when it becomes active.
    /// </summary>
    public void ActivateView()
    {
        SetLocalStatus(
            IsSearchByLocationMode
                ? "Enter a location and click Search."
                : "Enter a part number and click Search."
        );
    }

    [RelayCommand]
    private void SetSearchByLocation()
    {
        IsSearchByLocationMode = true;
        SearchTerm = string.Empty;
        ReplaceCards(Array.Empty<Model_Tool_MaterialAvailabilityCard>());
        SetLocalStatus("Enter a location and click Search.");
    }

    [RelayCommand]
    private void SetSearchByPart()
    {
        IsSearchByLocationMode = false;

        // The range only applies to locations, so Part Number mode always returns
        // to the single search box.
        IsLocationRangeEnabled = false;

        SearchTerm = string.Empty;
        ReplaceCards(Array.Empty<Model_Tool_MaterialAvailabilityCard>());
        SetLocalStatus("Enter a part number and click Search.");
    }

    [RelayCommand]
    private async Task SearchAsync()
    {
        if (string.IsNullOrWhiteSpace(SearchTerm))
        {
            await _errorHandler.ShowUserErrorAsync(
                $"Please enter a {(IsSearchByLocationMode ? "location" : "part number")} to search.",
                "Input Required",
                nameof(SearchAsync)
            );
            return;
        }

        try
        {
            IsBusy = true;

            // Same normalization the Scanner Workbench lookup box applies before it validates,
            // so "va001" resolves as "V-A0-01" and a short part number is prefix-padded.
            SearchTerm = await FormatSearchTermAsync(SearchTerm);
            SetLocalStatus($"Searching for '{SearchTerm.Trim()}'…");

            if (IsSearchByLocationMode)
            {
                var confirmedLocation = await ResolveLocationAsync(SearchTerm);
                if (confirmedLocation is null)
                {
                    return;
                }

                SearchTerm = confirmedLocation.Label;
                await LoadBoardByLocationAsync(confirmedLocation.Key, GetSelectedLookAheadDays());
            }
            else
            {
                var confirmedPart = await ResolvePartAsync(SearchTerm);
                if (confirmedPart is null)
                {
                    return;
                }

                SearchTerm = confirmedPart.Label;
                await LoadBoardByPartAsync(confirmedPart.Key, GetSelectedLookAheadDays());
            }
        }
        catch (Exception ex)
        {
            _errorHandler.HandleException(
                ex,
                Enum_ErrorSeverity.Medium,
                nameof(SearchAsync),
                nameof(ViewModel_Tool_MaterialAvailabilityBoard)
            );
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void Clear()
    {
        SearchTerm = string.Empty;
        ReplaceCards(Array.Empty<Model_Tool_MaterialAvailabilityCard>());
        SetLocalStatus(
            IsSearchByLocationMode
                ? "Enter a location and click Search."
                : "Enter a part number and click Search."
        );
    }

    /// <summary>
    /// Loads the board for every location in the operator-entered Start/Stop range. Each location
    /// becomes its own card group, marked with a header strip, so a range reads as one section per
    /// location instead of one undifferentiated list.
    /// </summary>
    [RelayCommand]
    private async Task LoadLocationRangeAsync()
    {
        if (
            string.IsNullOrWhiteSpace(RangeStartLocation)
            || string.IsNullOrWhiteSpace(RangeStopLocation)
        )
        {
            await _errorHandler.ShowUserErrorAsync(
                "Enter both a start and a stop location for the range.",
                "Input Required",
                nameof(LoadLocationRangeAsync)
            );
            return;
        }

        try
        {
            IsBusy = true;
            SetLocalStatus(
                $"Resolving the location range {RangeStartLocation} to {RangeStopLocation}…"
            );

            var rangeResult = await _locationRangeService.ResolveRangeAsync(
                RangeStartLocation,
                RangeStopLocation,
                DefaultWarehouseCode
            );

            if (!rangeResult.IsSuccess || rangeResult.Data is null)
            {
                ReplaceCards(Array.Empty<Model_Tool_MaterialAvailabilityCard>());
                SetLocalStatus(
                    string.IsNullOrWhiteSpace(rangeResult.ErrorMessage)
                        ? "The location range could not be resolved."
                        : rangeResult.ErrorMessage,
                    InfoBarSeverity.Warning
                );
                return;
            }

            var range = rangeResult.Data;

            // Show the canonical values back so the operator sees the formatted range.
            RangeStartLocation = range.StartLocation;
            RangeStopLocation = range.StopLocation;

            if (range.Locations.Count == 0)
            {
                ReplaceCards(Array.Empty<Model_Tool_MaterialAvailabilityCard>());
                SetLocalStatus(
                    $"No locations exist between {range.StartLocation} and {range.StopLocation}.",
                    InfoBarSeverity.Warning
                );
                return;
            }

            var lookAheadDays = GetSelectedLookAheadDays();
            var allCards = new List<Model_Tool_MaterialAvailabilityCard>();
            var locationGroups = new List<Model_Tool_MaterialAvailabilityLocationGroup>();

            foreach (var location in range.Locations)
            {
                var boardResult = await _service.GetBoardByLocationAsync(
                    location,
                    DefaultWarehouseCode,
                    lookAheadDays
                );

                if (!boardResult.IsSuccess || boardResult.Data is null)
                {
                    ReplaceCards(Array.Empty<Model_Tool_MaterialAvailabilityCard>());
                    SetLocalStatus(
                        string.IsNullOrWhiteSpace(boardResult.ErrorMessage)
                            ? $"The board for location {location} could not be loaded."
                            : boardResult.ErrorMessage,
                        InfoBarSeverity.Warning
                    );
                    return;
                }

                var locationCards = boardResult.Data;
                if (locationCards.Count == 0)
                {
                    continue;
                }

                // One collapsible section per location so the operator can collapse the
                // locations they are not working while keeping the location headers in view.
                var group = new Model_Tool_MaterialAvailabilityLocationGroup
                {
                    LocationId = location,
                };

                foreach (var card in locationCards)
                {
                    group.Cards.Add(card);
                    allCards.Add(card);
                }

                locationGroups.Add(group);
            }

            ReplaceCards(allCards, locationGroups);
            SearchTerm = $"{range.StartLocation} to {range.StopLocation}";

            var status =
                allCards.Count > 0
                    ? $"Found {allCards.Count} part card(s) across {range.Locations.Count} location(s) from {range.StartLocation} to {range.StopLocation}."
                    : $"No positive-quantity parts were found in the {range.Locations.Count} location(s) from {range.StartLocation} to {range.StopLocation}.";

            if (range.WasSwapped)
            {
                status +=
                    " Start and stop were swapped so the range runs in warehouse order.";
            }

            if (range.WasTruncated)
            {
                status +=
                    $" The range was limited to the first {_locationRangeService.MaxLocationsInRange} locations.";
            }

            SetLocalStatus(status);
        }
        catch (Exception ex)
        {
            _errorHandler.HandleException(
                ex,
                Enum_ErrorSeverity.Medium,
                nameof(LoadLocationRangeAsync),
                nameof(ViewModel_Tool_MaterialAvailabilityBoard)
            );
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    /// Applies today's date when the page is entered and no receipt range has been chosen yet.
    /// A range the operator already set is left untouched.
    /// </summary>
    public void EnsureReceiptDateRangeDefault()
    {
        if (HasReceiptDateRange)
        {
            return;
        }

        var today = new DateTimeOffset(DateTime.Today);
        ReceiptsFromDate = today;
        ReceiptsToDate = today;
    }

    /// <summary>
    /// Resolves the receipt window used for the skid / package counts on the transaction sheet.
    /// Both pickers empty means "today"; a single bound means that single day.
    /// </summary>
    public (DateTime Start, DateTime End) ResolveReceiptDateRange()
    {
        var today = DateTime.Today;
        var start = ReceiptsFromDate?.Date ?? ReceiptsToDate?.Date ?? today;
        var end = ReceiptsToDate?.Date ?? ReceiptsFromDate?.Date ?? today;

        return start <= end ? (start, end) : (end, start);
    }

    [RelayCommand]
    private void ApplyReceiptDateRange()
    {
        var (start, end) = ResolveReceiptDateRange();
        ReceiptsFromDate = new DateTimeOffset(start);
        ReceiptsToDate = new DateTimeOffset(end);

        SetLocalStatus(
            start == end
                ? $"Skid / package counts on the transaction sheet will use receipts from {FormatReceiptDate(start)}."
                : $"Skid / package counts on the transaction sheet will use receipts from {FormatReceiptDate(start)} to {FormatReceiptDate(end)}."
        );
    }

    [RelayCommand]
    private void ClearReceiptDateRange()
    {
        ReceiptsFromDate = null;
        ReceiptsToDate = null;
        SetLocalStatus(
            "Skid / package counts on the transaction sheet will use today's receipts."
        );
    }

    [RelayCommand]
    private async Task PrintAsync()
    {
        if (!HasCards)
        {
            SetLocalStatus(
                "Search and load material cards before printing.",
                InfoBarSeverity.Warning
            );
            return;
        }

        try
        {
            IsBusy = true;
            var useTransactionSheet = false;
            if (SelectPrintModeAsync is not null)
            {
                var selection = await SelectPrintModeAsync();
                if (!selection.HasValue)
                {
                    SetLocalStatus("Print cancelled.", InfoBarSeverity.Informational);
                    return;
                }

                useTransactionSheet = selection.Value;
            }

            SetLocalStatus(
                useTransactionSheet
                    ? "Opening the Stock & Supply transaction sheet…"
                    : "Opening the Stock & Supply report…"
            );

            if (IsSearchByLocationMode && HasReceiptDateRange is false)
            {
                var today = new DateTimeOffset(DateTime.Today);
                ReceiptsFromDate = today;
                ReceiptsToDate = today;
            }

            var (receiptStart, receiptEnd) = ResolveReceiptDateRange();
            string html;
            string title;

            if (useTransactionSheet)
            {
                var sheetResult = await _service.BuildTransactionSheetHtmlAsync(
                    Cards,
                    SearchTerm,
                    receiptStart,
                    receiptEnd
                );

                if (!sheetResult.IsSuccess || string.IsNullOrWhiteSpace(sheetResult.Data))
                {
                    SetLocalStatus(sheetResult.ErrorMessage, InfoBarSeverity.Warning);
                    return;
                }

                html = sheetResult.Data;
                title = Helper_Tool_MaterialAvailabilityTransactionSheet.SheetTitle;
            }
            else
            {
                html = Helper_Tool_MaterialAvailabilityPartDossier.BuildDocument(
                    Cards,
                    SearchLabel.TrimEnd(':'),
                    SearchTerm,
                    DefaultWarehouseCode,
                    SelectedLookAheadOption
                );
                title = Helper_Tool_MaterialAvailabilityPartDossier.ReportTitle;
            }

            // Both documents are laid out in CSS, so the browser is the renderer and the pager: it opens the
            // file and raises its own print dialog, and nothing here pages, rasterises or previews.
            var printResult = await _htmlPrinter.PrintAsync(
                html,
                title,
                PrintTypeCatalog.NormalPrintPaperKey
            );

            PrintControl.ShowResult(printResult);

            SetLocalStatus(
                Helper_SharedPrintResultText.Describe(printResult),
                printResult.Outcome == Enum_PrintJobOutcome.Sent
                    ? InfoBarSeverity.Success
                    : InfoBarSeverity.Warning
            );
        }
        catch (Exception ex)
        {
            _errorHandler.HandleException(
                ex,
                Enum_ErrorSeverity.Medium,
                nameof(PrintAsync),
                nameof(ViewModel_Tool_MaterialAvailabilityBoard)
            );
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task<Model_FuzzySearchResult?> ResolveLocationAsync(string rawInput)
    {
        var normalizedInput = rawInput.Trim().ToUpperInvariant();
        var exactMatchResult = await _service.LocationExistsAsync(
            normalizedInput,
            DefaultWarehouseCode
        );
        if (!exactMatchResult.IsSuccess)
        {
            SetLocalStatus(exactMatchResult.ErrorMessage, InfoBarSeverity.Warning);
            return null;
        }

        if (exactMatchResult.Data)
        {
            return new Model_FuzzySearchResult
            {
                Key = normalizedInput,
                Label = normalizedInput,
                Detail = $"Warehouse {DefaultWarehouseCode}",
            };
        }

        var fuzzySearchResult = await _service.FuzzySearchLocationsAsync(
            normalizedInput,
            DefaultWarehouseCode
        );
        if (!fuzzySearchResult.IsSuccess || fuzzySearchResult.Data is null)
        {
            SetLocalStatus(fuzzySearchResult.ErrorMessage, InfoBarSeverity.Warning);
            return null;
        }

        if (fuzzySearchResult.Data.Count == 0)
        {
            SetLocalStatus(
                $"No locations found matching '{normalizedInput}'.",
                InfoBarSeverity.Warning
            );
            return null;
        }

        return await ConfirmCandidateAsync(fuzzySearchResult.Data, "Select Location");
    }

    private async Task<Model_FuzzySearchResult?> ResolvePartAsync(string rawInput)
    {
        var normalizedInput = rawInput.Trim().ToUpperInvariant();
        var exactMatchResult = await _service.PartExistsAsync(normalizedInput);
        if (!exactMatchResult.IsSuccess)
        {
            SetLocalStatus(exactMatchResult.ErrorMessage, InfoBarSeverity.Warning);
            return null;
        }

        if (exactMatchResult.Data)
        {
            return new Model_FuzzySearchResult { Key = normalizedInput, Label = normalizedInput };
        }

        var fuzzySearchResult = await _service.FuzzySearchPartsAsync(normalizedInput);
        if (!fuzzySearchResult.IsSuccess || fuzzySearchResult.Data is null)
        {
            SetLocalStatus(fuzzySearchResult.ErrorMessage, InfoBarSeverity.Warning);
            return null;
        }

        if (fuzzySearchResult.Data.Count == 0)
        {
            SetLocalStatus(
                $"No part numbers found matching '{normalizedInput}'.",
                InfoBarSeverity.Warning
            );
            return null;
        }

        return await ConfirmCandidateAsync(fuzzySearchResult.Data, "Select Part Number");
    }

    private async Task<Model_FuzzySearchResult?> ConfirmCandidateAsync(
        IReadOnlyList<Model_FuzzySearchResult> candidates,
        string dialogTitle
    )
    {
        if (candidates.Count == 1)
        {
            return candidates[0];
        }

        if (ShowFuzzyPickerAsync is null)
        {
            return candidates[0];
        }

        var picked = await ShowFuzzyPickerAsync(candidates, dialogTitle);
        if (picked is null)
        {
            SetLocalStatus("Search cancelled.", InfoBarSeverity.Informational);
        }

        return picked;
    }

    private async Task LoadBoardByLocationAsync(string locationId, int? incomingWindowDays)
    {
        var boardResult = await _service.GetBoardByLocationAsync(
            locationId,
            DefaultWarehouseCode,
            incomingWindowDays
        );
        if (!boardResult.IsSuccess || boardResult.Data is null)
        {
            SetLocalStatus(boardResult.ErrorMessage, InfoBarSeverity.Warning);
            ReplaceCards(Array.Empty<Model_Tool_MaterialAvailabilityCard>());
            return;
        }

        ReplaceCards(boardResult.Data);
        SetLocalStatus(
            Cards.Count > 0
                ? $"Found {Cards.Count} part card(s) for location {locationId}."
                : $"No positive-quantity parts were found in location {locationId}."
        );
    }

    private async Task LoadBoardByPartAsync(string partId, int? incomingWindowDays)
    {
        var boardResult = await _service.GetBoardByPartAsync(
            partId,
            DefaultWarehouseCode,
            incomingWindowDays
        );
        if (!boardResult.IsSuccess || boardResult.Data is null)
        {
            SetLocalStatus(boardResult.ErrorMessage, InfoBarSeverity.Warning);
            ReplaceCards(Array.Empty<Model_Tool_MaterialAvailabilityCard>());
            return;
        }

        ReplaceCards(boardResult.Data);
        SetLocalStatus(
            Cards.Count > 0
                ? $"Built the material board for part {partId}."
                : $"No material board data was available for part {partId}."
        );
    }

    [RelayCommand]
    private async Task ShowIncomingDetailsAsync(Model_Tool_MaterialAvailabilityCard? card)
    {
        if (card is null || ShowIncomingMaterialDetailsAsync is null)
        {
            return;
        }

        var dialogViewModel = new ViewModel_Dialog_MaterialAvailabilityIncomingDetails(
            card,
            _errorHandler,
            _logger,
            new NullNotificationServiceShim(),
            _printPreviewLauncher
        )
        {
            GetWindowHandle = GetWindowHandle,
        };

        await ShowIncomingMaterialDetailsAsync(dialogViewModel);
    }

    [RelayCommand]
    private async Task ShowWorkOrderDetailsAsync(Model_Tool_MaterialAvailabilityCard? card)
    {
        if (card?.PrimaryAssociatedPartRun is null || ShowWorkOrderDetailsDialogAsync is null)
        {
            return;
        }

        var fieldSettings = await _shipRecToolsSettings.GetMaterialAvailabilityFieldSettingsAsync();
        var dialogViewModel = new ViewModel_Dialog_MaterialAvailabilityWorkOrderDetails(
            card.PrimaryAssociatedPartRun,
            fieldSettings,
            _errorHandler,
            _logger,
            new NullNotificationServiceShim(),
            _printPreviewLauncher
        )
        {
            GetWindowHandle = GetWindowHandle,
        };

        await ShowWorkOrderDetailsDialogAsync(dialogViewModel);
    }

    private void ReplaceCards(IEnumerable<Model_Tool_MaterialAvailabilityCard> cards)
    {
        Cards = new ObservableCollection<Model_Tool_MaterialAvailabilityCard>(cards);

        // Any caller that does not supply location groups (single location or part search)
        // clears whatever grouped range results were on screen.
        CardGroups = new ObservableCollection<Model_Tool_MaterialAvailabilityLocationGroup>();
    }

    /// <summary>
    /// Replaces the board contents with location-range results: the same cards are exposed flat
    /// for printing and grouped into collapsible per-location sections for display.
    /// </summary>
    /// <param name="cards"></param>
    /// <param name="groups"></param>
    private void ReplaceCards(
        IEnumerable<Model_Tool_MaterialAvailabilityCard> cards,
        IEnumerable<Model_Tool_MaterialAvailabilityLocationGroup> groups
    )
    {
        Cards = new ObservableCollection<Model_Tool_MaterialAvailabilityCard>(cards);
        CardGroups = new ObservableCollection<Model_Tool_MaterialAvailabilityLocationGroup>(groups);
    }

    /// <summary>
    /// Applies the shared warehouse-location rule to a typed range bound so "r04" displays as
    /// "R-04" and "va001" as "V-A0-01", exactly like the location lookup used elsewhere.
    /// </summary>
    /// <param name="location">Raw location text from the Start/Stop box.</param>
    public string FormatLocation(string location)
    {
        return Helper_SharedLocationFormat.FormatOrPassThrough(location);
    }

    /// <summary>
    /// Formats the single search box the same way the Scanner Workbench lookup box does: a
    /// warehouse location becomes its canonical form ("va001" to "V-A0-01", "r04" to "R-04"),
    /// and a part number is trimmed, upper-cased, and prefix-padded with the configured rules.
    /// </summary>
    /// <param name="rawInput">Text exactly as typed or scanned into the search box.</param>
    /// <returns>The canonical value to display and search with.</returns>
    public async Task<string> FormatSearchTermAsync(string rawInput)
    {
        if (IsSearchByLocationMode)
        {
            return Helper_SharedLocationFormat.FormatOrPassThrough(rawInput);
        }

        await EnsurePartNumberPaddingRulesLoadedAsync();
        return Helper_SharedPartNumberFormat.FormatOrPassThrough(
            rawInput,
            _partNumberPaddingRules
        );
    }

    /// <summary>
    /// Loads the Receiving part-number padding rules the first time a part number is formatted,
    /// then keeps them for the life of the view so focus-loss formatting stays synchronous.
    /// </summary>
    private async Task EnsurePartNumberPaddingRulesLoadedAsync()
    {
        if (_partNumberPaddingRulesLoaded)
        {
            return;
        }

        // Set before the first await so a second focus-loss cannot start an overlapping load.
        _partNumberPaddingRulesLoaded = true;

        try
        {
            if (
                await _receivingSettings.GetBoolAsync(
                    ReceivingSettingsKeys.PartNumberPadding.Enabled
                ) is false
            )
            {
                _partNumberPaddingRules = (Model_SharedLookupPrefixPaddingRule[])[];
                return;
            }

            var rulesJson = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.PartNumberPadding.RulesJson
            );
            _partNumberPaddingRules = Helper_SharedPartNumberFormat.ParseRules(rulesJson);
        }
        catch (Exception ex)
        {
            // Formatting is a convenience: a settings read failure must not block the search.
            _logger.LogError(
                "Failed to load part number padding rules for the material availability board.",
                ex
            );
            _partNumberPaddingRules = (Model_SharedLookupPrefixPaddingRule[])[];
        }
    }

    private int? GetSelectedLookAheadDays()
    {
        return string.Equals(SelectedLookAheadOption, "All", StringComparison.OrdinalIgnoreCase)
                ? null
            : int.TryParse(SelectedLookAheadOption, out var days) ? days
            : 30;
    }

    private void SetLocalStatus(
        string? message,
        InfoBarSeverity severity = InfoBarSeverity.Informational
    )
    {
        ShowStatus(message ?? string.Empty, severity);
    }

    private sealed partial class NullNotificationServiceShim : IService_Notification
    {
        public string StatusMessage => string.Empty;

        public InfoBarSeverity StatusSeverity => InfoBarSeverity.Informational;

        public bool IsStatusOpen { get; set; }

        public string StatusActionLabel => string.Empty;

        public bool IsStatusActionVisible => false;

        public event PropertyChangedEventHandler? PropertyChanged
        {
            add { }
            remove { }
        }

        public void ShowStatus(
            string message,
            InfoBarSeverity severity = InfoBarSeverity.Informational
        ) { }

        public void ShowStatusWithAction(
            string message,
            InfoBarSeverity severity,
            string actionLabel,
            Func<Task> action
        ) { }

        public Task ExecuteStatusActionAsync()
        {
            return Task.CompletedTask;
        }

        public void ClearStatusAction() { }
    }

    /// <summary>
    /// Prints from the strip: the surface's own print action, so the one control is where an operator prints
    /// from and the strip is where the outcome is read.
    /// </summary>
    /// <returns>The job's result.</returns>
    private async Task<Model_PrintJobResult> PrintFromControlAsync()
    {
        await PrintAsync();

        return PrintControl.Result
            ?? new Model_PrintJobResult
            {
                JobId = Guid.NewGuid().ToString("N"),
                Outcome = Enum_PrintJobOutcome.Refused,
                Message = "Nothing was printed.",
            };
    }
}
