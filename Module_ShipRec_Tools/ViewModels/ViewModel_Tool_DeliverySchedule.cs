using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Helpers;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;
using MTM_Receiving_Application.Module_ShipRec_Tools.Contracts;
using MTM_Receiving_Application.Module_ShipRec_Tools.Helpers;
using MTM_Receiving_Application.Module_ShipRec_Tools.Models;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;
using MTM_Receiving_Application.Module_Shared.ViewModels;

namespace MTM_Receiving_Application.Module_ShipRec_Tools.ViewModels;

/// <summary>
/// ViewModel for the Delivery Schedule tool: the receiving-schedule grid with
/// date-range, search, scope, delivery-state, and PO-state filters. Data is read
/// from Infor Visual (read-only).
/// </summary>
public partial class ViewModel_Tool_DeliverySchedule : ViewModel_Tool_Base
{
    private readonly IService_Tool_DeliverySchedule _service;
    private readonly IService_SharedPrintPreviewLauncher _printPreviewLauncher;
    private readonly IService_SearchTokenService? _searchTokenService;

    private char SearchTokenDelimiter =>
        _searchTokenService?.Delimiter ?? Helper_SearchTokens.DefaultDelimiter;

    /// <summary>The one result strip: it reports this page's prints and sends the last one again on request.</summary>
    public ViewModel_Shared_PrintControl PrintControl { get; }

    /// <summary>
    /// Set by the view's code-behind so a print can be parented to the window that asked for it.
    /// </summary>
    public Func<IntPtr>? GetWindowHandle { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDateRange))]
    public partial DateTimeOffset? FromDate { get; set; } = DateTimeOffset.Now.Date.AddDays(-7);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDateRange))]
    public partial DateTimeOffset? ToDate { get; set; } = DateTimeOffset.Now.Date;

    [ObservableProperty]
    public partial string PartSearch { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string PoSearch { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string SupplierSearch { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string CarrierSearch { get; set; } = string.Empty;

    /// <summary>
    /// Single quick-search term that searches PO, part, supplier, and carrier at
    /// once (mapped to the four per-field search terms + SearchAll in the filter).
    /// </summary>
    [ObservableProperty]
    public partial string QuickSearch { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool SearchAll { get; set; }

    [ObservableProperty]
    public partial bool ScopeParts { get; set; } = true;

    [ObservableProperty]
    public partial bool ScopeCoils { get; set; } = true;

    [ObservableProperty]
    public partial bool ScopeFlat { get; set; } = true;

    [ObservableProperty]
    public partial bool ScopeOutside { get; set; } = true;

    [ObservableProperty]
    public partial bool ScopeUninventoried { get; set; } = true;

    /// <summary>True = only show PARTIAL lines whose received/order percentage is BELOW the threshold.</summary>
    [ObservableProperty]
    public partial bool ShowNearFilled { get; set; }

    /// <summary>Percentage threshold text (1-99) for the near-filled filter. Default "90".</summary>
    [ObservableProperty]
    public partial string NearFillPctText { get; set; } = "90";

    /// <summary>Parsed near-filled threshold, clamped to 1-99 (falls back to 90 on invalid input).</summary>
    public int NearFillPctValue =>
        int.TryParse(NearFillPctText, out var pct) ? Math.Clamp(pct, 1, 99) : 90;

    [ObservableProperty]
    public partial bool ShowOpen { get; set; } = true;

    [ObservableProperty]
    public partial bool ShowClosed { get; set; } = true;

    [ObservableProperty]
    public partial bool ShowOnTime { get; set; } = true;

    [ObservableProperty]
    public partial bool ShowLate { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    [NotifyPropertyChangedFor(nameof(EmptyStateText))]
    [NotifyPropertyChangedFor(nameof(ResultCountText))]
    public partial ObservableCollection<Model_Tool_DeliveryScheduleLine> Rows { get; set; } = [];

    /// <summary>True when a date range is present (used by the View to enable the date controls).</summary>
    public bool HasDateRange => FromDate is not null && ToDate is not null;

    /// <summary>True when no rows are displayed.</summary>
    public bool IsEmpty => Rows.Count == 0;

    public string EmptyStateText => "No receiving lines match your filters.";

    /// <summary>Result-count line shown above the grid (e.g., "Found 416 receiving line(s).").</summary>
    public string ResultCountText => $"Found {Rows.Count} receiving line{(Rows.Count == 1 ? string.Empty : "s")}.";

    public ViewModel_Tool_DeliverySchedule(
        IService_Tool_DeliverySchedule service,
        IService_ErrorHandler errorHandler,
        IService_LoggingUtility logger,
        IService_Notification notificationService,
        IService_SharedPrintPreviewLauncher printPreviewLauncher,
        IService_SearchTokenService? searchTokenService = null
    )
        : base(errorHandler, logger, notificationService)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));
        _printPreviewLauncher =
            printPreviewLauncher
            ?? throw new ArgumentNullException(nameof(printPreviewLauncher));
        _searchTokenService = searchTokenService;

        // The strip reports what this page prints, and its Print again re-sends the retained job.
        PrintControl = ViewModel_Shared_PrintControl.ForSurface(
            PrintTypeCatalog.NormalPrintPaperKey,
            "This schedule",
            _printPreviewLauncher,
            printAction: PrintFromControlAsync
        );
        ToolTitle = "Delivery Schedule";
        ToolDescription = "Review the receiving schedule by PO line with date, scope, and state filters.";
    }

    public void ActivateView()
    {
        _ = SearchAsync();
    }

    [RelayCommand]
    private async Task SearchAsync()
    {
        try
        {
            IsBusy = true;
            ShowStatus("Loading delivery schedule...", InfoBarSeverity.Informational);

            var quickTokens = Helper_SearchTokens.Split(QuickSearch, SearchTokenDelimiter);
            List<Model_Tool_DeliveryScheduleLine> rows;
            if (quickTokens.Length <= 1)
            {
                var result = await _service.SearchAsync(BuildFilter());
                if (!result.IsSuccess || result.Data is null)
                {
                    ReplaceRows(Array.Empty<Model_Tool_DeliveryScheduleLine>());
                    ShowStatus(result.ErrorMessage, InfoBarSeverity.Warning);
                    return;
                }

                rows = result.Data;
            }
            else
            {
                var intersection = await SearchAllQuickTokensAsync(quickTokens);
                if (intersection is null)
                {
                    ReplaceRows(Array.Empty<Model_Tool_DeliveryScheduleLine>());
                    return;
                }

                rows = intersection;
            }

            ReplaceRows(rows);
            ShowStatus(
                rows.Count > 0
                    ? $"Found {rows.Count} receiving line(s)."
                    : "No receiving lines match your filters.",
                rows.Count > 0 ? InfoBarSeverity.Success : InfoBarSeverity.Warning
            );
        }
        catch (Exception ex)
        {
            _errorHandler.HandleException(
                ex,
                Enum_ErrorSeverity.Medium,
                nameof(SearchAsync),
                nameof(ViewModel_Tool_DeliverySchedule)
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
        PartSearch = string.Empty;
        PoSearch = string.Empty;
        SupplierSearch = string.Empty;
        CarrierSearch = string.Empty;
        QuickSearch = string.Empty;
        SearchAll = false;
        ScopeParts = true;
        ScopeCoils = true;
        ScopeFlat = true;
        ScopeOutside = true;
        ScopeUninventoried = true;
        ShowNearFilled = false;
        NearFillPctText = "90";
        ShowOpen = true;
        ShowClosed = true;
        ShowOnTime = true;
        ShowLate = true;
        ReplaceRows(Array.Empty<Model_Tool_DeliveryScheduleLine>());
        ShowStatus("Filters cleared.", InfoBarSeverity.Informational);
    }

    [RelayCommand]
    private async Task PrintAsync()
    {
        try
        {
            if (Rows.Count == 0)
            {
                ShowStatus("Nothing to print yet. Run a search first.", InfoBarSeverity.Warning);
                return;
            }

            var request = new Model_PrintPreviewRequest(
                BuildPrintDocument(),
                PrintTypeCatalog.NormalPrintPaperKey,
                GetWindowHandle?.Invoke() ?? IntPtr.Zero
            );

            // The strip reports this job and keeps the request, so Print again re-sends this document
            // rather than re-running the search behind it (FR-057, FR-059).
            var result = await PrintControl.SendAndReportAsync(request);

            ShowStatus(
                Helper_SharedPrintResultText.Describe(result),
                result.Outcome == Enum_PrintJobOutcome.Sent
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
                nameof(ViewModel_Tool_DeliverySchedule)
            );
        }
    }

    /// <summary>
    /// The thirteen-column schedule as one table document. The columns are the ones the grid shows,
    /// so a sheet cannot disagree with the screen, and the column choices in the preview let an
    /// operator narrow a sheet that is too wide to read on the paper they have loaded.
    /// </summary>
    private Model_PrintDocument BuildPrintDocument()
    {
        var rangeLabel =
            FromDate is not null && ToDate is not null
                ? $"{FromDate.Value.Date:MM/dd/yyyy} - {ToDate.Value.Date:MM/dd/yyyy}"
                : "All dates";

        var blocks = new List<Model_PrintBlock>
        {
            new(
                Enum_PrintBlockKind.Text,
                Text: "Delivery Schedule",
                Style: Enum_PrintTextStyle.Title
            ),
            new(
                Enum_PrintBlockKind.Text,
                Text: $"Date Range: {rangeLabel} · Rows: {Rows.Count}",
                Style: Enum_PrintTextStyle.Subtitle
            ),
            new(
                Enum_PrintBlockKind.Table,
                Columns:
                (Model_PrintColumn[])[
                    new("po", "PO Number", 22f, false),
                    new("vendor", "Vendor", 22f, false),
                    new("poDesired", "PO Desired", 13f, false),
                    new("poPromise", "PO Promise", 13f, false),
                    new("part", "Part Number", 22f, false),
                    new("orderQty", "Order Qty", 11f, true),
                    new("receivedQty", "Received Qty", 12f, true),
                    new("remainingQty", "Remaining Qty", 12f, true),
                    new("lineDesired", "Line Desired", 13f, false),
                    new("linePromise", "Line Promise", 13f, false),
                    new("poStatus", "PO Status", 12f, false),
                    new("lineStatus", "Line Status", 12f, false),
                    new("receivedBy", "Received By", 12f, false),
                ],
                Rows: Rows.Select(row =>
                        (string[])[
                                row.PoNumber,
                                row.VendorName,
                                row.PoDesiredDateText,
                                row.PoPromiseDateText,
                                row.PartNumber,
                                row.OrderQtyText,
                                row.ReceivedQtyText,
                                row.RemainingQtyText,
                                row.LineDesiredDateText,
                                row.LinePromiseDateText,
                                row.PoStatus,
                                row.LineStatus,
                                row.ReceivedBy,
                            ]
                    )
                    .ToList()
            ),
        };

        return new Model_PrintDocument(
            Enum_PrintDocumentKind.Table,
            "Delivery Schedule",
            PrintTypeCatalog.NormalPrintPaperKey,
            Blocks: blocks,
            // Thirteen columns cannot hold their values in portrait, so this report reads best
            // sideways. A saved setup still wins (FR-007).
            PreferLandscape: true
        );
    }

    private async Task<List<Model_Tool_DeliveryScheduleLine>?> SearchAllQuickTokensAsync(
        IReadOnlyList<string> quickTokens
    )
    {
        List<Model_Tool_DeliveryScheduleLine>? combined = null;
        HashSet<string>? sharedKeys = null;

        foreach (var token in quickTokens)
        {
            var result = await _service.SearchAsync(BuildFilter(token));
            if (!result.IsSuccess || result.Data is null)
            {
                ShowStatus(result.ErrorMessage, InfoBarSeverity.Warning);
                return null;
            }

            var tokenKeys = result.Data.Select(GetRowKey).ToHashSet(StringComparer.Ordinal);
            if (sharedKeys is null)
            {
                sharedKeys = tokenKeys;
                combined = result.Data;
                continue;
            }

            sharedKeys.IntersectWith(tokenKeys);
            combined = combined!.Where(row => sharedKeys.Contains(GetRowKey(row))).ToList();
        }

        return combined ?? [];
    }

    private static string GetRowKey(Model_Tool_DeliveryScheduleLine row) =>
        $"{row.PoNumber}\u001f{row.PartNumber}\u001f{row.OrderDate?.Ticks}\u001f"
        + $"{row.PoDesiredDate?.Ticks}\u001f{row.PoPromiseDate?.Ticks}\u001f"
        + $"{row.LineDesiredDate?.Ticks}\u001f{row.LinePromiseDate?.Ticks}\u001f"
        + $"{row.DueDate?.Ticks}\u001f{row.Carrier}\u001f{row.OrderQty}\u001f"
        + $"{row.ReceivedQty}\u001f{row.RemainingQty}\u001f{row.PoStatus}\u001f"
        + $"{row.LineStatus}\u001f{row.ReceivedBy}\u001f{row.Category}\u001f"
        + $"{row.DeliveryState}\u001f{row.PoState}";

    private Model_InforVisualDeliveryScheduleFilter BuildFilter(string? quickSearchOverride = null)
    {
        // The quick-search box maps to all four per-field search terms OR'd together.
        var quick = (quickSearchOverride ?? QuickSearch)?.Trim() ?? string.Empty;
        var part = quick.Length > 0 ? quick : (PartSearch ?? string.Empty).Trim();
        var po = quick.Length > 0 ? quick : (PoSearch ?? string.Empty).Trim();
        var supplier = quick.Length > 0 ? quick : (SupplierSearch ?? string.Empty).Trim();
        var carrier = quick.Length > 0 ? quick : (CarrierSearch ?? string.Empty).Trim();
        var searchAll = quick.Length > 0 ? true : SearchAll;

        return new Model_InforVisualDeliveryScheduleFilter
        {
            FromDate = FromDate?.Date,
            ToDate = ToDate?.Date,
            PartSearch = part,
            PoSearch = po,
            SupplierSearch = supplier,
            CarrierSearch = carrier,
            SearchAll = searchAll,
            ScopeParts = ScopeParts,
            ScopeCoils = ScopeCoils,
            ScopeFlat = ScopeFlat,
            ScopeOutside = ScopeOutside,
            ScopeUninventoried = ScopeUninventoried,
            ShowNearFilled = ShowNearFilled,
            NearFillPct = NearFillPctValue,
            ShowOpen = ShowOpen,
            ShowClosed = ShowClosed,
            ShowOnTime = ShowOnTime,
            ShowLate = ShowLate,
            Today = DateTime.Today,
            MaxResults = 5000,
        };
    }

    private void ReplaceRows(
        System.Collections.Generic.IEnumerable<Model_Tool_DeliveryScheduleLine> rows
    )
    {
        Rows = new ObservableCollection<Model_Tool_DeliveryScheduleLine>(rows);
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