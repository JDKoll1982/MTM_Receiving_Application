using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Printing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_LabelPrinting.Contracts;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.Blank;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.DieLocation;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.Dunnage;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.DunnageMini;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.HomeLocation;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.LotCodeCard;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.Message;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.MiniPart;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.RackLabel;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.Raffle;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.Receiving;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.ReceivingMini;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.Volvo;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Services;
using MTM_Receiving_Application.Module_Shared.Settings;

namespace MTM_Receiving_Application.Module_LabelPrinting.Services;

/// <summary>
/// Sends labels to a printer from the application's own layout instead of through LABELVIEW.
/// </summary>
/// <remarks>
/// The direct path is the preview's path minus the window: the print type comes from the catalogue, the
/// complete saved setup is resolved and validated, and the spooling happens on a worker thread with the
/// caller's token tested between pages (FR-039, FR-040, FR-069). Both paths answer with the shared job
/// result so every surface reports the same thing (FR-056).
/// </remarks>
public class Service_LabelPrinting : IService_LabelPrinting
{
    private const string LogContext = nameof(Service_LabelPrinting);

    private readonly IService_LoggingUtility _logger;
    private readonly IService_LabelPrintSettings _printSettings;
    private readonly IService_SharedPrinterCapabilities _capabilities;
    private readonly IService_SharedPrintPreviewLauncher _launcher;
    private readonly Service_SharedPrintJobValidator _validator;
    private readonly Service_SharedPrintJobLogger _jobLogger;
    private readonly IService_UserSessionManager _sessionManager;

    /// <summary>
    /// Creates the printing service.
    /// </summary>
    /// <param name="logger">The application log.</param>
    /// <param name="printSettings">The label-keyed face over the one print setup store.</param>
    /// <param name="capabilities">The one owner of printer facts and of applying a setup to a job.</param>
    /// <param name="launcher">The one preview, which the preview path opens and prints from.</param>
    /// <param name="validator">The pre-print rules for the label's print type.</param>
    /// <param name="jobLogger">The one job entry every print writes.</param>
    /// <param name="sessionManager">The session, which names the operator.</param>
    public Service_LabelPrinting(
        IService_LoggingUtility logger,
        IService_LabelPrintSettings printSettings,
        IService_SharedPrinterCapabilities capabilities,
        IService_SharedPrintPreviewLauncher launcher,
        Service_SharedPrintJobValidator validator,
        Service_SharedPrintJobLogger jobLogger,
        IService_UserSessionManager sessionManager
    )
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _printSettings = printSettings ?? throw new ArgumentNullException(nameof(printSettings));
        _capabilities = capabilities ?? throw new ArgumentNullException(nameof(capabilities));
        _launcher = launcher ?? throw new ArgumentNullException(nameof(launcher));
        _validator = validator ?? throw new ArgumentNullException(nameof(validator));
        _jobLogger = jobLogger ?? throw new ArgumentNullException(nameof(jobLogger));
        _sessionManager = sessionManager ?? throw new ArgumentNullException(nameof(sessionManager));
    }

    /// <summary>
    /// The tags and setup of the job that went out last, kept so <c>Print again</c> repeats exactly that
    /// job and never re-reads the queue (FR-057, FR-058).
    /// </summary>
    public RetainedLabelJob? RetainedJob { get; private set; }

    /// <summary>
    /// The job that was previewed last, as the request the preview was shown, so a repeat re-sends that
    /// document and setup rather than rebuilding it from a queue (FR-057, FR-058).
    /// </summary>
    private Model_PrintPreviewRequest? _retainedPreview;

    /// <inheritdoc />
    public Task<Model_PrintJobResult> PreviewMessageLabelsAsync(
        IReadOnlyList<Model_MessageLabelContent> labels,
        IntPtr ownerHandle,
        CancellationToken cancellationToken = default
    ) =>
        PreviewAsync(
            BuildMessageLayouts(labels),
            Label_MessageTemplate.LabelKey,
            ownerHandle,
            cancellationToken
        );

    /// <inheritdoc />
    public Task<Model_PrintJobResult> PreviewLotCodeCardSheetsAsync(
        IReadOnlyList<Model_LotCodeCardContent> sheets,
        IntPtr ownerHandle,
        CancellationToken cancellationToken = default
    ) =>
        PreviewAsync(
            BuildLotCodeCardLayouts(sheets),
            Label_LotCodeCardTemplate.LabelKey,
            ownerHandle,
            cancellationToken
        );

    /// <inheritdoc />
    public Task<Model_PrintJobResult> PreviewMiniPartLabelSheetsAsync(
        IReadOnlyList<Model_MiniPartLabelContent> lines,
        IntPtr ownerHandle,
        CancellationToken cancellationToken = default
    ) =>
        PreviewAsync(
            BuildMiniPartLabelLayouts(lines),
            Label_MiniPartLabelTemplate.LabelKey,
            ownerHandle,
            cancellationToken
        );

    /// <inheritdoc />
    public Task<Model_PrintJobResult> PreviewReceivingLabelsAsync(
        IReadOnlyList<Model_ReceivingLabelContent> tags,
        IntPtr ownerHandle,
        CancellationToken cancellationToken = default,
        IProgress<Model_SharedProgressStatus>? progress = null,
        Action? previewWindowShown = null
    ) =>
        PreviewAsync(
            BuildReceivingLayouts(tags),
            Label_ReceivingTemplate.LabelKey,
            ownerHandle,
            cancellationToken,
            setup => RetainedJob = new RetainedLabelJob(tags, setup),
            progress,
            previewWindowShown
        );

    /// <inheritdoc />
    public Task<Model_PrintJobResult> PreviewReceivingMiniLabelsAsync(
        IReadOnlyList<Model_ReceivingLabelContent> tags,
        IntPtr ownerHandle,
        CancellationToken cancellationToken = default,
        IProgress<Model_SharedProgressStatus>? progress = null,
        Action? previewWindowShown = null
    ) =>
        PreviewAsync(
            BuildReceivingMiniLayouts(tags),
            Label_ReceivingMiniTemplate.LabelKey,
            ownerHandle,
            cancellationToken,
            setup => RetainedJob = new RetainedLabelJob(tags, setup),
            progress,
            previewWindowShown
        );

    /// <inheritdoc />
    public Task<Model_PrintJobResult> PreviewBlankLabelsAsync(
        string blankLabelType,
        int labelCount,
        IntPtr ownerHandle,
        CancellationToken cancellationToken = default,
        IProgress<Model_SharedProgressStatus>? progress = null,
        Action? previewWindowShown = null
    )
    {
        var definition = Helper_BlankLabelCatalog.Resolve(blankLabelType);
        var layouts = Label_BlankTemplate.BuildLayouts(
            definition,
            Helper_BlankLabelCatalog.ClampLabelCount(labelCount)
        );

        return PreviewAsync(
            layouts,
            definition.LabelKey,
            ownerHandle,
            cancellationToken,
            progress: progress,
            previewWindowShown: previewWindowShown,
            documentTitle: $"Blank {definition.DisplayName} Label",
            forceSingleCopy: true,
            isBlankLabel: true
        );
    }

    /// <inheritdoc />
    public Task<Model_PrintJobResult> PreviewDunnageLabelsAsync(
        IReadOnlyList<Model_DunnageLabelContent> tags,
        IntPtr ownerHandle,
        CancellationToken cancellationToken = default
    ) =>
        PreviewAsync(
            BuildDunnageLayouts(tags),
            Label_DunnageTemplate.LabelKey,
            ownerHandle,
            cancellationToken
        );

    /// <inheritdoc />
    public Task<Model_PrintJobResult> PreviewDunnageMiniLabelsAsync(
        IReadOnlyList<Model_DunnageLabelContent> tags,
        IntPtr ownerHandle,
        CancellationToken cancellationToken = default
    )
    {
        var raffleOnly =
            tags is { Count: > 0 }
            && tags.All(tag => Label_RaffleTemplate.IsRaffle(tag));

        return PreviewAsync(
            BuildDunnageMiniLayouts(tags),
            Label_DunnageMiniTemplate.LabelKey,
            ownerHandle,
            cancellationToken,
            documentTitle: raffleOnly ? Label_RaffleTemplate.LabelName : null
        );
    }

    /// <inheritdoc />
    public Task<Model_PrintJobResult> PreviewVolvoLabelsAsync(
        IReadOnlyList<Model_VolvoLabelContent> tags,
        IntPtr ownerHandle,
        CancellationToken cancellationToken = default
    ) =>
        PreviewAsync(
            BuildVolvoLayouts(tags),
            Label_VolvoTemplate.LabelKey,
            ownerHandle,
            cancellationToken
        );

    /// <inheritdoc />
    public Task<Model_PrintJobResult> PreviewRackLabelsAsync(
        IReadOnlyList<string> locations,
        IntPtr ownerHandle,
        CancellationToken cancellationToken = default
    ) =>
        PreviewAsync(
            BuildRackLayouts(locations),
            Label_RackLabelTemplate.LabelKey,
            ownerHandle,
            cancellationToken
        );

    /// <inheritdoc />
    public Task<Model_PrintJobResult> PreviewHomeLocationLabelsAsync(
        IReadOnlyList<Model_HomeLocationContent> labels,
        IntPtr ownerHandle,
        CancellationToken cancellationToken = default
    ) =>
        PreviewAsync(
            BuildHomeLocationLayouts(labels),
            Label_HomeLocationTemplate.LabelKey,
            ownerHandle,
            cancellationToken
        );

    /// <inheritdoc />
    public Task<Model_PrintJobResult> PreviewDieLocationLabelsAsync(
        IReadOnlyList<Model_DieLocationLabel> labels,
        IntPtr ownerHandle,
        CancellationToken cancellationToken = default
    ) =>
        PreviewAsync(
            BuildDieLocationLayouts(labels),
            Label_DieLocationTemplate.LabelKey,
            ownerHandle,
            cancellationToken
        );

    private static IReadOnlyList<Model_LabelLayout> BuildReceivingLayouts(
        IReadOnlyList<Model_ReceivingLabelContent> tags
    ) => tags is null ? [] : tags.Select(tag => Label_ReceivingTemplate.Create(tag)).ToList();

    private static IReadOnlyList<Model_LabelLayout> BuildMessageLayouts(
        IReadOnlyList<Model_MessageLabelContent> labels
    ) =>
        labels is null
            ? []
            : labels.Select(label => Label_MessageTemplate.Create(label)).ToList();

    private static IReadOnlyList<Model_LabelLayout> BuildLotCodeCardLayouts(
        IReadOnlyList<Model_LotCodeCardContent> sheets
    ) =>
        sheets is null
            ? []
            : sheets.Select(sheet => Label_LotCodeCardTemplate.Create(sheet)).ToList();

    private static IReadOnlyList<Model_LabelLayout> BuildMiniPartLabelLayouts(
        IReadOnlyList<Model_MiniPartLabelContent> lines
    ) =>
        lines is null
            ? []
            : Label_MiniPartLabelTemplate.CreateSheets(lines);

    private static IReadOnlyList<Model_LabelLayout> BuildReceivingMiniLayouts(
        IReadOnlyList<Model_ReceivingLabelContent> tags
    ) => tags is null ? [] : tags.Select(tag => Label_ReceivingMiniTemplate.Create(tag)).ToList();

    private static IReadOnlyList<Model_LabelLayout> BuildDunnageLayouts(
        IReadOnlyList<Model_DunnageLabelContent> tags
    ) => tags is null ? [] : tags.Select(tag => Label_DunnageTemplate.Create(tag)).ToList();

    private static IReadOnlyList<Model_LabelLayout> BuildDunnageMiniLayouts(
        IReadOnlyList<Model_DunnageLabelContent> tags
    ) =>
        tags is null
            ? []
            : tags
                .Select(tag =>
                    Label_RaffleTemplate.IsRaffle(tag)
                        ? Label_RaffleTemplate.Create(tag)
                        : Label_DunnageMiniTemplate.Create(tag)
                )
                .ToList();

    private static IReadOnlyList<Model_LabelLayout> BuildVolvoLayouts(
        IReadOnlyList<Model_VolvoLabelContent> tags
    ) => tags is null ? [] : tags.Select(tag => Label_VolvoTemplate.Create(tag)).ToList();

    private static IReadOnlyList<Model_LabelLayout> BuildRackLayouts(
        IReadOnlyList<string> locations
    ) =>
        locations is null
            ? []
            : locations
                .Select(location => Label_RackLabelTemplate.Create(new Model_RackLabelContent(location)))
                .ToList();

    private static IReadOnlyList<Model_LabelLayout> BuildHomeLocationLayouts(
        IReadOnlyList<Model_HomeLocationContent> labels
    ) =>
        labels is null
            ? []
            : labels.Select(label => Label_HomeLocationTemplate.Create(label)).ToList();

    private static IReadOnlyList<Model_LabelLayout> BuildDieLocationLayouts(
        IReadOnlyList<Model_DieLocationLabel> labels
    ) =>
        labels is null
            ? []
            : labels.Select(label => Label_DieLocationTemplate.Create(label)).ToList();

    /// <summary>
    /// Opens the one preview for a set of pages on one label. Every label goes through here, so the
    /// preview, the refusal and the result strip cannot differ between them.
    /// </summary>
    private async Task<Model_PrintJobResult> PreviewAsync(
        IReadOnlyList<Model_LabelLayout> layouts,
        string labelKey,
        IntPtr ownerHandle,
        CancellationToken cancellationToken,
        Action<Model_PrintSetup>? rememberSetup = null,
        IProgress<Model_SharedProgressStatus>? progress = null,
        Action? previewWindowShown = null,
        string? documentTitle = null,
        bool forceSingleCopy = false,
        bool isBlankLabel = false
    )
    {
        progress?.Report(
            new Model_SharedProgressStatus(
                "Preparing the printer setup…",
                $"{layouts.Count} label(s) are waiting to be shown."
            )
        );

        var prepared = await PrepareAsync(
            layouts,
            labelKey,
            printerName: null,
            documentTitle: documentTitle,
            forceSingleCopy: forceSingleCopy,
            isBlankLabel: isBlankLabel,
            checkPrinter: false
        );

        if (prepared.Refusal is not null)
        {
            return prepared.Refusal;
        }

        try
        {
            progress?.Report(
                new Model_SharedProgressStatus(
                    "Building the pages…",
                    "The preview draws the same pages the printer will receive."
                )
            );

            // The surface's ordinary print opens the one preview and prints from there, so the page the
            // operator saw is the page the printer receives (FR-001, FR-002, FR-078).
            var request = new Model_PrintPreviewRequest(
                prepared.Document,
                prepared.Document.PrintTypeKey,
                ownerHandle,
                RetainedJob: prepared.Document,
                CancellationToken: cancellationToken,
                Progress: progress,
                PreviewWindowShown: previewWindowShown
            );

            _retainedPreview = request;

            var result = await _launcher.ShowAsync(request);

            if (result.Outcome == Enum_PrintJobOutcome.Sent)
            {
                rememberSetup?.Invoke(prepared.Setup.Clone());
            }

            return result;
        }
        catch (OperationCanceledException)
        {
            return Cancel(prepared.Result);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                $"The labels could not be printed on '{prepared.Setup.PrinterName}'.",
                exception,
                LogContext
            );

            return Fail(
                prepared.Result,
                $"The labels could not be printed on '{prepared.Setup.PrinterName}': {exception.Message}"
            );
        }
    }

    /// <inheritdoc />
    public async Task<Model_PrintJobResult> PrintReceivingLabelsAsync(
        IReadOnlyList<Model_ReceivingLabelContent> tags,
        string? printerName = null,
        CancellationToken cancellationToken = default
    )
    {
        var prepared = await PrepareAsync(
            BuildReceivingLayouts(tags),
            Label_ReceivingTemplate.LabelKey,
            printerName
        );

        if (prepared.Refusal is not null)
        {
            return prepared.Refusal;
        }

        try
        {
            // Preparation and spooling leave the caller's thread, and the token is tested between pages
            // inside the job, so closing the surface abandons it before the rest is spooled (FR-069).
            await Task.Run(
                () =>
                {
                    using var document = BuildPrintDocument(
                        prepared.Document,
                        prepared.Setup,
                        cancellationToken
                    );

                    SendToSpooler(document);
                },
                cancellationToken
            );

            await RememberSetupAsync(prepared.Setup);

            RetainedJob = new RetainedLabelJob(tags, prepared.Setup.Clone());

            return MarkSent(prepared.Result);
        }
        catch (OperationCanceledException)
        {
            _logger.LogInfo(
                $"The receiving label job on '{prepared.Setup.PrinterName}' was cancelled before it finished."
            );

            return Cancel(prepared.Result);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                $"The receiving labels could not be printed on '{prepared.Setup.PrinterName}'.",
                exception,
                LogContext
            );

            return Fail(
                prepared.Result,
                $"The labels could not be printed on '{prepared.Setup.PrinterName}': {exception.Message}"
            );
        }
    }

    /// <inheritdoc />
    public async Task<Model_PrintJobResult> PrintRetainedJobAsync(
        IntPtr ownerHandle,
        CancellationToken cancellationToken = default
    )
    {
        if (_retainedPreview is null)
        {
            return new Model_PrintJobResult
            {
                JobId = Guid.NewGuid().ToString("N"),
                Outcome = Enum_PrintJobOutcome.Refused,
                Message = "There is no job to send again yet.",
            };
        }

        // The same document, the same setup, the same label: the retained job is what a repeat sends.
        var request = _retainedPreview with
        {
            OwnerWindowHandle = ownerHandle,
            CancellationToken = cancellationToken,
        };

        return await _launcher.ShowAsync(request);
    }

    /// <inheritdoc />
    public Bitmap RenderReceivingLabel(Model_ReceivingLabelContent tag, float dotsPerInch = 150f)
    {
        ArgumentNullException.ThrowIfNull(tag);

        return Helper_LabelPageRenderer.Render(
            Label_ReceivingTemplate.Create(tag),
            Math.Clamp(dotsPerInch, 72f, 600f)
        );
    }

    /// <inheritdoc />
    public Bitmap RenderRackLabel(string location, float dotsPerInch = 150f)
    {
        return Helper_LabelPageRenderer.Render(
            Label_RackLabelTemplate.Create(new Model_RackLabelContent(location)),
            Math.Clamp(dotsPerInch, 72f, 600f)
        );
    }

    /// <inheritdoc />
    public Bitmap RenderHomeLocationLabel(
        string partNumber,
        string location,
        float dotsPerInch = 150f
    )
    {
        return Helper_LabelPageRenderer.Render(
            Label_HomeLocationTemplate.Create(new Model_HomeLocationContent(partNumber, location)),
            Math.Clamp(dotsPerInch, 72f, 600f)
        );
    }

    /// <inheritdoc />
    public Bitmap RenderDieLocationLabel(
        Model_DieLocationLabel content,
        float dotsPerInch = 150f
    )
    {
        return Helper_LabelPageRenderer.Render(
            Label_DieLocationTemplate.Create(content),
            Math.Clamp(dotsPerInch, 72f, 600f)
        );
    }

    /// <inheritdoc />
    public Bitmap RenderMessageLabel(Model_MessageLabelContent content, float dotsPerInch = 150f)
    {
        ArgumentNullException.ThrowIfNull(content);

        return Helper_LabelPageRenderer.Render(
            Label_MessageTemplate.Create(content),
            Math.Clamp(dotsPerInch, 72f, 600f)
        );
    }

    /// <inheritdoc />
    public IReadOnlyList<string> GetInstalledPrinters() => _capabilities.GetInstalledPrinters();

    /// <summary>
    /// Sends one built job. A test overrides this so a probe can inspect the document instead of
    /// spending paper.
    /// </summary>
    /// <param name="document">The job to send.</param>
    protected virtual void SendToSpooler(PrintDocument document) => document.Print();

    /// <summary>The tags and setup of the last job that went out.</summary>
    /// <param name="Tags">The tags that were sent, in the order they went.</param>
    /// <param name="Setup">The setup the job actually used.</param>
    public sealed record RetainedLabelJob(
        IReadOnlyList<Model_ReceivingLabelContent> Tags,
        Model_PrintSetup Setup
    );

    /// <summary>
    /// Resolves everything a job needs before anything is sent: the label from the catalogue, the
    /// complete saved setup for its print type, the document, and the pre-print verdict.
    /// </summary>
    private async Task<PreparedJob> PrepareAsync(
        IReadOnlyList<Model_LabelLayout> layouts,
        string labelKey,
        string? printerName,
        string? documentTitle = null,
        bool forceSingleCopy = false,
        bool isBlankLabel = false,
        bool checkPrinter = true
    )
    {
        var label = LabelCatalog.Get(labelKey);
        var printType = PrintTypeCatalog.Get(label.PrintTypeKey);

        var document = new Model_PrintDocument(
            Enum_PrintDocumentKind.Label,
            documentTitle ?? label.LabelName,
            printType.Key,
            Pages: layouts,
            IsBlankLabel: isBlankLabel
        );

        var setup = await _printSettings.GetAsync(label.LabelKey);

        if (!string.IsNullOrWhiteSpace(printerName))
        {
            setup.PrinterName = printerName.Trim();
        }

        if (forceSingleCopy)
        {
            setup.Copies = 1;
        }

        var jobId = Guid.NewGuid().ToString("N");
        var operatorId = _sessionManager.CurrentSession?.User?.EmployeeNumber ?? 0;
        var result = _validator.CreateResult(
            jobId,
            document,
            setup,
            operatorId,
            label.LabelKey,
            label.TemplateRevision
        );

        if (layouts.Count == 0)
        {
            return new PreparedJob(
                document,
                setup,
                result,
                Refuse(result, "There are no queued labels to print.")
            );
        }

        // The printer rules open the driver, which can take a moment on a network printer. Run them
        // on a worker so the surface that asked for the preview stays responsive. The preview path
        // checks the printer in the launcher, where the usable printer is resolved first, so it only
        // needs the document rules here.
        var refusal = await Task.Run(() =>
            checkPrinter
                ? _validator.FindRefusal(jobId, document, setup, operatorId)
                : _validator.FindDocumentRefusal(jobId, document, setup, operatorId)
        );

        if (refusal is not null)
        {
            _jobLogger.Record(refusal);
        }

        return new PreparedJob(document, setup, result, refusal);
    }

    /// <summary>
    /// Builds the job one page per tag. The page is set from the sheet the setup names, so a stale driver
    /// default cannot rotate it, and each page is fitted into what the printer can mark.
    /// </summary>
    private PrintDocument BuildPrintDocument(
        Model_PrintDocument document,
        Model_PrintSetup setup,
        CancellationToken cancellationToken
    )
    {
        var printDocument = new PrintDocument
        {
            DocumentName = document.Title,
            PrintController = new StandardPrintController(),

            // The drawing origin stays at the page's own corner: the label's geometry is measured from
            // there, and OriginAtMargins would move it by the printer's hard margin.
            OriginAtMargins = false,
        };

        printDocument.DefaultPageSettings.Margins = new Margins(0, 0, 0, 0);

        if (!_capabilities.ApplyToJob(printDocument, setup))
        {
            // The validator already refused an unusable setup; reaching here means the printer changed
            // between the check and the job, so nothing should be sent.
            throw new InvalidOperationException(
                $"The printer '{setup.PrinterName}' is not installed on this machine, so the job could not be prepared."
            );
        }

        var pages = document.Pages ?? (IReadOnlyList<Model_LabelLayout>)Array.Empty<Model_LabelLayout>();
        var order = Helper_PrintPagePlan.Expand(pages, null, setup.ResolveCopies());
        var index = 0;

        // The copies are already pages, so the printer's own copy count would double them.
        printDocument.PrinterSettings.Copies = 1;

        // A preview pass and a print pass both start at the first page.
        printDocument.BeginPrint += (_, _) => index = 0;

        // PrintDocument has no token of its own, so the token is tested between pages: that is where a
        // cancelled job stops instead of handing the rest to the spooler.
        printDocument.QueryPageSettings += (_, args) => args.Cancel = cancellationToken.IsCancellationRequested;

        printDocument.PrintPage += (_, args) =>
        {
            if (cancellationToken.IsCancellationRequested)
            {
                args.Cancel = true;
                args.HasMorePages = false;
                return;
            }

            var graphics = args.Graphics;

            if (graphics is null || index >= order.Count)
            {
                args.HasMorePages = false;
                return;
            }

            Helper_LabelPageRenderer.DrawFitted(
                graphics,
                order[index],
                ResolvePrintableArea(args, graphics)
            );

            index++;
            args.HasMorePages = index < order.Count;
        };

        return printDocument;
    }

    /// <summary>
    /// Keeps the setup the job used, so the next run opens on it and the preview's save has a partner
    /// (FR-039).
    /// </summary>
    private async Task RememberSetupAsync(Model_PrintSetup setup)
    {
        var saved = await _printSettings.SaveAsync(Label_ReceivingTemplate.LabelKey, setup);

        if (!saved.IsSuccess)
        {
            // The tags are already sent; a setup that could not be kept is only a warning.
            _logger.LogWarning($"The receiving label print setup was not saved: {saved.ErrorMessage}");
        }
    }

    /// <summary>
    /// Keeps what the operator printed with, so the next run opens on the same printer and tray.
    /// </summary>
    private Model_PrintJobResult MarkSent(Model_PrintJobResult result)
    {
        result.Outcome = Enum_PrintJobOutcome.Sent;
        result.SentAt = DateTimeOffset.UtcNow;
        _jobLogger.Record(result);

        return result;
    }

    private Model_PrintJobResult Cancel(Model_PrintJobResult result)
    {
        result.Outcome = Enum_PrintJobOutcome.Cancelled;
        result.Message = "The job was cancelled before anything was sent.";
        _jobLogger.Record(result);

        return result;
    }

    private Model_PrintJobResult Fail(Model_PrintJobResult result, string reason)
    {
        result.Outcome = Enum_PrintJobOutcome.Failed;
        result.Message = reason;
        _jobLogger.Record(result);

        return result;
    }

    private static Model_PrintJobResult Refuse(Model_PrintJobResult result, string reason)
    {
        result.Outcome = Enum_PrintJobOutcome.Refused;
        result.Message = reason;

        return result;
    }

    /// <summary>
    /// The page area the printer will actually mark, in millimetres. A tag whose frames reach the paper's
    /// edge is otherwise cut off by the driver's unprintable margin, which is what clipped the last
    /// columns of the printed receiving label.
    /// </summary>
    /// <remarks>
    /// The unit detection lives in <see cref="Helper_PrinterGeometry"/> so the print path and the preview
    /// path resolve the same area from the same rules, and so those rules can be exercised without a
    /// printer installed.
    /// </remarks>
    private static RectangleF ResolvePrintableArea(PrintPageEventArgs args, Graphics graphics)
    {
        var previousUnit = graphics.PageUnit;
        graphics.PageUnit = GraphicsUnit.Millimeter;
        var clip = graphics.VisibleClipBounds;
        graphics.PageUnit = previousUnit;

        var area = args.PageSettings.PrintableArea;

        return Helper_PrinterGeometry.ResolvePrintableArea(
            clip,
            args.PageBounds,
            new SizeF(area.Width, area.Height)
        );
    }

    private sealed record PreparedJob(
        Model_PrintDocument Document,
        Model_PrintSetup Setup,
        Model_PrintJobResult Result,
        Model_PrintJobResult? Refusal
    );
}
