using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Printing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using MTM_Receiving_Application.Infrastructure.Configuration;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Helpers.UI;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Services;
using MTM_Receiving_Application.Module_Shared.ViewModels;

namespace MTM_Receiving_Application.Module_Shared.Services;

/// <summary>
/// Opens the one preview and, if the operator prints, sends the same document to the chosen printer.
/// The pages on screen come from the job's own page handler under a <see cref="PreviewPrintController"/>;
/// printing re-runs that document under a <see cref="StandardPrintController"/>, so the page shown and
/// the page printed cannot differ (FR-003, FR-010, FR-012, FR-014, FR-069, FR-078).
/// </summary>
public class Service_SharedPrintPreviewLauncher : IService_SharedPrintPreviewLauncher
{
    private const string LogContext = nameof(Service_SharedPrintPreviewLauncher);

    /// <summary>
    /// The resolution a preview page is drawn at. High enough to read a 2 mm printable character on a
    /// label shown at about two thirds of its printed size, low enough that thirty pages stay affordable.
    /// </summary>
    private const float PreviewDotsPerInch = 150f;

    /// <summary>
    /// The print types with a preview open right now. One surface, one window: a second call for the same
    /// kind of print while the first is still preparing is refused rather than opening a second job.
    /// </summary>
    private static readonly HashSet<string> s_openPreviews = new(StringComparer.Ordinal);

    private readonly IService_SharedPrintSettings _settings;
    private readonly IService_SharedPrinterCapabilities _capabilities;
    private readonly Service_SharedPrintJobValidator _validator;
    private readonly Service_SharedPrintJobLogger _jobLogger;
    private readonly IService_UserSessionManager _sessionManager;
    private readonly IService_LoggingUtility _logger;
    private readonly IService_SharedPrintExcelExporter? _exporter;
    private readonly IOptions<ApplicationSettings>? _applicationSettings;
    private readonly IService_SharedProgressStatus? _progressStatus;
    private readonly IService_Help? _help;

    /// <summary>
    /// Creates the launcher.
    /// </summary>
    /// <param name="settings">The one setup store, read for the print type and written back after a change.</param>
    /// <param name="capabilities">The one owner of printer facts and of applying a setup to a job.</param>
    /// <param name="validator">The pre-print rules for the print type.</param>
    /// <param name="jobLogger">The one job entry every print writes.</param>
    /// <param name="sessionManager">The session, which names the operator.</param>
    /// <param name="logger">The application log.</param>
    /// <param name="exporter">What writes a table job's workbook, when the preview offers it.</param>
    /// <param name="applicationSettings">
    /// The application's own settings, for the version the preview states beside its title.
    /// </param>
    /// <param name="progressStatus">
    /// The shared status window, shown while a job is being sent, or <c>null</c> where one cannot be shown.
    /// </param>
    /// <param name="help">The help service the preview's help button opens the printing topic through.</param>
    public Service_SharedPrintPreviewLauncher(
        IService_SharedPrintSettings settings,
        IService_SharedPrinterCapabilities capabilities,
        Service_SharedPrintJobValidator validator,
        Service_SharedPrintJobLogger jobLogger,
        IService_UserSessionManager sessionManager,
        IService_LoggingUtility logger,
        IService_SharedPrintExcelExporter? exporter = null,
        IOptions<ApplicationSettings>? applicationSettings = null,
        IService_SharedProgressStatus? progressStatus = null,
        IService_Help? help = null
    )
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _capabilities = capabilities ?? throw new ArgumentNullException(nameof(capabilities));
        _validator = validator ?? throw new ArgumentNullException(nameof(validator));
        _jobLogger = jobLogger ?? throw new ArgumentNullException(nameof(jobLogger));
        _sessionManager = sessionManager ?? throw new ArgumentNullException(nameof(sessionManager));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _exporter = exporter;
        _applicationSettings = applicationSettings;
        _progressStatus = progressStatus;
        _help = help;
    }

    /// <inheritdoc />
    public async Task<Model_PrintJobResult> ShowAsync(Model_PrintPreviewRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!TryOpen(request.PrintTypeKey))
        {
            return Refused(
                request,
                "A print preview is already open for this kind of print. Finish or close it first."
            );
        }

        try
        {
            return await ShowCoreAsync(request);
        }
        finally
        {
            Close(request.PrintTypeKey);
        }
    }

    /// <summary>
    /// Shows the pages until the operator dismisses them. A test overrides this so the whole path can be
    /// driven without a window.
    /// </summary>
    /// <param name="viewModel">The preview's view model.</param>
    /// <returns>A task that completes when the window has gone.</returns>
    protected virtual Task ShowWindowAsync(ViewModel_Shared_PrintPreview viewModel)
    {
        var window = new Views.View_Shared_PrintPreviewWindow(viewModel, ShowPrintingHelpAsync);

        // The preview is modal: the window that asked for it takes no input until the operator has read
        // the pages and dismissed them, so a second print cannot start behind the first.
        window.MakeModal(viewModel.OwnerWindowHandle);

        window.Activate();
        CenterOnOwner(window, viewModel);

        // The caller's status window has done its job now the preview is on screen, so it is told without
        // waiting for the operator to finish reading the preview.
        viewModel.WindowShown?.Invoke();

        return viewModel.Completion;
    }

    /// <summary>
    /// Opens the printing help topic inside the preview window, so the operator reads it over the pages
    /// they were about to print rather than behind them.
    /// </summary>
    /// <param name="xamlRoot">The preview window's root, which hosts the help dialog.</param>
    /// <returns>A task that completes when the topic has been shown.</returns>
    private async Task ShowPrintingHelpAsync(Microsoft.UI.Xaml.XamlRoot xamlRoot)
    {
        if (_help is null)
        {
            return;
        }

        await _help.ShowHelpAsync(ViewModel_Shared_PrintControl.PrintingHelpKey, xamlRoot);
    }

    /// <summary>
    /// Puts the window in the middle of the window that asked for it, so the preview does not open
    /// wherever Windows last put a window of that size (FR-015). A caller with no owner window leaves it
    /// to the system, which is what a job started from a dialog does.
    /// </summary>
    /// <param name="window">The preview window, already activated so it has its own size.</param>
    /// <param name="viewModel">The preview, whose request carries the owner's handle.</param>
    private static void CenterOnOwner(
        Views.View_Shared_PrintPreviewWindow window,
        ViewModel_Shared_PrintPreview viewModel
    )
    {
        var owner = viewModel.OwnerWindowHandle;

        if (owner == IntPtr.Zero || !IsWindow(owner))
        {
            return;
        }

        if (!GetWindowRect(owner, out var ownerBounds))
        {
            return;
        }

        var windowHandle = WinRT.Interop.WindowNative.GetWindowHandle(window);

        if (!GetWindowRect(windowHandle, out var ownBounds))
        {
            return;
        }

        var width = ownBounds.Right - ownBounds.Left;
        var height = ownBounds.Bottom - ownBounds.Top;
        var left = ownerBounds.Left + ((ownerBounds.Right - ownerBounds.Left) - width) / 2;
        var top = ownerBounds.Top + ((ownerBounds.Bottom - ownerBounds.Top) - height) / 2;

        SetWindowPos(windowHandle, IntPtr.Zero, left, top, width, height, SetWindowPosNoSize);
    }

    private const uint SetWindowPosNoSize = 0x0001 | 0x0004; // SWP_NOSIZE | SWP_NOZORDER

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
    private static extern bool GetWindowRect(IntPtr window, out NativeRect rectangle);

    [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(
        IntPtr window,
        IntPtr insertAfter,
        int x,
        int y,
        int width,
        int height,
        uint flags
    );

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
    private static extern bool IsWindow(IntPtr window);

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    /// <summary>
    /// Sends one built job. A test overrides this so a probe can inspect the document instead of spending
    /// paper.
    /// </summary>
    /// <param name="document">The job to send.</param>
    protected virtual void SendToSpooler(PrintDocument document) => document.Print();

    /// <summary>
    /// Renders the job's pages through its own page handler under a preview controller, which is what the
    /// window shows.
    /// </summary>
    /// <param name="request">The job.</param>
    /// <param name="setup">The setup the job would use.</param>
    /// <returns>One image per page.</returns>
    internal IReadOnlyList<Image> RenderPreviewPages(
        Model_PrintPreviewRequest request,
        Model_PrintSetup setup,
        Model_PrintOptions? options = null
    )
    {
        if (RenderLabelPagesAsBitmaps(request.Document, setup) is { } labelPages)
        {
            return labelPages;
        }

        using var document = BuildDocument(request.Document, setup, null, options);
        document.PrintController = new PreviewPrintController();
        document.Print();

        var controller = (PreviewPrintController)document.PrintController;

        return controller
            .GetPreviewPageInfo()
            .Select(page => (Image)page.Image)
            .ToList();
    }

    /// <summary>
    /// Draws a label job straight to bitmaps at the printer's own page geometry. Recording a metafile per
    /// page costs about two hundred milliseconds whatever the page holds, so a thirty-label job spends six
    /// seconds there; the same pages drawn on a bitmap take a few milliseconds each and look the same.
    /// </summary>
    /// <param name="document">The job, which must be one page per label.</param>
    /// <param name="setup">The setup the job would use, for the sheet and the copies.</param>
    /// <returns>One image per page, or <c>null</c> when the job is a table or the printer cannot be asked.</returns>
    private IReadOnlyList<Image>? RenderLabelPagesAsBitmaps(
        Model_PrintDocument document,
        Model_PrintSetup setup
    )
    {
        if (document.Blocks is { Count: > 0 } || document.Pages is not { Count: > 0 } pages)
        {
            return null;
        }

        try
        {
            using var probe = BuildDocument(document, setup);
            var settings = probe.DefaultPageSettings;

            // The page settings describe the sheet the job prints on. A driver states its printable area
            // for the media as it sits in the printer, so a landscape page swaps the sides; a device
            // context is not asked, because some drivers answer in the other frame and the label then
            // lands half off the page.
            var printableArea = Helper_PrinterGeometry.ResolvePrintableArea(
                settings.PrintableArea,
                settings.Landscape
            );

            var pageMillimeters = Helper_PrinterGeometry.ToMillimeters(settings.Bounds).Size;

            var plan = Helper_PrintPagePlan.Expand(pages, null, setup.ResolveCopies());
            var images = new List<Image>(plan.Count);

            foreach (var layout in plan)
            {
                images.Add(
                    Module_LabelPrinting.Services.Helper_LabelPageRenderer.RenderFitted(
                        layout,
                        pageMillimeters,
                        printableArea,
                        PreviewDotsPerInch
                    )
                );
            }

            return images;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            _logger.LogError(
                "The labels could not be drawn for the preview, so the job is recorded page by page instead.",
                exception,
                LogContext
            );

            return null;
        }
    }

    private async Task<Model_PrintJobResult> ShowCoreAsync(Model_PrintPreviewRequest request)
    {
        var setup = await _settings.GetForJobAsync(
            request.PrintTypeKey,
            request.Document.PreferLandscape
        );
        var operatorId = OperatorId();
        var jobId = Guid.NewGuid().ToString("N");
        var result = _validator.CreateResult(
            jobId,
            request.Document,
            setup,
            operatorId,
            LabelKeyFor(request),
            null
        );

        var documentRefusal = _validator.FindDocumentRefusal(
            jobId,
            request.Document,
            setup,
            operatorId
        );

        if (documentRefusal is not null)
        {
            _jobLogger.Record(documentRefusal);
            return documentRefusal;
        }

        // The printer is not a reason to keep the window shut: the preview opens, selects whatever
        // printer is usable, says what is wrong and holds Print until it is fixed (FR-006, FR-062).
        // Printer interrogation and page rendering are slow on a network driver, so both run on a
        // worker and the preview opens as soon as the pages are ready.
        Model_PrintJobResult? printerRefusal;
        IReadOnlyList<Image> pages;
        IReadOnlyList<string> installedPrinters = (string[])[];

        try
        {
            request.Progress?.Report(
                new Model_SharedProgressStatus(
                    $"Rendering {request.Document.Pages?.Count ?? 0} page(s)…",
                    "Each page is drawn the way the printer will draw it."
                )
            );

            var prepared = await Task.Run(
                () =>
                {
                    // The printer the setup names may be gone. The pages are still rendered, on
                    // whatever printer the machine does have, so the preview opens on a first run, on
                    // a stale saved setup and on a machine with no printer at all instead of being
                    // refused before the window (FR-006, FR-062).
                    var installed = _capabilities.GetInstalledPrinters();
                    var usablePrinter = ViewModel_Shared_PrintPreview.ResolvePrinter(
                        installed,
                        setup.PrinterName
                    );
                    var renderSetup = setup.Clone();

                    if (
                        !string.Equals(
                            usablePrinter,
                            setup.PrinterName,
                            StringComparison.Ordinal
                        )
                    )
                    {
                        renderSetup.PrinterName = usablePrinter;

                        // The saved driver block belongs to the printer that is gone, so the new one
                        // starts on its own settings rather than on a block it never described.
                        renderSetup.SetDevMode(null);
                    }

                    // The refusal is judged against the printer the window will actually use, so a
                    // stale saved setup is reported on screen and a printer that is still wrong
                    // holds Print instead of stopping here.
                    var refusal = _validator.FindPrinterRefusal(
                        jobId,
                        request.Document,
                        renderSetup,
                        operatorId
                    );

                    return (
                        Refusal: refusal,
                        Pages: RenderPreviewPages(request, renderSetup),
                        Installed: installed
                    );
                },
                request.CancellationToken
            );

            printerRefusal = prepared.Refusal;
            pages = prepared.Pages;
            installedPrinters = prepared.Installed;
        }
        catch (OperationCanceledException)
        {
            return Cancel(result);
        }
        catch (Exception exception)
        {
            _logger.LogError("The print preview could not render the job.", exception, LogContext);
            return Fail(result, $"The pages could not be prepared: {exception.Message}");
        }

        if (pages.Count == 0)
        {
            return Refused(result, "The job produced no pages, so there is nothing to print.");
        }

        var viewModel = new ViewModel_Shared_PrintPreview(
            pages,
            request.Document,
            setup,
            _settings,
            installedPrinters,
            _exporter,
            printerRefusal?.Message,
            request.OwnerWindowHandle,
            _applicationSettings?.Value.Version
        );

        viewModel.Rerender = changed =>
            Task.Run(
                () => RenderPreviewPages(request, changed, viewModel.PrintOptions),
                request.CancellationToken
            );
        viewModel.RerenderToken = request.CancellationToken;
        viewModel.RequestPrintSetup = () =>
            ShowSetupDialogAsync(request.OwnerWindowHandle, setup, request.PrintTypeKey);
        viewModel.WindowShown = request.PreviewWindowShown;

        // The preview sends the job while it is still open, so the operator reads the outcome where the
        // pages are rather than after the window has gone (FR-011).
        viewModel.SendJob = range => SendAsync(request, setup, result, viewModel, range);

        request.Progress?.Report(
            new Model_SharedProgressStatus(
                "Opening the print preview…",
                $"{pages.Count} page(s) are ready to look at."
            )
        );

        try
        {
            await ShowWindowAsync(viewModel);
        }
        catch (OperationCanceledException)
        {
            return Cancel(result);
        }

        // A job that went out is reported as it was logged; a preview dismissed without printing sent
        // nothing.
        return viewModel.LastResult ?? Cancel(result);
    }

    /// <summary>
    /// Sends the job and records its outcome. The same result object is returned to the preview and to the
    /// caller, so the sentence the operator reads and the entry in the log cannot differ.
    /// </summary>
    /// <param name="request">The job.</param>
    /// <param name="setup">The setup it will use.</param>
    /// <param name="result">The result to record into.</param>
    /// <param name="viewModel">The preview, for the range and the shaping choices made in it.</param>
    /// <param name="range">The page range the operator chose.</param>
    /// <returns>The job's result.</returns>
    private async Task<Model_PrintJobResult> SendAsync(
        Model_PrintPreviewRequest request,
        Model_PrintSetup setup,
        Model_PrintJobResult result,
        ViewModel_Shared_PrintPreview viewModel,
        Model_PrintPageRange? range
    )
    {
        // Sending is spooling every page, which can take a moment for a long run. The status window says
        // so rather than leaving the operator to wonder whether the click registered; it opens before
        // anything slow runs and is owned by the preview window, which is the surface the operator is
        // looking at.
        ISharedProgressSession? progress = null;

        if (_progressStatus is not null)
        {
            var owner =
                viewModel.PreviewWindowHandle != IntPtr.Zero
                    ? viewModel.PreviewWindowHandle
                    : request.OwnerWindowHandle;

            progress = await _progressStatus.ShowAsync("Sending to the printer", owner);

            progress.Report(
                new Model_SharedProgressStatus(
                    $"Checking '{setup.PrinterName}'…",
                    "The preview stays open until the printer has the job."
                )
            );
        }

        var operatorId = OperatorId();

        try
        {
            // The printer is checked again here, because the operator may have changed it in the
            // window after the preview opened on a setup that did not apply (FR-062). Both that
            // check, which opens the driver, and the spooling run off the UI thread so the click
            // is answered immediately.
            Model_PrintJobResult? printerRefusal = null;

            await Task.Run(
                () =>
                {
                    printerRefusal = _validator.FindPrinterRefusal(
                        result.JobId,
                        request.Document,
                        setup,
                        operatorId
                    );

                    if (printerRefusal is not null)
                    {
                        return;
                    }

                    progress?.Report(
                        new Model_SharedProgressStatus(
                            $"Spooling the pages to '{setup.PrinterName}'…",
                            "The preview stays open until the printer has the job."
                        )
                    );

                    using var document = BuildDocument(
                        request.Document,
                        setup,
                        range,
                        viewModel.PrintOptions
                    );

                    SendToSpooler(document);
                },
                request.CancellationToken
            );

            if (printerRefusal is not null)
            {
                _jobLogger.Record(printerRefusal);
                return printerRefusal;
            }
        }
        catch (OperationCanceledException)
        {
            return Cancel(result);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                $"The job could not be sent to '{setup.PrinterName}'.",
                exception,
                LogContext
            );

            var failed = Fail(
                result,
                $"The job could not be sent to '{setup.PrinterName}': {exception.Message}"
            );
            _jobLogger.Record(failed);

            return failed;
        }
        finally
        {
            if (progress is not null)
            {
                await progress.DisposeAsync();
            }
        }

        result.Outcome = Enum_PrintJobOutcome.Sent;
        result.SentAt = DateTimeOffset.UtcNow;
        _jobLogger.Record(result);

        return result;
    }

    /// <summary>
    /// Builds the job: one page per page of a label document, or one page per laid-out page of a table
    /// document. The drawing origin stays at the page's own corner and the sheet comes from the setup, so
    /// the preview and the print ask the printer the same question (FR-078).
    /// </summary>
    private PrintDocument BuildDocument(
        Model_PrintDocument document,
        Model_PrintSetup setup,
        Model_PrintPageRange? range = null,
        Model_PrintOptions? options = null
    )
    {
        var printDocument = new PrintDocument
        {
            DocumentName = document.Title,
            PrintController = new StandardPrintController(),
            OriginAtMargins = false,
        };

        printDocument.DefaultPageSettings.Margins = new Margins(0, 0, 0, 0);

        if (!_capabilities.ApplyToJob(printDocument, setup))
        {
            throw new InvalidOperationException(
                $"The printer '{setup.PrinterName}' is not installed on this machine, so the job could not be prepared."
            );
        }

        var labelPages =
            document.Pages ?? (Module_LabelPrinting.Models.Model_LabelLayout[])[];
        var flowsBlocks = labelPages.Count == 0 && (document.Blocks?.Count ?? 0) > 0;

        var order = Helper_PrintPagePlan.Expand(
            labelPages,
            range,
            flowsBlocks ? 1 : setup.ResolveCopies()
        );

        var pageOrder = new List<int>(order.Count);
        var indexed = order;
        var index = 0;
        Model_PrintTablePlan? plan = null;

        // The copies are already pages, so the printer's own copy count would double them.
        printDocument.PrinterSettings.Copies = 1;

        printDocument.BeginPrint += (_, _) =>
        {
            index = 0;
            plan = null;
        };

        printDocument.PrintPage += (_, args) =>
        {
            var graphics = args.Graphics;

            if (graphics is null)
            {
                args.HasMorePages = false;
                return;
            }

            var area = ResolvePrintableArea(args, graphics);

            if (flowsBlocks)
            {
                if (plan is null)
                {
                    plan = Helper_SharedPrintTablePageRenderer.BuildPlan(
                        document,
                        options ?? new Model_PrintOptions(),
                        area
                    );

                    pageOrder.AddRange(
                        SelectPlanPages(plan.Count, range, setup.ResolveCopies())
                    );
                }

                if (index >= pageOrder.Count)
                {
                    args.HasMorePages = false;
                    return;
                }

                Helper_SharedPrintTablePageRenderer.Draw(graphics, plan, pageOrder[index]);

                index++;
                args.HasMorePages = index < pageOrder.Count;
                return;
            }

            if (index >= indexed.Count)
            {
                args.HasMorePages = false;
                return;
            }

            Module_LabelPrinting.Services.Helper_LabelPageRenderer.DrawFitted(
                graphics,
                indexed[index],
                area
            );

            index++;
            args.HasMorePages = index < indexed.Count;
        };

        return printDocument;
    }

    /// <summary>
    /// The laid-out pages a job makes: the chosen span, then each page as many times as the setup asks,
    /// in order (FR-024, FR-025, FR-009).
    /// </summary>
    private static List<int> SelectPlanPages(
        int pageCount,
        Model_PrintPageRange? range,
        int copies
    )
    {
        var perCopy = Math.Clamp(copies, 1, Model_PrintSetup.MaximumCopies);
        var chosen = new List<int>(pageCount * perCopy);

        for (var page = 0; page < pageCount; page++)
        {
            if (range is not null && !range.Includes(page + 1, pageCount))
            {
                continue;
            }

            for (var copy = 0; copy < perCopy; copy++)
            {
                chosen.Add(page);
            }
        }

        return chosen;
    }

    /// <summary>
    /// The page area the printer will actually mark, in millimetres. The printer Graphics reports its clip
    /// in hundredths of an inch on most drivers and in millimetres on some, so it is told apart against the
    /// page size and converted exactly once by <see cref="Helper_PrinterGeometry"/>.
    /// </summary>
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

    private int OperatorId() => _sessionManager.CurrentSession?.User?.EmployeeNumber ?? 0;

    /// <summary>
    /// The printer's own setup dialog, offered beside the ordinary path for the settings the preview
    /// does not carry: tray, media, duplex and quality (FR-010, FR-013).
    /// </summary>
    /// <param name="ownerHandle">The window the dialog belongs to.</param>
    /// <param name="setup">The setup the dialog opens on, updated in place when the operator accepts.</param>
    /// <param name="printTypeKey">The print type whose saved setup is updated.</param>
    /// <returns><c>true</c> when the setup changed.</returns>
    private async Task<bool> ShowSetupDialogAsync(
        IntPtr ownerHandle,
        Model_PrintSetup setup,
        string printTypeKey
    )
    {
        var choice = Helper_PrintDialog.Show(ownerHandle, setup);

        if (choice is null)
        {
            return false;
        }

        var printerChanged = !string.Equals(
            setup.PrinterName,
            choice.PrinterName,
            StringComparison.OrdinalIgnoreCase
        );

        setup.PrinterName = choice.PrinterName;
        setup.SetDevMode(choice.DevMode);
        setup.Copies = Math.Clamp(choice.Copies, 1, Model_PrintSetup.MaximumCopies);
        setup.Landscape = choice.Landscape;

        if (!string.IsNullOrWhiteSpace(choice.PaperName))
        {
            setup.PaperName = choice.PaperName;
        }

        if (!string.IsNullOrWhiteSpace(choice.PaperSourceName))
        {
            setup.PaperSourceName = choice.PaperSourceName;
        }

        if (printerChanged)
        {
            setup.PaperTypeName = string.Empty;
            setup.PaperTypeRawKind = 0;
        }

        var mediaType = Helper_PrinterDevMode.ReadMediaType(choice.DevMode);

        if (mediaType is > 0)
        {
            var offered =
                _capabilities.GetCapabilities(choice.PrinterName).PaperTypes
                ?? (Model_PrinterPaperType[])[];
            var match = offered.FirstOrDefault(type => type.RawKind == mediaType.Value);

            setup.PaperTypeName = match?.Name ?? string.Empty;
            setup.PaperTypeRawKind = mediaType.Value;
        }

        setup.SavedAt = DateTimeOffset.UtcNow;

        try
        {
            var saved = await _settings.SaveAsync(printTypeKey, setup);

            if (saved.Success is false)
            {
                _logger.LogWarning(
                    $"The print setup changed in the printer dialog could not be saved: {saved.ErrorMessage}",
                    LogContext
                );
            }
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                $"The print setup changed in the printer dialog could not be saved: {exception.Message}",
                LogContext
            );
        }

        return true;
    }

    private static string LabelKeyFor(Model_PrintPreviewRequest request) =>
        request.Document.Pages is { Count: > 0 } ? request.Document.Title : string.Empty;

    private static bool TryOpen(string printTypeKey)
    {
        lock (s_openPreviews)
        {
            return s_openPreviews.Add(printTypeKey ?? string.Empty);
        }
    }

    private static void Close(string printTypeKey)
    {
        lock (s_openPreviews)
        {
            s_openPreviews.Remove(printTypeKey ?? string.Empty);
        }
    }

    private static Model_PrintJobResult Refused(Model_PrintPreviewRequest request, string reason) =>
        Refused(
            new Model_PrintJobResult
            {
                JobId = Guid.NewGuid().ToString("N"),
                PrintTypeKey = request.PrintTypeKey,
            },
            reason
        );

    private static Model_PrintJobResult Refused(Model_PrintJobResult result, string reason)
    {
        result.Outcome = Enum_PrintJobOutcome.Refused;
        result.Message = reason;

        return result;
    }

    private static Model_PrintJobResult Cancel(Model_PrintJobResult result)
    {
        result.Outcome = Enum_PrintJobOutcome.Cancelled;
        result.Message = "The preview was closed without printing.";
        result.SentAt = null;

        return result;
    }

    private static Model_PrintJobResult Fail(Model_PrintJobResult result, string reason)
    {
        result.Outcome = Enum_PrintJobOutcome.Failed;
        result.Message = reason;

        return result;
    }
}
