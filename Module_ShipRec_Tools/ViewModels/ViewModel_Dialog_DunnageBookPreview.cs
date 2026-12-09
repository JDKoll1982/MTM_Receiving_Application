using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;
using MTM_Receiving_Application.Module_Shared.ViewModels;

namespace MTM_Receiving_Application.Module_ShipRec_Tools.ViewModels;

/// <summary>
/// The generated dunnage book, ready to print. The dialog shows no page of its own: the one preview is where
/// a book is looked at, and it is the same page the printer receives (FR-002, FR-003, FR-014, FR-017).
/// </summary>
public partial class ViewModel_Dialog_DunnageBookPreview : ObservableObject
{
    private readonly IService_ErrorHandler _errorHandler;
    private readonly IService_LoggingUtility _logger;
    private readonly IService_SharedPrintPreviewLauncher _printPreviewLauncher;

    /// <summary>The one result strip: it reports this page's prints and sends the last one again on request.</summary>
    public ViewModel_Shared_PrintControl PrintControl { get; }
    private Model_PrintDocument? _document;

    /// <summary>
    /// Supplies the window a print is parented to, set by the dialog so the preview belongs to it.
    /// </summary>
    public Func<IntPtr>? GetWindowHandle { get; set; }

    /// <summary>The book's title, which is the document's.</summary>
    public string DialogTitle =>
        string.IsNullOrWhiteSpace(_document?.Title) ? "Dunnage Book" : _document!.Title;

    /// <summary>How many parts the book covers, so the dialog says something before it is printed.</summary>
    public int PartCount { get; private set; }

    /// <summary>What the dialog says about the book it will print.</summary>
    public string SummaryText =>
        _document is null
            ? "Generate a book to print it."
            : $"{PartCount} part{(PartCount == 1 ? string.Empty : "s")} ready to print.";

    /// <summary>Creates the dialog's view model.</summary>
    /// <param name="errorHandler">Where a failed print is reported.</param>
    /// <param name="logger">The application log.</param>
    /// <param name="printPreviewLauncher">The one preview every print goes through.</param>
    public ViewModel_Dialog_DunnageBookPreview(
        IService_ErrorHandler errorHandler,
        IService_LoggingUtility logger,
        IService_SharedPrintPreviewLauncher printPreviewLauncher
    )
    {
        _errorHandler = errorHandler ?? throw new ArgumentNullException(nameof(errorHandler));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _printPreviewLauncher =
            printPreviewLauncher ?? throw new ArgumentNullException(nameof(printPreviewLauncher));

        // The strip reports what this page prints, and its Print again re-sends the retained job.
        PrintControl = ViewModel_Shared_PrintControl.ForSurface(
            PrintTypeCatalog.NormalPrintPaperKey,
            "This book",
            _printPreviewLauncher,
            printAction: PrintFromControlAsync
        );
    }

    /// <summary>Takes the book the generator built.</summary>
    /// <param name="document">The book document.</param>
    /// <param name="partCount">How many parts it covers.</param>
    public void Initialize(Model_PrintDocument document, int partCount)
    {
        _document = document ?? throw new ArgumentNullException(nameof(document));
        PartCount = partCount;

        OnPropertyChanged(nameof(DialogTitle));
        OnPropertyChanged(nameof(SummaryText));
    }

    /// <summary>Opens the one preview on the book and prints from there.</summary>
    /// <returns>A task that completes when the preview has closed.</returns>
    [RelayCommand]
    private async Task PrintAsync()
    {
        if (_document is null)
        {
            return;
        }

        var request = new Model_PrintPreviewRequest(
            _document,
            _document.PrintTypeKey,
            GetWindowHandle?.Invoke() ?? IntPtr.Zero
        );

        // The strip reports this job and keeps the request, so Print again re-sends it (FR-057, FR-059).
        var printResult = await PrintControl.SendAndReportAsync(request);

        if (printResult.Outcome == Enum_PrintJobOutcome.Failed)
        {
            _logger.LogWarning(
                $"The dunnage book could not be printed: {printResult.Message ?? printResult.Outcome.ToString()}"
            );

            await _errorHandler.ShowUserErrorAsync(
                Helper_SharedPrintResultText.Describe(printResult),
                "Dunnage Book Print",
                nameof(PrintAsync)
            );
        }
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