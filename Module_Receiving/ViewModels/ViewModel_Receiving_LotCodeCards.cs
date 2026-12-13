using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MTM_Receiving_Application.Module_LabelPrinting.Contracts;
using MTM_Receiving_Application.Module_Receiving.Helpers;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;
using MTM_Receiving_Application.Module_ShipRec_Tools.Contracts;
using MTM_Receiving_Application.Module_ShipRec_Tools.Enums;
using MTM_Receiving_Application.Module_ShipRec_Tools.Helpers;
using MTM_Receiving_Application.Module_ShipRec_Tools.Models;

namespace MTM_Receiving_Application.Module_Receiving.ViewModels;

/// <summary>
/// The lot code card window: the lots behind the labels the operator ticked, how many sheets of each to
/// print, and whether the Heat / Lot Markings report goes out with them.
/// </summary>
/// <remarks>
/// The cards print on the normal label's setup, because they come off the same printer as the tags, so the
/// operator configures nothing new. The report is an ordinary paper job and takes the normal print paper's
/// setup instead. One Print sends the cards and, when asked, the report after them, in that order: the cards
/// are what the handler is waiting for.
/// </remarks>
public partial class ViewModel_Receiving_LotCodeCards : ObservableObject
{
    /// <summary>The window's title, which is also what the cards' job is called.</summary>
    public const string WindowTitle = "Lot Code Cards";

    private readonly IService_LabelPrinting? _labelPrinting;
    private readonly IService_Tool_LotMarking? _lotMarking;
    private readonly IService_SharedPrintPreviewLauncher? _previewLauncher;

    private readonly TaskCompletionSource _completion = new(
        TaskCreationOptions.RunContinuationsAsynchronously
    );

    /// <summary>Creates the window for one run.</summary>
    /// <param name="labelPrinting">What prints the cards, on the normal label's setup.</param>
    /// <param name="lotMarking">The lot ledger the optional report is read from.</param>
    /// <param name="previewLauncher">What opens the report's preview, on the normal print paper's setup.</param>
    public ViewModel_Receiving_LotCodeCards(
        IService_LabelPrinting? labelPrinting = null,
        IService_Tool_LotMarking? lotMarking = null,
        IService_SharedPrintPreviewLauncher? previewLauncher = null
    )
    {
        _labelPrinting = labelPrinting;
        _lotMarking = lotMarking;
        _previewLauncher = previewLauncher;
    }

    /// <summary>The lots whose labels were ticked, each with the sheets it should print.</summary>
    public ObservableCollection<Model_ReceivingLotCodeCardRow> Rows { get; } = [];

    /// <summary>What the window is for, in the operator's words.</summary>
    public string Description =>
        "Cards for the lots on the labels you ticked. A sheet holds eight cards, four across and two down, "
        + "with cut lines between them. Set the sheets each lot needs, and choose whether the Heat / Lot "
        + "Markings report goes out with them.";

    /// <summary>How many lots the run covers, as the toolbar pill words it.</summary>
    public string LotCountText => $"{Rows.Count} lot(s)";

    /// <summary>How many sheets the run prints in total, as the toolbar pill words it.</summary>
    public string SheetCountText => $"{Rows.Sum(row => row.WholeSheets)} sheet(s)";

    /// <summary>True when there is a lot to print at all.</summary>
    public bool HasRows => Rows.Count > 0;

    /// <summary>True when there is nothing to print, so the empty state takes the list's place.</summary>
    public bool HasNoRows => !HasRows;

    /// <summary>The most sheets one lot may print.</summary>
    public int MaximumSheets => Model_ReceivingLotCodeCardRow.MaximumSheets;

    /// <summary>The least sheets one lot may print.</summary>
    public int MinimumSheets => Model_ReceivingLotCodeCardRow.MinimumSheets;

    /// <summary>Whether the Heat / Lot Markings report goes out after the cards.</summary>
    [ObservableProperty]
    public partial bool PrintReport { get; set; }

    /// <summary>The first day the report covers, or <c>null</c> for no start.</summary>
    [ObservableProperty]
    public partial DateTimeOffset? ReportFromDate { get; set; }

    /// <summary>The last day the report covers, or <c>null</c> for no end.</summary>
    [ObservableProperty]
    public partial DateTimeOffset? ReportToDate { get; set; }

    /// <summary>
    /// The report's range as the button words it, so the operator reads which days the sheet will cover
    /// without opening the flyout.
    /// </summary>
    public string ReportRangeText =>
        (ReportFromDate, ReportToDate) switch
        {
            (null, null) => "Date range: any day",
            ({ } from, null) => $"Date range: from {from:MM/dd/yyyy}",
            (null, { } to) => $"Date range: to {to:MM/dd/yyyy}",
            ({ } from, { } to) => $"Date range: {from:MM/dd/yyyy} – {to:MM/dd/yyyy}",
        };

    partial void OnReportFromDateChanged(DateTimeOffset? value) =>
        OnPropertyChanged(nameof(ReportRangeText));

    partial void OnReportToDateChanged(DateTimeOffset? value) =>
        OnPropertyChanged(nameof(ReportRangeText));

    /// <summary>The sentence under the list: what the cards need, or what the last run did.</summary>
    [ObservableProperty]
    public partial string StatusMessage { get; set; } = string.Empty;

    /// <summary>True while a job is being prepared or sent.</summary>
    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    /// <summary>True when there is a sentence to read under the list.</summary>
    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);

    /// <summary>True when the cards can be sent: there is a lot to print and nothing is in flight.</summary>
    public bool CanPrint => HasRows && !IsBusy && _labelPrinting is not null;

    /// <summary>The window the jobs are centred on.</summary>
    public IntPtr OwnerWindowHandle { get; set; }

    /// <summary>Completes when the operator closes the window.</summary>
    public Task Completion => _completion.Task;

    /// <summary>True once the cards actually reached the spooler.</summary>
    public bool CardsWereSent { get; private set; }

    /// <summary>True once the report actually reached the spooler.</summary>
    public bool ReportWasSent { get; private set; }

    /// <summary>
    /// Fills the window with the lots behind the chosen labels and opens the report's range on the days the
    /// labels themselves cover, which is the range an operator almost always wants.
    /// </summary>
    /// <param name="loads">The rows whose labels were ticked.</param>
    /// <param name="enabledLotMarkingParts">
    /// The part numbers that still receive a lot code, or <c>null</c> when that list is unknown. A part taken
    /// off the list keeps the marking its row was saved with, so it is filtered here rather than trusted.
    /// </param>
    public void Initialize(
        IReadOnlyList<Model_ReceivingLoad> loads,
        IReadOnlySet<string>? enabledLotMarkingParts = null
    )
    {
        ArgumentNullException.ThrowIfNull(loads);

        Rows.Clear();

        foreach (var card in Helper_ReceivingLotCodeCards.Build(loads, enabledLotMarkingParts))
        {
            var row = new Model_ReceivingLotCodeCardRow(card);

            row.PropertyChanged += OnRowPropertyChanged;
            Rows.Add(row);
        }

        var days = loads.Select(load => load.ReceivedDate.Date).ToList();

        ReportFromDate = days.Count == 0 ? null : new DateTimeOffset(days.Min());
        ReportToDate = days.Count == 0 ? null : new DateTimeOffset(days.Max());

        StatusMessage = HasRows
            ? $"{LotCountText} from the ticked labels."
            : "None of the ticked labels carries a lot code, so there are no cards to print.";

        OnPropertyChanged(nameof(LotCountText));
        OnPropertyChanged(nameof(SheetCountText));
        OnPropertyChanged(nameof(HasRows));
        OnPropertyChanged(nameof(HasNoRows));
        OnPropertyChanged(nameof(CanPrint));
        PrintCommand.NotifyCanExecuteChanged();
    }

    /// <summary>Closes the window without printing anything further.</summary>
    [RelayCommand]
    private void Close() => _completion.TrySetResult();

    /// <summary>
    /// Sends the card sheets and, when asked, the Heat / Lot Markings report after them. A refused or
    /// cancelled card run stops there: the report describes what was just cut out, so it would be a lie
    /// without the cards.
    /// </summary>
    /// <returns>A task that completes when the last job has been answered.</returns>
    [RelayCommand(CanExecute = nameof(CanPrint))]
    public async Task PrintAsync()
    {
        if (_labelPrinting is null || Rows.Count == 0)
        {
            return;
        }

        IsBusy = true;

        try
        {
            var sheets = Rows
                .SelectMany(row => Enumerable.Repeat(row.Card, Math.Max(1, row.WholeSheets)))
                .ToList();

            var cards = await _labelPrinting.PreviewLotCodeCardSheetsAsync(sheets, OwnerWindowHandle);

            CardsWereSent = cards.Outcome == Enum_PrintJobOutcome.Sent;
            StatusMessage = Helper_SharedPrintResultText.Describe(cards);

            if (!CardsWereSent || !PrintReport)
            {
                return;
            }

            StatusMessage = $"{StatusMessage} {await SendReportAsync()}";
        }
        catch (Exception exception)
        {
            StatusMessage = $"The cards could not be printed: {exception.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    /// Sends the Heat / Lot Markings report for the chosen range and returns the sentence that goes beside
    /// the cards' outcome.
    /// </summary>
    private async Task<string> SendReportAsync()
    {
        if (_lotMarking is null || _previewLauncher is null)
        {
            return "The report was not sent: this build has no lot ledger to read it from.";
        }

        var filter = new Model_Tool_LotMarkingFilter(
            ReportFromDate?.Date,
            ReportToDate?.Date,
            Enum_LotMarkingSortField.LastReceiptDate,
            IsDescending: true
        );

        var ledger = await _lotMarking.GetLedgerAsync(searchText: null, partId: null, filter);

        if (!ledger.IsSuccess)
        {
            return $"The report was not sent: {ledger.ErrorMessage}";
        }

        var rows = ledger.Data ?? [];

        var document = Helper_Tool_LotMarkingPrintDocument.Create(
            rows,
            Model_Tool_LotMarkingColumnCatalog.DefaultVisibleKeys,
            ReportHeaderLines(rows.Count)
        );

        var result = await _previewLauncher.ShowAsync(
            new Model_PrintPreviewRequest(
                document,
                PrintTypeCatalog.NormalPrintPaperKey,
                OwnerWindowHandle
            )
        );

        ReportWasSent = result.Outcome == Enum_PrintJobOutcome.Sent;

        return Helper_SharedPrintResultText.Describe(result);
    }

    /// <summary>The filter lines the report prints above its table, so a sheet says what it covers.</summary>
    private IEnumerable<string> ReportHeaderLines(int lotCount)
    {
        yield return $"Dates: {DescribeRange()} · Sorted by: Last receipt, newest first";
        yield return $"Lots on this sheet: {lotCount}";
    }

    private string DescribeRange() =>
        (ReportFromDate, ReportToDate) switch
        {
            (null, null) => "no date limit",
            ({ } from, null) => $"from {from:MM/dd/yyyy}",
            (null, { } to) => $"to {to:MM/dd/yyyy}",
            ({ } from, { } to) => $"{from:MM/dd/yyyy} to {to:MM/dd/yyyy}",
        };

    partial void OnStatusMessageChanged(string value) =>
        OnPropertyChanged(nameof(HasStatusMessage));

    partial void OnIsBusyChanged(bool value)
    {
        OnPropertyChanged(nameof(CanPrint));
        PrintCommand.NotifyCanExecuteChanged();
    }

    private void OnRowPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(Model_ReceivingLotCodeCardRow.Sheets))
        {
            OnPropertyChanged(nameof(SheetCountText));
        }
    }
}
