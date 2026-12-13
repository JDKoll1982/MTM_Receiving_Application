using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Reprint;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.Services;
using MTM_Receiving_Application.Module_Receiving.Settings;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;
using MTM_Receiving_Application.Module_Shared.ViewModels;

namespace MTM_Receiving_Application.Module_Receiving.ViewModels;

/// <summary>
/// The batch report surface: builds the document once, prints it through the one preview, and saves the
/// same document as a PDF, reporting a build failure with a retry instead of opening an empty page.
/// </summary>
/// <remarks>
/// The report is one document from one builder, so the page the operator reviews, the page the printer
/// receives and the saved PDF cannot disagree about content or page breaks.
/// </remarks>
public partial class ViewModel_Receiving_BatchReport : ObservableObject
{
    /// <summary>The page the report is laid out for: Letter portrait, in millimetres.</summary>
    public const float PageWidthMm = 215.9f;

    /// <summary>The page height the report is laid out for, in millimetres.</summary>
    public const float PageHeightMm = 279.4f;

    private readonly Model_ReprintBatchHandoff _batch;
    private readonly IReadOnlyList<Model_ReceivingLoad> _skids;
    private readonly decimal _tolerance;
    private readonly IService_ReceivingBatchReport _reportService;
    private readonly IService_SharedPrintPreviewLauncher _printPreviewLauncher;
    private readonly IService_SharedPrintPdf _printPdf;
    private readonly IService_LoggingUtility _logger;

    /// <summary>The one result strip: it reports this report's prints and sends the last one again.</summary>
    public ViewModel_Shared_PrintControl PrintControl { get; }

    /// <summary>Creates the surface.</summary>
    /// <param name="batch">The batch the report is about.</param>
    /// <param name="skids">The skids it moved.</param>
    /// <param name="tolerance">The configured reconciliation tolerance.</param>
    /// <param name="logger">The application log.</param>
    /// <param name="printPreviewLauncher">The one preview every print goes through.</param>
    /// <param name="printPdf">What writes the same document to a PDF.</param>
    public ViewModel_Receiving_BatchReport(
        Model_ReprintBatchHandoff batch,
        IReadOnlyList<Model_ReceivingLoad> skids,
        decimal tolerance,
        IService_LoggingUtility logger,
        IService_SharedPrintPreviewLauncher printPreviewLauncher,
        IService_SharedPrintPdf printPdf
    )
    {
        ArgumentNullException.ThrowIfNull(batch);
        ArgumentNullException.ThrowIfNull(skids);
        ArgumentNullException.ThrowIfNull(logger);

        _batch = batch;
        _skids = skids;
        _tolerance = tolerance;
        _logger = logger;
        _printPreviewLauncher =
            printPreviewLauncher ?? throw new ArgumentNullException(nameof(printPreviewLauncher));
        _printPdf = printPdf ?? throw new ArgumentNullException(nameof(printPdf));
        _reportService = new Service_ReceivingBatchReport();

        // The strip reports what this report prints, and its Print again re-sends the retained job.
        PrintControl = ViewModel_Shared_PrintControl.ForSurface(
            PrintTypeCatalog.NormalPrintPaperKey,
            "This batch report",
            _printPreviewLauncher,
            printAction: PrintFromControlAsync
        );
    }

    /// <summary>
    /// Supplies the window a print is parented to, set by the dialog so the preview belongs to it.
    /// </summary>
    public Func<IntPtr>? GetWindowHandle { get; set; }

    /// <summary>The window title, from settings.</summary>
    public string DialogTitle => Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.ReportTitle);

    /// <summary>The print action's text, from settings.</summary>
    public string PrintText => Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.ReportPrint);

    /// <summary>The PDF action's text, from settings.</summary>
    public string SaveAsPdfText => Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.ReportSaveAsPdf);

    /// <summary>The retry action's text, from settings.</summary>
    public string RetryText => Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.ReportRetry);

    /// <summary>The close action's text, from settings.</summary>
    public string CloseText => Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.ReportClose);

    /// <summary>What went wrong, in the operator's words, empty on success.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    public partial string ErrorMessage { get; set; } = string.Empty;

    /// <summary>True when the document could not be built and the retry is offered.</summary>
    public bool HasError => ErrorMessage.Length > 0;

    /// <summary>True when there is a document to print or save.</summary>
    public bool HasDocument => Document is not null;

    /// <summary>True when there is a document to print or save.</summary>
    public bool CanUseDocument => Document is not null;

    /// <summary>The batch identity, for the suggested file name and the log lines.</summary>
    public string BatchId => _batch.BatchId;

    /// <summary>The name the Save as PDF picker starts with.</summary>
    public string SuggestedFileName => $"{DialogTitle} {BatchId}";

    /// <summary>One line under the report: where the PDF went, or what to try instead.</summary>
    [ObservableProperty]
    public partial string StatusMessage { get; set; } = string.Empty;

    /// <summary>What the dialog says the report holds before it is printed.</summary>
    public string SummaryText =>
        Document is null
            ? "Build the report to print or save it."
            : $"{_skids.Count} skid{(_skids.Count == 1 ? string.Empty : "s")}, variance "
                + $"{FormatVariance(_batch.Variance)}.";

    /// <summary>The built document, or null when the build failed.</summary>
    public Model_PrintDocument? Document { get; private set; }

    /// <summary>
    /// Builds the document for this batch. A failure leaves the surface open with the error and the
    /// retry, and never opens an empty report.
    /// </summary>
    [RelayCommand]
    public void Build()
    {
        try
        {
            Document = _reportService.Build(_batch, _skids, _tolerance);
            ErrorMessage = string.Empty;
            StatusMessage = string.Empty;
            _logger.LogInfo($"Batch {_batch.BatchId}: batch report built for {_skids.Count} skid(s)");
        }
        catch (Exception ex)
        {
            Document = null;
            ErrorMessage = Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.ReportBuildFailed);
            _logger.LogError($"Batch {_batch.BatchId}: batch report could not be built", ex);
        }

        OnPropertyChanged(nameof(HasDocument));
        OnPropertyChanged(nameof(CanUseDocument));
        OnPropertyChanged(nameof(SummaryText));
        OnPropertyChanged(nameof(SuggestedFileName));
        PrintCommand.NotifyCanExecuteChanged();
    }

    /// <summary>Builds the document again after a failure.</summary>
    [RelayCommand]
    private void Retry() => Build();

    /// <summary>
    /// Opens the one preview on the report. Closing it sends nothing (FR-002, FR-017).
    /// </summary>
    /// <returns>A task that completes when the preview has closed.</returns>
    [RelayCommand(CanExecute = nameof(CanUseDocument))]
    private async Task PrintAsync()
    {
        if (Document is null)
        {
            return;
        }

        var request = new Model_PrintPreviewRequest(
            Document,
            Document.PrintTypeKey,
            GetWindowHandle?.Invoke() ?? IntPtr.Zero
        );

        // The strip reports this job and keeps the request, so Print again re-sends it (FR-057, FR-059).
        var result = await PrintControl.SendAndReportAsync(request);

        if (result.Outcome == Enum_PrintJobOutcome.Failed)
        {
            NotePrintFailed();
        }
    }

    /// <summary>
    /// Writes the same document the preview shows to a PDF (FR-032): the pages break where the paper's
    /// do, because both come from one layout.
    /// </summary>
    /// <param name="filePath">Where to write the file.</param>
    /// <returns>The outcome, with the page count on success.</returns>
    public async Task<Model_Dao_Result<int>> SavePdfAsync(string filePath)
    {
        if (Document is null)
        {
            return Model_Dao_Result_Factory.Failure<int>("The batch report has not been built.");
        }

        var result = await _printPdf.WriteAsync(
            filePath,
            Document,
            new Model_PrintOptions(),
            PageWidthMm,
            PageHeightMm,
            CancellationToken.None
        );

        if (result.IsSuccess)
        {
            NotePdfSaved(filePath);
            _logger.LogInfo($"Batch {_batch.BatchId}: batch report saved as {filePath}");
        }
        else
        {
            NotePdfFailed();
            _logger.LogError(
                $"Batch {_batch.BatchId}: batch report could not be saved as a PDF: {result.ErrorMessage}"
            );
        }

        return result;
    }

    /// <summary>Records where the PDF went, so the operator can find it.</summary>
    public void NotePdfSaved(string filePath) =>
        StatusMessage = string.Format(
            CultureInfo.CurrentCulture,
            Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.ReportSavedAsPdf),
            filePath
        );

    /// <summary>Records that the PDF could not be saved, and what to try instead.</summary>
    public void NotePdfFailed() =>
        StatusMessage = Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.ReportPdfFailed);

    /// <summary>Records that the print could not be opened, and what to try instead.</summary>
    public void NotePrintFailed() =>
        StatusMessage = Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.ReportPrintFailed);

    private static string FormatVariance(decimal? variance) =>
        variance is null
            ? "\u2014"
            : variance.Value.ToString("+0.##;-0.##;0", CultureInfo.CurrentCulture);

    private static string Text(string key) =>
        ReceivingSettingsDefaults.StringDefaults.TryGetValue(key, out var value)
            ? value
            : string.Empty;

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