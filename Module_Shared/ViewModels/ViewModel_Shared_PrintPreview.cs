using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Printing;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;

namespace MTM_Receiving_Application.Module_Shared.ViewModels;

/// <summary>
/// The one preview: the pages the printer will receive, from the job's own document, with paging, zoom,
/// the saved orientation and colour, the page range and the one-line summary. Closing it sends nothing
/// (FR-003 … FR-009, FR-012, FR-015, FR-066, FR-078).
/// </summary>
public partial class ViewModel_Shared_PrintPreview : ObservableObject
{
    private readonly Model_PrintSetup _setup;
    private readonly IService_SharedPrintSettings? _settings;
    private readonly Dictionary<int, Image> _desaturated = [];

    /// <summary>What the window binds to when there is no table: one empty list instead of a missing one.</summary>
    private readonly ObservableCollection<ViewModel_SharedPrintColumnRow> _noTableColumns = [];

    private readonly ObservableCollection<Model_PrintColumn> _noTableSortOptions = [];
    private readonly TaskCompletionSource<bool> _completion = new(
        TaskCreationOptions.RunContinuationsAsynchronously
    );

    /// <summary>
    /// Whether the caller told the preview which printers exist. A caller that supplies no list has not
    /// said there are none, so the preview does not claim the machine has no printer.
    /// </summary>
    private readonly bool _printersKnown;

    /// <summary>Why the setup's printer cannot take the job, or <c>null</c> when nothing refuses it.</summary>
    private string? _printerRefusal;

    private IReadOnlyList<Image> _pages;
    private bool _suspendRerender;

    // True while the constructor runs: the generated setters now raise On…Changed for every assignment,
    // where the fields they replaced did not. Initialisation must stay silent, or a ctor assignment
    // would answer a printer refusal, start a render, or read a member that is set later.
    private bool _isInitialising;

    /// <summary>
    /// Creates the preview for one job.
    /// </summary>
    /// <param name="pages">The pages the job produced, in the order they will print.</param>
    /// <param name="document">The document the pages came from, for its title and print type.</param>
    /// <param name="setup">The setup the job will use, which the controls open on.</param>
    /// <param name="settings">The store a change made here is saved to, when one is supplied.</param>
    /// <param name="printers">The installed printers to offer, when the caller has them.</param>
    /// <param name="exporter">What writes a table job's workbook, when the surface offers it.</param>
    /// <param name="printerRefusal">
    /// Why the setup's printer cannot take the job, when it cannot. A printer that is missing, gone or
    /// no longer matches its saved block is not a reason to keep the window shut: the preview opens on
    /// whatever printer is usable, says this, and holds Print until the operator fixes it (FR-006, FR-062).
    /// </param>
    /// <param name="ownerWindowHandle">The window the preview belongs to, which it centres itself on (FR-015).</param>
    /// <param name="applicationVersion">
    /// The application's own version, shown beside the title so an operator reporting a printing problem can
    /// say which build they saw it in.
    /// </param>
    public ViewModel_Shared_PrintPreview(
        IReadOnlyList<Image> pages,
        Model_PrintDocument document,
        Model_PrintSetup setup,
        IService_SharedPrintSettings? settings = null,
        IReadOnlyList<string>? printers = null,
        IService_SharedPrintExcelExporter? exporter = null,
        string? printerRefusal = null,
        IntPtr ownerWindowHandle = default,
        string? applicationVersion = null
    )
    {
        ArgumentNullException.ThrowIfNull(pages);
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(setup);

        _isInitialising = true;

        _pages = pages;
        _setup = setup;
        _settings = settings;
        _printerRefusal = printerRefusal;
        OwnerWindowHandle = ownerWindowHandle;
        Title = document.Title;
        AppVersion = applicationVersion ?? string.Empty;
        PrintType = PrintTypeCatalog.Get(document.PrintTypeKey);
        _printersKnown = printers is not null;
        PrinterNames = printers ?? (string[])[];
        var savedPrinter = setup.PrinterName;
        SelectedPrinter = ResolvePrinter(PrinterNames, savedPrinter);

        if (!string.Equals(savedPrinter, SelectedPrinter, StringComparison.Ordinal))
        {
            // The saved driver block describes the printer that is gone, so the replacement starts
            // from its own defaults rather than a block it never wrote.
            _setup.SetDevMode(null);
        }

        _setup.PrinterName = SelectedPrinter;
        PrinterMessage = string.IsNullOrWhiteSpace(printerRefusal)
            ? DescribePrinter(_printersKnown, PrinterNames, savedPrinter, SelectedPrinter)
            : printerRefusal;
        Landscape = setup.Landscape;
        Grayscale = setup.Grayscale;
        PageRange = new Model_PrintPageRange();
        PrintOptions = new Model_PrintOptions
        {
            Landscape = setup.Landscape,
            Grayscale = setup.Grayscale,
        };

        if (
            PrintType.Shape == Enums.Enum_PrintTypeShape.Table
            && ViewModel_Shared_PrintTableOptions.BelongsTo(document)
        )
        {
            Table = new ViewModel_Shared_PrintTableOptions(
                document,
                PrintOptions,
                AreaFor(setup),
                exporter
            )
            {
                Changed = () => _ = RerenderIfPossibleAsync(),
            };

            // The controls report their own changes; the window binds to this view model, so each one is
            // passed on rather than bound through the table's optional parent.
            Table.PropertyChanged += OnTablePropertyChanged;
        }

        _isInitialising = false;
        RefreshSummary();
    }

    /// <summary>The document's title, shown in the window title and the summary.</summary>
    public string Title { get; }

    /// <summary>The application's own version, as the header states it, or empty when it was not supplied.</summary>
    public string AppVersion { get; }

    /// <summary>
    /// The version line beside the title, or empty so the header shows the title alone when the caller did
    /// not say which build this is.
    /// </summary>
    public string VersionText =>
        string.IsNullOrWhiteSpace(AppVersion) ? string.Empty : $"ver {AppVersion}";

    /// <summary>Whether there is a version to show beside the title.</summary>
    public Microsoft.UI.Xaml.Visibility VersionVisibility =>
        string.IsNullOrWhiteSpace(VersionText)
            ? Microsoft.UI.Xaml.Visibility.Collapsed
            : Microsoft.UI.Xaml.Visibility.Visible;

    /// <summary>The window the preview belongs to, which it centres itself on (FR-015).</summary>
    public IntPtr OwnerWindowHandle { get; }

    /// <summary>The print type, which decides whether the table controls may exist at all.</summary>
    public Model_PrintTypeDefinition PrintType { get; }

    /// <summary>The operator's layer over the document: columns, sort, corrections and the page range.</summary>
    public Model_PrintOptions PrintOptions { get; }

    /// <summary>How many pages the job holds.</summary>
    public int PageCount => _pages.Count;

    /// <summary>The pages the job produced, in the order they will print.</summary>
    public IReadOnlyList<Image> Pages => _pages;

    /// <summary>The page on show, counted from one, for the "page x of y" indicator.</summary>
    public int PageNumber => _pages.Count == 0 ? 0 : CurrentPageIndex + 1;

    /// <summary>The page indicator text.</summary>
    public string PageIndicator => $"Page {PageNumber} of {PageCount}";

    /// <summary>The page image currently on show, in greyscale when the job will print greyscale.</summary>
    public Image? CurrentPageImage
    {
        get
        {
            var page = RawPage;

            if (page is null || !Grayscale)
            {
                return page;
            }

            if (!_desaturated.TryGetValue(CurrentPageIndex, out var grey))
            {
                grey = Desaturate(page);
                _desaturated[CurrentPageIndex] = grey;
            }

            return grey;
        }
    }

    private Image? RawPage =>
        _pages.Count == 0 || CurrentPageIndex < 0 || CurrentPageIndex >= _pages.Count
            ? null
            : _pages[CurrentPageIndex];

    /// <summary>The page being shown, counted from zero.</summary>
    [ObservableProperty]
    public partial int CurrentPageIndex { get; set; }

    /// <summary>True while zoom is fit to window; false when the page is shown at its own size.</summary>
    [ObservableProperty]
    public partial bool IsFitToWindow { get; set; } = true;

    /// <summary>
    /// The printers that can be chosen, in the order the machine lists them (FR-006).
    /// </summary>
    public IReadOnlyList<string> PrinterNames { get; }

    /// <summary>
    /// What the preview says about the printer it opened on, or empty when there is nothing to say: that
    /// none is installed, or that the saved one is gone and which one was chosen instead (FR-006).
    /// </summary>
    [ObservableProperty]
    public partial string PrinterMessage { get; set; } = string.Empty;

    /// <summary>Whether the printer line is worth showing.</summary>
    public Microsoft.UI.Xaml.Visibility PrinterMessageVisibility =>
        string.IsNullOrWhiteSpace(PrinterMessage)
            ? Microsoft.UI.Xaml.Visibility.Collapsed
            : Microsoft.UI.Xaml.Visibility.Visible;

    partial void OnPrinterMessageChanged(string value) =>
        OnPropertyChanged(nameof(PrinterMessageVisibility));

    /// <summary>
    /// True when the machine has no printer at all, so a job cannot be sent and the action stays disabled
    /// with the reason on screen (spec Edge Cases, FR-006). A preview whose caller never listed the
    /// printers is not in this state: nothing is known, so nothing is claimed.
    /// </summary>
    public bool IsPrinterMissing => _printersKnown && PrinterNames.Count == 0;

    /// <summary>True while the page image is being rendered for display.</summary>
    [ObservableProperty]
    public partial bool IsLoading { get; set; }

    /// <summary>True while the pages are being redrawn for a setup change.</summary>
    [ObservableProperty]
    public partial bool IsRerendering { get; set; }

    /// <summary>True when the window's controls are available to the operator.</summary>
    public bool CanInteract => !IsLoading;

    /// <summary>True when there is somewhere to print and no job is in flight.</summary>
    public bool CanPrint =>
        !IsLoading
        && !IsRerendering
        && !IsPrinterMissing
        && string.IsNullOrWhiteSpace(_printerRefusal)
        && !IsSending;

    partial void OnIsRerenderingChanged(bool value) =>
        OnPropertyChanged(nameof(CanPrint));

    partial void OnIsLoadingChanged(bool value)
    {
        OnPropertyChanged(nameof(CanInteract));
        OnPropertyChanged(nameof(CanPrint));
        OnPropertyChanged(nameof(CanExportTable));
        OnPropertyChanged(nameof(CanEditCustomRange));
        NotifyNavigationChanged();
        ShowPrintSetupCommand.NotifyCanExecuteChanged();
    }

    /// <summary>Marks the window busy while the current page image is prepared.</summary>
    public void BeginPageLoad() => IsLoading = true;

    /// <summary>Marks the current page image ready and re-enables the controls.</summary>
    public void EndPageLoad() => IsLoading = false;

    /// <summary>True from the moment the operator presses Print until the spooler has answered.</summary>
    [ObservableProperty]
    public partial bool IsSending { get; set; }

    partial void OnIsSendingChanged(bool value)
    {
        OnPropertyChanged(nameof(CanPrint));
        OnPropertyChanged(nameof(PrintButtonLabel));
    }

    /// <summary>
    /// What the window's one action says. It reads Print until the job has actually gone out, so a failed
    /// send can be tried again from the same button; once it has, the same button reads Close, because the
    /// window stays open to report the outcome and the operator dismisses it (FR-011).
    /// </summary>
    public string PrintButtonLabel => HasSent ? "Close" : IsSending ? "Printing…" : "Print";

    /// <summary>
    /// The preview window's own handle, so the sending status window appears over it instead of
    /// behind it or over the window the preview was opened from.
    /// </summary>
    public IntPtr PreviewWindowHandle { get; set; }

    /// <summary>
    /// Sends the job the operator is looking at. The launcher supplies it, so the preview owns no print
    /// code and the pages sent are the pages shown.
    /// </summary>
    public Func<Model_PrintPageRange, Task<Model_PrintJobResult>>? SendJob { get; set; }

    /// <summary>
    /// The last job's result, or <c>null</c> while nothing has been sent. The window stays open until the
    /// operator dismisses it, so the outcome is read here rather than after the window has gone (FR-011).
    /// </summary>
    public Model_PrintJobResult? LastResult { get; private set; }

    /// <summary>True once the job was spooled, so the window closing afterwards is not a cancellation.</summary>
    public bool HasSent => LastResult?.Outcome == Enum_PrintJobOutcome.Sent;

    /// <summary>
    /// What the window's secondary action says: Cancel before anything is sent, Close once the job has
    /// gone out, because then there is nothing left to cancel.
    /// </summary>
    public string CloseButtonLabel => HasSent ? "Close" : "Cancel";

    /// <summary>
    /// The printer this job goes to. It opens on the saved printer, or the machine default when this
    /// print type has none saved (FR-006, FR-012).
    /// </summary>
    [ObservableProperty]
    public partial string SelectedPrinter { get; set; }

    /// <summary>The orientation the job will use; it opens on the saved value.</summary>
    [ObservableProperty]
    public partial bool Landscape { get; set; }

    /// <summary>Colour or greyscale, applied to the job and only desaturated in the preview (FR-008).</summary>
    [ObservableProperty]
    public partial bool Grayscale { get; set; }

    /// <summary>Which of all pages, the page on show, or a span the job covers (FR-009).</summary>
    [ObservableProperty]
    public partial Model_PrintPageRange PageRange { get; set; }

    /// <summary>The range choice as the window's list shows it: all pages, this page, or a span.</summary>
    public int RangeKindIndex
    {
        get => (int)PageRange.Kind;
        set
        {
            if (PageRange.Kind == (Enum_PrintPageRangeKind)value)
            {
                return;
            }

            PageRange.Kind = (Enum_PrintPageRangeKind)value;

            if (PageRange.Kind == Enum_PrintPageRangeKind.Current)
            {
                PageRange.FirstPage = PageNumber;
                PageRange.LastPage = PageNumber;
            }
            else if (PageRange.Kind == Enum_PrintPageRangeKind.Custom && PageRange.FirstPage < 1)
            {
                PageRange.FirstPage = 1;
                PageRange.LastPage = PageCount;
            }

            OnPropertyChanged();
            OnPropertyChanged(nameof(IsCustomRange));
            OnPropertyChanged(nameof(CanEditCustomRange));
            OnPropertyChanged(nameof(RangeFirstPage));
            OnPropertyChanged(nameof(RangeLastPage));
        }
    }

    /// <summary>True when the span boxes apply.</summary>
    public bool IsCustomRange => PageRange.Kind == Enum_PrintPageRangeKind.Custom;

    /// <summary>True when the span boxes can be edited.</summary>
    public bool CanEditCustomRange => CanInteract && IsCustomRange;

    /// <summary>The first page of the span the operator asked for.</summary>
    public int RangeFirstPage
    {
        get => PageRange.FirstPage;
        set
        {
            PageRange.FirstPage = value;
            OnPropertyChanged();
        }
    }

    /// <summary>The last page of the span the operator asked for.</summary>
    public int RangeLastPage
    {
        get => PageRange.LastPage;
        set
        {
            PageRange.LastPage = value;
            OnPropertyChanged();
        }
    }

    /// <summary>The span's first page as the number box edits it.</summary>
    public double RangeFirstPageValue
    {
        get => RangeFirstPage;
        set => SetRangePage(value, first: true);
    }

    /// <summary>The span's last page as the number box edits it.</summary>
    public double RangeLastPageValue
    {
        get => RangeLastPage;
        set => SetRangePage(value, first: false);
    }

    private void SetRangePage(double value, bool first)
    {
        var page = double.IsNaN(value) ? 1 : (int)Math.Round(value);

        if (first)
        {
            RangeFirstPage = page;
        }
        else
        {
            RangeLastPage = page;
        }

        OnPropertyChanged(nameof(RangeFirstPageValue));
        OnPropertyChanged(nameof(RangeLastPageValue));
    }

    /// <summary>
    /// Redraws the pages for a setup changed here, which the surface supplies because only the job can
    /// render its own pages. It runs on a worker, so a slow printer cannot freeze the window while the
    /// operator turns a page through landscape (FR-069). Without it the pages already rendered are kept.
    /// </summary>
    public Func<Model_PrintSetup, Task<IReadOnlyList<Image>>>? Rerender { get; set; }

    /// <summary>The token a redraw is abandoned with, which is the job's own (FR-069).</summary>
    public System.Threading.CancellationToken RerenderToken { get; set; }

    /// <summary>
    /// Opens the printer's own setup dialog, which is the exception path rather than the ordinary one,
    /// and answers whether the setup changed (FR-010, FR-013).
    /// </summary>
    public Func<Task<bool>>? RequestPrintSetup { get; set; }

    /// <summary>
    /// Invoked once the preview window is on screen, so whoever opened it can close the status window it
    /// opened without waiting for the operator to dismiss this one.
    /// </summary>
    public Action? WindowShown { get; set; }

    /// <summary>The one-line summary shown before Print.</summary>
    [ObservableProperty]
    public partial string SummaryText { get; set; } = string.Empty;

    /// <summary>
    /// Where the job goes and in what form — printer, paper, orientation, copies — for the header line
    /// under the title, which states the page count in the pager instead.
    /// </summary>
    [ObservableProperty]
    public partial string DestinationText { get; set; } = string.Empty;

    /// <summary>The sentence the strip shows once the job is sent.</summary>
    [ObservableProperty]
    public partial string ResultText { get; set; } = string.Empty;

    /// <summary>Whether there is an outcome to read, so the strip takes no room before a job is sent.</summary>
    public Microsoft.UI.Xaml.Visibility ResultTextVisibility =>
        string.IsNullOrWhiteSpace(ResultText)
            ? Microsoft.UI.Xaml.Visibility.Collapsed
            : Microsoft.UI.Xaml.Visibility.Visible;

    partial void OnResultTextChanged(string value) =>
        OnPropertyChanged(nameof(ResultTextVisibility));

    /// <summary>
    /// The table-shaping controls are absent until their view model exists; this type decides whether
    /// they may ever appear (FR-022, FR-030, SC-004), and a label job never shows them.
    /// </summary>
    public bool OffersTableShaping => PrintType.Shape == Enums.Enum_PrintTypeShape.Table;

    /// <summary>
    /// Whether the table controls are shown: only when there is a table to shape. A table-shaped print
    /// type whose document carries no table block, such as a report of a chart and summary lines, shows
    /// none of them (FR-030, SC-004).
    /// </summary>
    public bool ShowsTableControls => Table is not null;

    /// <summary>
    /// The table-shaping controls for a table-shaped job, or <c>null</c> when there are none: they exist
    /// only when the print type is table-shaped and the document it is sending holds a table block, so a
    /// chart-and-lines report of the same print type has none (FR-022, FR-030, SC-004).
    /// </summary>
    public ViewModel_Shared_PrintTableOptions? Table { get; private set; }

    /// <summary>
    /// The columns the window lists, in the order they print. Empty rather than absent when there is no
    /// table, so the list binds to one thing and never to a missing parent (FR-026, FR-027).
    /// </summary>
    public ObservableCollection<ViewModel_SharedPrintColumnRow> TableColumns =>
        Table?.Columns ?? _noTableColumns;

    /// <summary>The columns a sort may name, empty when there is no table.</summary>
    public ObservableCollection<Model_PrintColumn> TableSortOptions =>
        Table?.SortOptions ?? _noTableSortOptions;

    /// <summary>The column the rows sort by, or <c>null</c> for the document's own order.</summary>
    public string? TableSortColumnKey
    {
        get => Table?.SortColumnKey;
        set
        {
            if (Table is not null)
            {
                Table.SortColumnKey = value;
            }
        }
    }

    /// <summary>True to sort from the top down.</summary>
    public bool TableSortDescending
    {
        get => Table?.SortDescending == true;
        set
        {
            if (Table is not null)
            {
                Table.SortDescending = value;
            }
        }
    }

    /// <summary>True to append the empty corrections column.</summary>
    public bool TableIncludeCorrections
    {
        get => Table?.IncludeCorrectionsColumn == true;
        set
        {
            if (Table is not null)
            {
                Table.IncludeCorrectionsColumn = value;
            }
        }
    }

    /// <summary>How many pages the table makes with the choices as they stand.</summary>
    public string TablePageCountText =>
        Table is null ? string.Empty : $"{Table.PageCount} pages with these columns";

    /// <summary>True when the table controls are on show, so the window can hide the whole group.</summary>
    public Microsoft.UI.Xaml.Visibility TableControlsVisibility =>
        ShowsTableControls
            ? Microsoft.UI.Xaml.Visibility.Visible
            : Microsoft.UI.Xaml.Visibility.Collapsed;

    /// <summary>True when there is a table to export; the button is never shown without one.</summary>
    public bool CanExportTable => Table is not null && CanInteract;

    /// <summary>The sentence the table controls show after an export.</summary>
    public string TableResultText => Table?.ResultText ?? string.Empty;

    /// <summary>Writes the table as the controls leave it to a workbook.</summary>
    /// <param name="path">Where to write it.</param>
    /// <returns>A task that completes when it has been written.</returns>
    public async Task ExportTableAsync(string path)
    {
        if (Table is not null)
        {
            await Table.ExportAsync(path);
            OnPropertyChanged(nameof(TableResultText));
        }
    }

    /// <summary>True when the operator pressed Print rather than closing the window.</summary>
    public bool WasPrinted { get; private set; }

    /// <summary>The lowest zoom the window offers, in percent.</summary>
    public const double MinimumZoomPercent = 25;

    /// <summary>The highest zoom the window offers, in percent.</summary>
    public const double MaximumZoomPercent = 400;

    /// <summary>What 100% means: the page at the size it would cover on a 96 dpi screen.</summary>
    private const double ScreenDotsPerInch = 96d;

    /// <summary>
    /// How large the page is drawn, as a percentage of the sheet's own size on screen. The slider sets it,
    /// and setting it takes the page off <see cref="IsFitToWindow"/>, because the operator has just said how
    /// big they want it.
    /// </summary>
    [ObservableProperty]
    public partial double ZoomPercent { get; set; } = 100;

    /// <summary>The zoom, as the readout beside the slider words it.</summary>
    public string ZoomPercentText => $"{ZoomPercent:0}%";

    partial void OnZoomPercentChanged(double value)
    {
        OnPropertyChanged(nameof(ZoomPercentText));

        if (IsFitToWindow)
        {
            IsFitToWindow = false;
            return;
        }

        NotifyPageSizeChanged();
    }

    /// <summary>
    /// The width the page is drawn at, in device-independent pixels, or <c>NaN</c> while it is fitted to the
    /// window and the surface decides. A preview page is rasterised at
    /// <see cref="Helper_PreviewPageImage.DefaultDotsPerInch"/>, so its pixels are turned back into the
    /// sheet's own size before the zoom is applied.
    /// </summary>
    public double PageDisplayWidth => PageDisplaySize(horizontal: true);

    /// <summary>The height the page is drawn at, on the same rule as <see cref="PageDisplayWidth"/>.</summary>
    public double PageDisplayHeight => PageDisplaySize(horizontal: false);

    private double PageDisplaySize(bool horizontal)
    {
        if (IsFitToWindow || RawPage is not { } page)
        {
            return double.NaN;
        }

        var pixels = horizontal ? page.Width : page.Height;
        var dots = horizontal ? page.HorizontalResolution : page.VerticalResolution;

        if (dots <= 0)
        {
            dots = Helper_PreviewPageImage.DefaultDotsPerInch;
        }

        return pixels / dots * ScreenDotsPerInch * (ZoomPercent / 100d);
    }

    private void NotifyPageSizeChanged()
    {
        OnPropertyChanged(nameof(PageDisplayWidth));
        OnPropertyChanged(nameof(PageDisplayHeight));
    }

    /// <summary>
    /// How the page surface scrolls. Fitting the page to the window means the surface must hand the page
    /// the window's own size, so scrolling is off while it is fitted; at the size the zoom asks for the page
    /// can be larger than the window and scrolls.
    /// </summary>
    public Microsoft.UI.Xaml.Controls.ScrollMode PageScrollMode =>
        IsFitToWindow
            ? Microsoft.UI.Xaml.Controls.ScrollMode.Disabled
            : Microsoft.UI.Xaml.Controls.ScrollMode.Auto;

    /// <summary>The scroll bars the page surface shows, matching <see cref="PageScrollMode"/>.</summary>
    public Microsoft.UI.Xaml.Controls.ScrollBarVisibility PageScrollBarVisibility =>
        IsFitToWindow
            ? Microsoft.UI.Xaml.Controls.ScrollBarVisibility.Disabled
            : Microsoft.UI.Xaml.Controls.ScrollBarVisibility.Auto;

    partial void OnIsFitToWindowChanged(bool value)
    {
        OnPropertyChanged(nameof(PageScrollMode));
        OnPropertyChanged(nameof(PageScrollBarVisibility));
        NotifyPageSizeChanged();
    }

    /// <summary>Completes with whether the operator pressed Print.</summary>
    public Task<bool> Completion => _completion.Task;

    /// <summary>True while there is an earlier page to move to.</summary>
    public bool CanGoPrevious => !IsLoading && CurrentPageIndex > 0;

    /// <summary>True while there is a later page to move to.</summary>
    public bool CanGoNext => !IsLoading && CurrentPageIndex < _pages.Count - 1;

    partial void OnCurrentPageIndexChanged(int value)
    {
        OnPropertyChanged(nameof(PageNumber));
        OnPropertyChanged(nameof(PageIndicator));
        OnPropertyChanged(nameof(CurrentPageImage));
        OnPropertyChanged(nameof(CanGoPrevious));
        OnPropertyChanged(nameof(CanGoNext));
        NotifyNavigationChanged();
        NotifyPageSizeChanged();
    }

    /// <summary>
    /// Tells the four navigation commands that the ends of the job have moved, so First and Previous
    /// grey out on the first page and Next and Last on the last (US1/AC2).
    /// </summary>
    private void NotifyNavigationChanged()
    {
        GoToFirstCommand.NotifyCanExecuteChanged();
        GoToPreviousCommand.NotifyCanExecuteChanged();
        GoToNextCommand.NotifyCanExecuteChanged();
        GoToLastCommand.NotifyCanExecuteChanged();
    }

    partial void OnLandscapeChanged(bool value)
    {
        if (_isInitialising)
        {
            return;
        }

        _setup.Landscape = value;
        RefreshSummary();
        _ = RerenderIfPossibleAsync();
    }

    partial void OnGrayscaleChanged(bool value)
    {
        if (_isInitialising)
        {
            return;
        }

        _setup.Grayscale = value;
        OnPropertyChanged(nameof(CurrentPageImage));

        // The grey copy is a different image object; a page whose resolution it did not keep would be
        // shown at the wrong size, so the window is told to measure the page again.
        NotifyPageSizeChanged();
    }

    partial void OnSelectedPrinterChanged(string value)
    {
        // The constructor's own printer resolution is not the operator choosing a printer: it must not
        // answer a caller's refusal or start a render before the surface exists.
        if (_isInitialising || string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        if (!string.Equals(_setup.PrinterName, value, StringComparison.Ordinal))
        {
            // A different printer is a different driver, so the saved block no longer describes the job.
            _setup.SetDevMode(null);
        }

        _setup.PrinterName = value;

        // Choosing another printer is the operator answering the refusal; the send checks the new one.
        if (_printerRefusal is not null)
        {
            _printerRefusal = null;
            PrinterMessage = string.Empty;
            OnPropertyChanged(nameof(CanPrint));
        }

        RefreshSummary();
        _ = RerenderIfPossibleAsync();
    }

    /// <summary>
    /// Opens the printer's own setup, then shows what it chose: the exception path, offered beside the
    /// ordinary one and never in place of it (FR-010, FR-013).
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanInteract))]
    private async Task ShowPrintSetupAsync()
    {
        if (!CanInteract || RequestPrintSetup is null || !await RequestPrintSetup())
        {
            return;
        }

        _suspendRerender = true;
        SelectedPrinter = _setup.PrinterName;
        Landscape = _setup.Landscape;
        Grayscale = _setup.Grayscale;
        _suspendRerender = false;

        OnPropertyChanged(nameof(SelectedPrinter));
        OnPropertyChanged(nameof(Landscape));
        OnPropertyChanged(nameof(Grayscale));
        OnPropertyChanged(nameof(CurrentPageImage));
        RefreshSummary();
        _ = RerenderIfPossibleAsync();
    }

    /// <summary>Moves to the first page.</summary>
    [RelayCommand(CanExecute = nameof(CanGoPrevious))]
    private void GoToFirst()
    {
        if (CanGoPrevious)
        {
            CurrentPageIndex = 0;
        }
    }

    /// <summary>Moves to the previous page.</summary>
    [RelayCommand(CanExecute = nameof(CanGoPrevious))]
    private void GoToPrevious()
    {
        if (CanGoPrevious)
        {
            CurrentPageIndex--;
        }
    }

    /// <summary>Moves to the next page.</summary>
    [RelayCommand(CanExecute = nameof(CanGoNext))]
    private void GoToNext()
    {
        if (CanGoNext)
        {
            CurrentPageIndex++;
        }
    }

    /// <summary>Moves to the last page.</summary>
    [RelayCommand(CanExecute = nameof(CanGoNext))]
    private void GoToLast()
    {
        if (CanGoNext)
        {
            CurrentPageIndex = Math.Max(0, _pages.Count - 1);
        }
    }

    /// <summary>Switches between fit to window and the page's own size.</summary>
    [RelayCommand]
    private void ToggleFitToWindow() => IsFitToWindow = !IsFitToWindow;

    /// <summary>
    /// Answers whether the operator's range can be honoured, naming the reason when it cannot (FR-009).
    /// </summary>
    /// <returns><c>null</c> when the range is usable, otherwise the reason.</returns>
    public string? FindRangeRefusal() =>
        PageRange.TryValidate(PageCount, out var reason) ? null : reason;

    /// <summary>
    /// Records that the pages were sent, keeps the setup the operator used, and closes the window once the
    /// job has reached the spooler. A job the printer refused leaves the window open with the reason, so the
    /// same button is the second attempt.
    /// </summary>
    /// <returns>A task that completes when the setup has been kept.</returns>
    public async Task PrintAsync()
    {
        if (IsLoading || IsRerendering || IsSending || IsPrinterMissing || _printerRefusal is not null)
        {
            ResultText = IsPrinterMissing || _printerRefusal is not null ? PrinterMessage : ResultText;
            return;
        }

        var refusal = FindRangeRefusal();

        if (refusal is not null)
        {
            ResultText = refusal;
            return;
        }

        WasPrinted = true;

        // The button is disarmed before any await, so a click has visible feedback from the moment it
        // is accepted and a second click cannot start a second send.
        IsSending = true;
        ResultText = string.Empty;

        try
        {
            // What the operator chose here is what the next job of this type opens on (FR-039, FR-043).
            if (_settings is not null)
            {
                _setup.Landscape = Landscape;
                _setup.Grayscale = Grayscale;
                _setup.SavedAt = DateTimeOffset.UtcNow;

                try
                {
                    await _settings.SaveAsync(PrintType.Key, _setup);
                }
                catch (Exception exception)
                {
                    ResultText = $"The setup could not be kept: {exception.Message}";
                }
            }

            // Without a sender there is nothing to spool, which is the state a test or a bare preview is in.
            if (SendJob is null)
            {
                _completion.TrySetResult(true);
                return;
            }

            LastResult = await SendJob(PageRange);

            // A spooled job closes the window: the print is what the operator came for, and the outcome
            // is recorded in the log. A job that did not go out keeps the window open on the reason and
            // the same button as a second attempt (FR-011).
            ResultText = Helper_SharedPrintResultText.Describe(LastResult);
            WasPrinted = LastResult.Outcome == Enum_PrintJobOutcome.Sent;
        }
        catch (Exception exception)
        {
            WasPrinted = false;
            ResultText = $"The job could not be sent: {exception.Message}";
        }
        finally
        {
            IsSending = false;
            OnPropertyChanged(nameof(LastResult));
            OnPropertyChanged(nameof(PrintButtonLabel));
            OnPropertyChanged(nameof(CloseButtonLabel));
            OnPropertyChanged(nameof(HasSent));
        }

        if (WasPrinted)
        {
            Dismiss();
        }
    }

    /// <summary>
    /// Closes the window once the operator has read the outcome. Prints nothing; whether a job went out is
    /// answered by <see cref="HasSent"/>, so a preview dismissed after a send is never reported as a
    /// cancellation.
    /// </summary>
    public void Dismiss() => _completion.TrySetResult(WasPrinted);

    /// <summary>Closes the window without printing; nothing is sent.</summary>
    public void Cancel() => Dismiss();

    /// <summary>
    /// Replaces the pages with a fresh rendering of the same job, keeping the page on show when it
    /// still exists.
    /// </summary>
    /// <param name="pages">The pages the job now produces.</param>
    public void ReplacePages(IReadOnlyList<Image> pages)
    {
        ArgumentNullException.ThrowIfNull(pages);

        _pages = pages;
        _desaturated.Clear();
        CurrentPageIndex = Math.Clamp(CurrentPageIndex, 0, Math.Max(0, pages.Count - 1));

        OnPropertyChanged(nameof(Pages));
        OnPropertyChanged(nameof(PageCount));
        OnPropertyChanged(nameof(PageNumber));
        OnPropertyChanged(nameof(PageIndicator));
        OnPropertyChanged(nameof(CurrentPageImage));
        OnPropertyChanged(nameof(CanGoPrevious));
        OnPropertyChanged(nameof(CanGoNext));
        NotifyNavigationChanged();
        NotifyPageSizeChanged();
        RefreshSummary();
    }

    /// <summary>
    /// Passes a change made inside the table controls on to the window: the page count that follows a
    /// change, the export sentence, and the shaping values when the controls settle one themselves.
    /// </summary>
    private void OnTablePropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        switch (args.PropertyName)
        {
            case nameof(ViewModel_Shared_PrintTableOptions.PageCount):
                OnPropertyChanged(nameof(TablePageCountText));
                break;
            case nameof(ViewModel_Shared_PrintTableOptions.ResultText):
                OnPropertyChanged(nameof(TableResultText));
                break;
            case nameof(ViewModel_Shared_PrintTableOptions.SortColumnKey):
                OnPropertyChanged(nameof(TableSortColumnKey));
                break;
            case nameof(ViewModel_Shared_PrintTableOptions.SortDescending):
                OnPropertyChanged(nameof(TableSortDescending));
                break;
            case nameof(ViewModel_Shared_PrintTableOptions.IncludeCorrectionsColumn):
                OnPropertyChanged(nameof(TableIncludeCorrections));
                break;
        }
    }

    /// <summary>
    /// Redraws the pages off the UI thread and puts them back here, where the change that asked for them
    /// was made. A redraw the operator has moved on from, or the job has been cancelled through, is
    /// abandoned rather than replacing the pages they are looking at (FR-069).
    /// </summary>
    private async Task RerenderIfPossibleAsync()
    {
        if (Rerender is null || _suspendRerender)
        {
            return;
        }

        IsRerendering = true;

        try
        {
            var pages = await Task.Run(() => Rerender(_setup), RerenderToken);

            if (!RerenderToken.IsCancellationRequested)
            {
                ReplacePages(pages);
            }
        }
        catch (OperationCanceledException)
        {
            // The job was abandoned while the pages were being redrawn; what is on screen stays.
        }
        catch (Exception exception)
        {
            ResultText = $"The pages could not be redrawn: {exception.Message}";
        }
        finally
        {
            IsRerendering = false;
        }
    }

    /// <summary>The page area a table job is laid out into, in millimetres from the sheet's corner.</summary>
    private static RectangleF AreaFor(Model_PrintSetup setup)
    {
        var (widthInches, heightInches) = setup.ResolvePageSize();

        const float millimetresPerInch = 25.4f;

        // The margins are zero on every job this application sends, so the sheet is the printable area.
        return new RectangleF(
            0f,
            0f,
            widthInches * millimetresPerInch,
            heightInches * millimetresPerInch
        );
    }

    /// <summary>
    /// The printer to open on: the saved one when the machine still has it, otherwise the machine
    /// default, otherwise the first there is (FR-006, FR-012).
    /// </summary>
    public static string ResolvePrinter(IReadOnlyList<string> printers, string saved)
    {
        if (!string.IsNullOrWhiteSpace(saved) && (printers.Count == 0 || printers.Contains(saved)))
        {
            return saved;
        }

        var machineDefault = MachineDefaultPrinter();

        if (
            !string.IsNullOrWhiteSpace(machineDefault)
            && (printers.Count == 0 || printers.Contains(machineDefault))
        )
        {
            return machineDefault;
        }

        return printers.Count > 0 ? printers[0] : saved;
    }

    /// <summary>
    /// What the preview says about the printer it opened on: that none is installed, or that the saved
    /// one is not on this machine and which one was chosen instead (spec Edge Cases, FR-006).
    /// </summary>
    private static string DescribePrinter(
        bool printersKnown,
        IReadOnlyList<string> printers,
        string saved,
        string chosen
    )
    {
        if (printersKnown && printers.Count == 0)
        {
            return "No printer is installed on this machine, so there is nothing to print to. Install one, then open the preview again.";
        }

        if (string.IsNullOrWhiteSpace(saved) || string.Equals(saved, chosen, StringComparison.Ordinal))
        {
            return string.Empty;
        }

        return $"The saved printer '{saved}' is not on this machine. '{chosen}' is selected instead.";
    }

    private static string MachineDefaultPrinter()
    {
        try
        {
            using var probe = new System.Drawing.Printing.PrintDocument();

            return probe.PrinterSettings.PrinterName ?? string.Empty;
        }
        catch (Exception exception) when (exception is InvalidPrinterException or ArgumentException)
        {
            return string.Empty;
        }
    }

    /// <summary>
    /// Grey copy of one page, for showing what a greyscale job will look like.
    /// </summary>
    /// <remarks>
    /// The copy keeps the page's resolution. A fresh bitmap is 96 dpi, and the preview turns a page's pixels
    /// back into the sheet's size by dividing by that resolution, so a copy that lost it was shown a third
    /// larger than the sheet and the bottom of the page fell out of the view.
    /// </remarks>
    private static Image Desaturate(Image page)
    {
        var bitmap = new Bitmap(Math.Max(1, page.Width), Math.Max(1, page.Height));

        if (page.HorizontalResolution > 0 && page.VerticalResolution > 0)
        {
            bitmap.SetResolution(page.HorizontalResolution, page.VerticalResolution);
        }

        using var graphics = Graphics.FromImage(bitmap);
        using var attributes = new System.Drawing.Imaging.ImageAttributes();

        attributes.SetColorMatrix(
            new System.Drawing.Imaging.ColorMatrix(
                new[]
                {
                    new[] { 0.299f, 0.299f, 0.299f, 0f, 0f },
                    new[] { 0.587f, 0.587f, 0.587f, 0f, 0f },
                    new[] { 0.114f, 0.114f, 0.114f, 0f, 0f },
                    new[] { 0f, 0f, 0f, 1f, 0f },
                    new[] { 0f, 0f, 0f, 0f, 1f },
                }
            )
        );

        graphics.DrawImage(
            page,
            new Rectangle(0, 0, bitmap.Width, bitmap.Height),
            0,
            0,
            page.Width,
            page.Height,
            GraphicsUnit.Pixel,
            attributes
        );

        return bitmap;
    }

    private void RefreshSummary()
    {
        var summary = new Model_PrintJobSummary
        {
            Count = PageCount,
            PrinterName = _setup.PrinterName,
            PaperName = _setup.PaperName,
            Landscape = Landscape,
            Copies = _setup.ResolveCopies(),
        };

        SummaryText = Helper_SharedPrintJobSummaryText.Describe(summary);
        DestinationText = Helper_SharedPrintJobSummaryText.DescribeDestination(summary);
    }
}
