using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LiveChartsCore;
using LiveChartsCore.Kernel.Sketches;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using LiveChartsCore.SkiaSharpView.SKCharts;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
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
using SkiaSharp;

namespace MTM_Receiving_Application.Module_ShipRec_Tools.ViewModels;

/// <summary>
/// ViewModel for the Receiving Analytics tool: an aggregate chart of receiving
/// history (past received) vs incoming items by date and category, plus summary
/// stat cards. Data is read from Infor Visual (read-only) and rendered with
/// LiveCharts2. The View Mode toggle switches between History and Incoming.
/// </summary>
public partial class ViewModel_Tool_ReceivingAnalytics : ViewModel_Tool_Base
{
    private readonly IService_Tool_ReceivingAnalytics _service;
    private readonly IService_SharedPrintPreviewLauncher _printPreviewLauncher;

    /// <summary>The one result strip: it reports this page's prints and sends the last one again on request.</summary>
    public ViewModel_Shared_PrintControl PrintControl { get; }

    /// <summary>
    /// Set by the view's code-behind so a print can be parented to the window that asked for it.
    /// </summary>
    public Func<IntPtr>? GetWindowHandle { get; set; }

    /// <summary>
    /// Most recent analytics datasets (History + Forecast) loaded from Infor Visual.
    /// The History/Incoming toggle switches over these cached datasets client-side
    /// (mirroring the WIP app: both queries are queued once, then toggled without a
    /// re-query). Null until the first successful load.
    /// </summary>
    private Model_Tool_ReceivingAnalytics? _lastData;

    // Default window mirrors the WIP app's analytics queue: -1 year (history) to
    // +6 months (incoming forecast). Keeps both View Mode datasets populated by default.
    [ObservableProperty]
    public partial DateTimeOffset FromDate { get; set; } = DateTimeOffset.Now.Date.AddYears(-1);

    [ObservableProperty]
    public partial DateTimeOffset ToDate { get; set; } = DateTimeOffset.Now.Date.AddMonths(6);

    /// <summary>0=History, 1=Incoming/Forecast. Kept in sync with <see cref="ViewMode"/>.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ViewMode))]
    [NotifyPropertyChangedFor(nameof(ViewModeLabel))]
    public partial int SelectedViewModeIndex { get; set; }

    /// <summary>"History" or "Incoming".</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ViewModeLabel))]
    [NotifyPropertyChangedFor(nameof(IsHistoryViewMode))]
    [NotifyPropertyChangedFor(nameof(IsIncomingViewMode))]
    public partial string ViewMode { get; set; } = "History";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PeriodLabel))]
    public partial string ViewPeriod { get; set; } = "Day";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PeriodLabel))]
    public partial string ChartType { get; set; } = "Line";

    /// <summary>0=Day, 1=Week, 2=Month (kept in sync with <see cref="ViewPeriod"/>).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ViewPeriod))]
    public partial int SelectedPeriodIndex { get; set; }

    /// <summary>0=Line, 1=Bar, 2=Stacked (kept in sync with <see cref="ChartType"/>).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ChartType))]
    public partial int SelectedChartTypeIndex { get; set; }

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

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TotalLinesText))]
    public partial int TotalLines { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AvgPerDayText))]
    public partial double AvgPerDay { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PeakDayText))]
    public partial int PeakDay { get; set; }

    [ObservableProperty]
    public partial IReadOnlyList<ISeries> Series { get; set; } = (ISeries[])[];

    [ObservableProperty]
    public partial IEnumerable<ICartesianAxis> XAxes { get; set; } = (ICartesianAxis[])[];

    [ObservableProperty]
    public partial IEnumerable<ICartesianAxis> YAxes { get; set; } = (ICartesianAxis[])[];

    /// <summary>Display label for the current view period (Day/Week/Month).</summary>
    public string PeriodLabel => $"View Period: {ViewPeriod}";

    /// <summary>Label shown next to the History/Incoming toggle.</summary>
    public string ViewModeLabel => ViewMode;

    /// <summary>True while the History (past received) view is selected.</summary>
    public bool IsHistoryViewMode => ViewMode == "History";

    /// <summary>True while the Incoming (forecast) view is selected.</summary>
    public bool IsIncomingViewMode => ViewMode == "Incoming";

    /// <summary>
    /// Last chart-image render error, if any. Used for diagnostics and tests.
    /// </summary>
    public string LastChartRenderError { get; private set; } = string.Empty;

    public string TotalLinesText => TotalLines.ToString("N0");

    public string AvgPerDayText => AvgPerDay.ToString("N1");

    public string PeakDayText => PeakDay.ToString("N0");

    public ViewModel_Tool_ReceivingAnalytics(
        IService_Tool_ReceivingAnalytics service,
        IService_ErrorHandler errorHandler,
        IService_LoggingUtility logger,
        IService_Notification notificationService,
        IService_SharedPrintPreviewLauncher printPreviewLauncher
    )
        : base(errorHandler, logger, notificationService)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));
        _printPreviewLauncher =
            printPreviewLauncher
            ?? throw new ArgumentNullException(nameof(printPreviewLauncher));

        // The strip reports what this page prints, and its Print again re-sends the retained job.
        PrintControl = ViewModel_Shared_PrintControl.ForSurface(
            PrintTypeCatalog.NormalPrintPaperKey,
            "This report",
            _printPreviewLauncher,
            printAction: PrintFromControlAsync
        );
        ToolTitle = "Receiving Analytics";
        ToolDescription = "Chart receiving history (past received) vs incoming items by date and category.";
        ViewMode = "History";
        ViewPeriod = "Day";
        ChartType = "Line";
    }

    partial void OnSelectedViewModeIndexChanged(int value)
    {
        ViewMode = value switch
        {
            1 => "Incoming",
            _ => "History",
        };

        // Switch the chart over the already-loaded datasets client-side (no re-query),
        // matching the WIP app's History/Incoming toggle behavior.
        if (_lastData is not null)
        {
            _ = RenderFromLastDataAsync();
        }
    }

    partial void OnViewModeChanged(string value)
    {
        SelectedViewModeIndex = value switch
        {
            "Incoming" => 1,
            _ => 0,
        };
    }

    partial void OnSelectedPeriodIndexChanged(int value)
    {
        ViewPeriod = value switch
        {
            1 => "Week",
            2 => "Month",
            _ => "Day",
        };
    }

    partial void OnSelectedChartTypeIndexChanged(int value)
    {
        ChartType = value switch
        {
            1 => "Bar",
            2 => "Stacked",
            _ => "Line",
        };
    }

    partial void OnViewPeriodChanged(string value)
    {
        SelectedPeriodIndex = value switch
        {
            "Week" => 1,
            "Month" => 2,
            _ => 0,
        };

        // Re-bucket the cached points client-side so the Period toggle takes effect
        // immediately, the same way the History/Incoming toggle does.
        if (_lastData is not null)
        {
            _ = RenderFromLastDataAsync();
        }
    }

    partial void OnChartTypeChanged(string value)
    {
        SelectedChartTypeIndex = value switch
        {
            "Bar" => 1,
            "Stacked" => 2,
            _ => 0,
        };

        if (_lastData is not null)
        {
            _ = RenderFromLastDataAsync();
        }
    }

    public void ActivateView()
    {
        _ = LoadAsync();
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        try
        {
            IsBusy = true;
            ShowStatus("Loading receiving analytics...", InfoBarSeverity.Informational);

            var filter = BuildFilter();
            var result = await _service.GetAnalyticsAsync(filter);
            if (!result.IsSuccess || result.Data is null)
            {
                _lastData = null;
                ResetStatsAndSeries();
                ShowStatus(result.ErrorMessage, InfoBarSeverity.Warning);
                return;
            }

            _lastData = result.Data;

            await RenderFromLastDataAsync();
        }
        catch (Exception ex)
        {
            _errorHandler.HandleException(
                ex,
                Enum_ErrorSeverity.Medium,
                nameof(LoadAsync),
                nameof(ViewModel_Tool_ReceivingAnalytics)
            );
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    /// Applies a quick "date type" range preset and reloads the analytics. The set of
    /// available types depends on the current view mode: History mode offers past-window
    /// presets, Incoming mode offers forward-looking (forecast) presets.
    /// </summary>
    public async Task ApplyDateTypeAsync(string dateType)
    {
        if (string.IsNullOrWhiteSpace(dateType))
        {
            return;
        }

        var (from, to) = ResolveDateTypeRange(dateType, ViewMode == "Incoming");
        FromDate = from;
        ToDate = to;
        await LoadAsync();
    }

    private static (DateTimeOffset From, DateTimeOffset To) ResolveDateTypeRange(
        string dateType,
        bool incoming
    )
    {
        var today = new DateTimeOffset(DateTime.Today);
        if (incoming)
        {
            return dateType switch
            {
                "Next7Days" => (today, today.AddDays(7)),
                "Next30Days" => (today, today.AddDays(30)),
                "Next90Days" => (today, today.AddDays(90)),
                "ThisMonth" => (today, EndOfMonth(today)),
                "NextMonth" => (
                    StartOfMonth(today.AddMonths(1)),
                    EndOfMonth(today.AddMonths(1))
                ),
                "ThisQuarter" => (today, EndOfQuarter(today)),
                "NextQuarter" => (
                    StartOfQuarter(today.AddMonths(3)),
                    EndOfQuarter(today.AddMonths(3))
                ),
                "SixMonths" => (today, today.AddMonths(6)),
                _ => (today, today.AddMonths(6)),
            };
        }

        return dateType switch
        {
            "Last7Days" => (today.AddDays(-6), today),
            "Last30Days" => (today.AddDays(-29), today),
            "Last90Days" => (today.AddDays(-89), today),
            "ThisMonth" => (StartOfMonth(today), today),
            "LastMonth" => (
                StartOfMonth(today.AddMonths(-1)),
                EndOfMonth(today.AddMonths(-1))
            ),
            "ThisQuarter" => (StartOfQuarter(today), today),
            "LastQuarter" => (
                StartOfQuarter(today.AddMonths(-3)),
                EndOfQuarter(today.AddMonths(-3))
            ),
            "ThisYear" => (
                new DateTimeOffset(today.Year, 1, 1, 0, 0, 0, today.Offset),
                today
            ),
            "AllHistory" => (today.AddYears(-1), today),
            _ => (today.AddYears(-1), today),
        };
    }

    private static DateTimeOffset StartOfMonth(DateTimeOffset value) =>
        new(value.Year, value.Month, 1, 0, 0, 0, value.Offset);

    private static DateTimeOffset EndOfMonth(DateTimeOffset value) =>
        StartOfMonth(value).AddMonths(1).AddDays(-1);

    private static DateTimeOffset StartOfQuarter(DateTimeOffset value)
    {
        var startMonth = ((value.Month - 1) / 3) * 3 + 1;
        return new DateTimeOffset(value.Year, startMonth, 1, 0, 0, 0, value.Offset);
    }

    private static DateTimeOffset EndOfQuarter(DateTimeOffset value) =>
        StartOfQuarter(value).AddMonths(3).AddDays(-1);

    /// <summary>
    /// Renders the chart and stats from the cached datasets, honoring the current
    /// <see cref="ViewMode"/> (History = past received, Incoming = forecast). This is
    /// shared by the initial load and the client-side History/Incoming toggle.
    /// </summary>
    private async Task RenderFromLastDataAsync()
    {
        if (_lastData is null)
        {
            return;
        }

        var activePoints = ViewMode == "Incoming" ? _lastData.Forecast : _lastData.History;
        var stats = await _service.ComputeStatsAsync(activePoints);

        TotalLines = stats.TotalLines;
        AvgPerDay = stats.AvgPerDay;
        PeakDay = stats.PeakDay;

        BuildSeries(activePoints);
        ShowStatus(
            activePoints.Count > 0
                ? $"Loaded {activePoints.Count} data point(s); {TotalLines} total line(s)."
                : "No receiving data matches the selected filters.",
            activePoints.Count > 0 ? InfoBarSeverity.Success : InfoBarSeverity.Warning
        );
    }

    private void ResetStatsAndSeries()
    {
        TotalLines = 0;
        AvgPerDay = 0;
        PeakDay = 0;
        Series = (ISeries[])[];
    }

    [RelayCommand]
    private void Clear()
    {
        FromDate = DateTimeOffset.Now.Date.AddYears(-1);
        ToDate = DateTimeOffset.Now.Date.AddMonths(6);
        ViewMode = "History";
        ViewPeriod = "Day";
        ChartType = "Line";
        ScopeParts = true;
        ScopeCoils = true;
        ScopeFlat = true;
        ScopeOutside = true;
        ScopeUninventoried = true;
        _lastData = null;
        ResetStatsAndSeries();
        ShowStatus("Filters cleared.", InfoBarSeverity.Informational);
    }

    [RelayCommand]
    private async Task PrintAsync()
    {
        try
        {
            if (Series.Count == 0)
            {
                ShowStatus("Nothing to print yet. Load the chart first.", InfoBarSeverity.Warning);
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
                nameof(ViewModel_Tool_ReceivingAnalytics)
            );
        }
    }

    /// <summary>
    /// The chart and its summary as one report document: the four figures an operator reads off the
    /// screen, then the chart drawn headlessly at print resolution.
    /// </summary>
    /// <remarks>
    /// The document holds no table block, which is what keeps the preview from offering a column list,
    /// a sort, corrections and an Excel export for a chart (FR-030, SC-004).
    /// </remarks>
    private Model_PrintDocument BuildPrintDocument()
    {
        var rangeLabel = $"{FromDate.Date:MM/dd/yyyy} - {ToDate.Date:MM/dd/yyyy}";
        var chartImage = RenderChartToPng();

        var blocks = new List<Model_PrintBlock>
        {
            new(
                Enum_PrintBlockKind.Text,
                Text: "Receiving Analytics",
                Style: Enum_PrintTextStyle.Title
            ),
            new(Enum_PrintBlockKind.Text, Text: $"Date Range: {rangeLabel}"),
            new(
                Enum_PrintBlockKind.Text,
                Text: $"View Mode: {ViewMode} · View Period: {ViewPeriod}"
            ),
            new(Enum_PrintBlockKind.Text, Text: $"Total Lines: {TotalLinesText}"),
            new(
                Enum_PrintBlockKind.Text,
                Text: $"Avg/Day: {AvgPerDayText} · Peak Day: {PeakDayText}"
            ),
        };

        if (chartImage is not null)
        {
            blocks.Add(
                new Model_PrintBlock(
                    Enum_PrintBlockKind.Image,
                    Image: chartImage,
                    WidthMm: 170f,
                    Caption: $"Receiving Analytics — {rangeLabel}"
                )
            );
        }

        return new Model_PrintDocument(
            Enum_PrintDocumentKind.Table,
            "Receiving Analytics",
            PrintTypeCatalog.NormalPrintPaperKey,
            Blocks: blocks
        );
    }

    /// <summary>
    /// Draws the chart with the same series and axes the screen shows, straight to a PNG. Nothing is
    /// shown to do it, so the image matches the chart the operator is looking at rather than a second
    /// rendering of it.
    /// </summary>
    private byte[]? RenderChartToPng()
    {
        try
        {
            var chart = new SKCartesianChart
            {
                Width = 900,
                Height = 500,
                Series = Series.ToArray(),
                XAxes = XAxes.ToArray(),
                YAxes = YAxes.ToArray(),
            };

            using var image = chart.GetImage();
            using var data = image.Encode(SKEncodedImageFormat.Png, 100);
            return data.ToArray();
        }
        catch (Exception ex)
        {
            LastChartRenderError = ex.ToString();
            _logger.LogError($"ReceivingAnalytics: failed to render chart image. {ex.Message}", ex);
            return null;
        }
    }

    private Model_InforVisualReceivingAnalyticsFilter BuildFilter()
    {
        return new Model_InforVisualReceivingAnalyticsFilter
        {
            FromDate = FromDate.Date,
            ToDate = ToDate.Date,
            ScopeParts = ScopeParts,
            ScopeCoils = ScopeCoils,
            ScopeFlat = ScopeFlat,
            ScopeOutside = ScopeOutside,
            ScopeUninventoried = ScopeUninventoried,
            MaxResults = 50000,
        };
    }

    private void BuildSeries(IReadOnlyList<Model_Tool_ReceivingAnalyticsPoint> points)
    {
        var categories = new[]
        {
            (Key: Translation_ReceivingAnalyticsCategory.ErpParts, Label: "Parts", Color: SKColors.DodgerBlue),
            (Key: Translation_ReceivingAnalyticsCategory.ErpMmcCoils, Label: "MMC (Coils)", Color: SKColors.MediumSeaGreen),
            (Key: Translation_ReceivingAnalyticsCategory.ErpMmfFlat, Label: "MMF (Flat)", Color: SKColors.MediumPurple),
            (Key: Translation_ReceivingAnalyticsCategory.ErpOutsideService, Label: "Outside Service", Color: SKColors.Orange),
            (Key: Translation_ReceivingAnalyticsCategory.ErpUninventoried, Label: "Uninventoried", Color: SKColors.Gray),
        };

        var enabled = new Dictionary<string, bool>(StringComparer.Ordinal)
        {
            [Translation_ReceivingAnalyticsCategory.ErpParts] = ScopeParts,
            [Translation_ReceivingAnalyticsCategory.ErpMmcCoils] = ScopeCoils,
            [Translation_ReceivingAnalyticsCategory.ErpMmfFlat] = ScopeFlat,
            [Translation_ReceivingAnalyticsCategory.ErpOutsideService] = ScopeOutside,
            [Translation_ReceivingAnalyticsCategory.ErpUninventoried] = ScopeUninventoried,
        };

        // Collapse the points into the selected period bucket (Day/Week/Month) so the
        // Period toggle changes the chart instead of only the requested date range.
        var bucketStarts = new SortedSet<DateTime>();
        foreach (var point in points)
        {
            bucketStarts.Add(ResolveBucketStart(point.Date));
        }

        var buckets = bucketStarts.ToList();
        var bucketIndex = new Dictionary<DateTime, int>(buckets.Count);
        for (var index = 0; index < buckets.Count; index++)
        {
            bucketIndex[buckets[index]] = index;
        }

        var categoryIndex = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var index = 0; index < categories.Length; index++)
        {
            categoryIndex[categories[index].Key] = index;
        }

        // [category, bucket] -> line count for that period.
        var counts = new int[categories.Length, buckets.Count];
        foreach (var point in points)
        {
            if (!categoryIndex.TryGetValue(point.Category, out var category))
            {
                continue;
            }

            if (!bucketIndex.TryGetValue(ResolveBucketStart(point.Date), out var bucket))
            {
                continue;
            }

            counts[category, bucket] += point.LineCount;
        }

        var seriesList = new List<ISeries>();
        foreach (var category in categories)
        {
            if (!enabled.TryGetValue(category.Key, out var isEnabled) || !isEnabled)
            {
                continue;
            }

            var categoryPoints = new List<ScheduleChartPoint>(buckets.Count);
            for (var bucket = 0; bucket < buckets.Count; bucket++)
            {
                var count = counts[categoryIndex[category.Key], bucket];
                if (count > 0)
                {
                    categoryPoints.Add(new ScheduleChartPoint(bucket, count));
                }
            }

            if (categoryPoints.Count == 0)
            {
                continue;
            }

            var name = category.Label;
            var stroke = new SolidColorPaint(category.Color) { StrokeThickness = 2 };

            switch (ChartType)
            {
                case "Bar":
                    seriesList.Add(
                        new ColumnSeries<ScheduleChartPoint>
                        {
                            Name = name,
                            Values = categoryPoints,
                            Mapping = (point, _) => new(point.X, point.Count),
                            Fill = new SolidColorPaint(category.Color),
                        }
                    );
                    break;
                case "Stacked":
                    seriesList.Add(
                        new StackedColumnSeries<ScheduleChartPoint>
                        {
                            Name = name,
                            Values = categoryPoints,
                            Mapping = (point, _) => new(point.X, point.Count),
                            Fill = new SolidColorPaint(category.Color),
                        }
                    );
                    break;
                default:
                    seriesList.Add(
                        new LineSeries<ScheduleChartPoint>
                        {
                            Name = name,
                            Values = categoryPoints,
                            Mapping = (point, _) => new(point.X, point.Count),
                            GeometrySize = 6,
                            Stroke = stroke,
                            Fill = null,
                        }
                    );
                    break;
            }
        }

        Series = seriesList;

        var labels = new List<string>(buckets.Count);
        foreach (var bucket in buckets)
        {
            labels.Add(FormatBucketLabel(bucket));
        }

        XAxes =
        (ICartesianAxis[])[
            new Axis
            {
                Labels = labels,
                LabelsRotation = ViewPeriod == "Day" ? 0 : -45,
                TextSize = 12,
                MinStep = 1,
                UnitWidth = 1,
            },
        ];

        YAxes =
        (ICartesianAxis[])[
            new Axis
            {
                Labeler = value => ((int)value).ToString(),
                TextSize = 12,
            },
        ];
    }

    /// <summary>Start of the period bucket that contains <paramref name="date"/>.</summary>
    private DateTime ResolveBucketStart(DateTime date)
    {
        var day = date.Date;
        return ViewPeriod switch
        {
            // Sunday-based week start, matching the week boundary used elsewhere in the app.
            "Week" => day.AddDays(-(int)day.DayOfWeek),
            "Month" => new DateTime(day.Year, day.Month, 1),
            _ => day,
        };
    }

    private string FormatBucketLabel(DateTime bucketStart) =>
        ViewPeriod switch
        {
            "Week" => $"Week of {bucketStart:MM/dd}",
            "Month" => bucketStart.ToString("MMM yyyy"),
            _ => bucketStart.ToShortDateString(),
        };

    /// <summary>
    /// Chart point whose X coordinate is an integer index into the axis date labels.
    /// </summary>
    private sealed record ScheduleChartPoint(int X, int Count);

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