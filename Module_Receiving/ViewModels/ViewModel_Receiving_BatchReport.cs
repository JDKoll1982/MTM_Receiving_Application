using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Helpers;
using MTM_Receiving_Application.Module_Core.Models.Reporting;
using MTM_Receiving_Application.Module_Core.Models.Reprint;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.Services;
using MTM_Receiving_Application.Module_Receiving.Settings;

namespace MTM_Receiving_Application.Module_Receiving.ViewModels;

/// <summary>
/// The batch report surface: builds the document once, renders it for preview, and reports a build
/// failure with a retry instead of opening an empty page.
/// </summary>
/// <remarks>
/// The report service is constructed here rather than registered, because this window is its only
/// caller. The dialog itself stays a WebView host; everything the operator reads comes from here.
/// </remarks>
public partial class ViewModel_Receiving_BatchReport : ObservableObject
{
    private readonly Model_ReprintBatchHandoff _batch;
    private readonly IReadOnlyList<Model_ReceivingLoad> _skids;
    private readonly decimal _tolerance;
    private readonly IService_ReceivingBatchReport _reportService;
    private readonly IService_LoggingUtility _logger;

    public ViewModel_Receiving_BatchReport(
        Model_ReprintBatchHandoff batch,
        IReadOnlyList<Model_ReceivingLoad> skids,
        decimal tolerance,
        IService_LoggingUtility logger
    )
    {
        ArgumentNullException.ThrowIfNull(batch);
        ArgumentNullException.ThrowIfNull(skids);
        ArgumentNullException.ThrowIfNull(logger);

        _batch = batch;
        _skids = skids;
        _tolerance = tolerance;
        _logger = logger;
        _reportService = new Service_ReceivingBatchReport();
    }

    /// <summary>The window title, from settings.</summary>
    public string DialogTitle => Text(ReceivingSettingsKeys.BatchEdit.UiText.ReportTitle);

    /// <summary>The print action's text, from settings.</summary>
    public string PrintText => Text(ReceivingSettingsKeys.BatchEdit.UiText.ReportPrint);

    /// <summary>The PDF action's text, from settings.</summary>
    public string SaveAsPdfText => Text(ReceivingSettingsKeys.BatchEdit.UiText.ReportSaveAsPdf);

    /// <summary>The retry action's text, from settings.</summary>
    public string RetryText => Text(ReceivingSettingsKeys.BatchEdit.UiText.ReportRetry);

    /// <summary>The close action's text, from settings.</summary>
    public string CloseText => Text(ReceivingSettingsKeys.BatchEdit.UiText.ReportClose);

    /// <summary>The one page source used by both the preview and the PDF, empty until built.</summary>
    [ObservableProperty]
    private string _previewHtmlDocument = string.Empty;

    /// <summary>The plain-text rendering, shown when the preview cannot render.</summary>
    [ObservableProperty]
    private string _plainTextPreview = string.Empty;

    /// <summary>What went wrong, in the operator's words, empty on success.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string _errorMessage = string.Empty;

    /// <summary>True when the document could not be built and the retry is offered.</summary>
    public bool HasError => ErrorMessage.Length > 0;

    /// <summary>True when there is a document to show or send to a printer.</summary>
    public bool HasDocument => PreviewHtmlDocument.Length > 0;

    /// <summary>The batch identity, for the suggested file name and the log lines.</summary>
    public string BatchId => _batch.BatchId;

    /// <summary>The name the Save as PDF picker starts with.</summary>
    public string SuggestedFileName => $"{DialogTitle} {BatchId}";

    /// <summary>One line under the preview: where the PDF went, or what to try instead.</summary>
    [ObservableProperty]
    private string _statusMessage = string.Empty;

    /// <summary>The built document, or null when the build failed.</summary>
    public Model_FormattedReportDocument? Document { get; private set; }

    /// <summary>
    /// Builds the document for this batch. A failure leaves the window open with the error and the
    /// retry, and never opens an empty preview.
    /// </summary>
    [RelayCommand]
    public void Build()
    {
        try
        {
            Document = _reportService.Build(_batch, _skids, _tolerance);
            PreviewHtmlDocument = Helper_PrintDocumentHtml.BuildPage(Document, autoPrint: false);
            PlainTextPreview = Document.PlainText;
            ErrorMessage = string.Empty;
            StatusMessage = string.Empty;
            _logger.LogInfo($"Batch {_batch.BatchId}: batch report built for {_skids.Count} skid(s)");
        }
        catch (Exception ex)
        {
            Document = null;
            PreviewHtmlDocument = string.Empty;
            PlainTextPreview = string.Empty;
            ErrorMessage = Text(ReceivingSettingsKeys.BatchEdit.UiText.ReportBuildFailed);
            _logger.LogError($"Batch {_batch.BatchId}: batch report could not be built", ex);
        }

        OnPropertyChanged(nameof(HasDocument));
    }

    /// <summary>Builds the document again after a failure.</summary>
    [RelayCommand]
    private void Retry() => Build();

    /// <summary>Records where the PDF went, so the operator can find it.</summary>
    public void NotePdfSaved(string filePath) =>
        StatusMessage = string.Format(
            CultureInfo.CurrentCulture,
            Text(ReceivingSettingsKeys.BatchEdit.UiText.ReportSavedAsPdf),
            filePath
        );

    /// <summary>Records that the PDF could not be saved, and what to try instead.</summary>
    public void NotePdfFailed() =>
        StatusMessage = Text(ReceivingSettingsKeys.BatchEdit.UiText.ReportPdfFailed);

    /// <summary>Records that the print page could not be opened, and what to try instead.</summary>
    public void NotePrintFailed() =>
        StatusMessage = Text(ReceivingSettingsKeys.BatchEdit.UiText.ReportPrintFailed);

    /// <summary>
    /// Writes the printable page to a temporary file and returns its path, which is what the print
    /// action opens in the default browser.
    /// </summary>
    public async Task<string> WritePrintablePageAsync()
    {
        if (Document is null)
        {
            throw new InvalidOperationException("The batch report has not been built.");
        }

        var filePath = Path.Combine(
            Path.GetTempPath(),
            $"mtm-batch-report-{_batch.BatchId}-{DateTime.Now:yyyyMMdd-HHmmss}.html"
        );

        await File.WriteAllTextAsync(
            filePath,
            Helper_PrintDocumentHtml.BuildPage(Document, autoPrint: true)
        );

        return filePath;
    }

    private static string Text(string key) =>
        ReceivingSettingsDefaults.StringDefaults.TryGetValue(key, out var value)
            ? value
            : string.Empty;
}
