using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Printing;
using System.Linq;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_LabelPrinting.Contracts;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.Receiving;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_LabelPrinting.Services;

/// <summary>
/// Sends labels to a printer from the application's own layout instead of through LABELVIEW.
/// </summary>
public class Service_LabelPrinting : IService_LabelPrinting
{
    private const string LogContext = nameof(Service_LabelPrinting);

    /// <summary>The sheet edge length the receiving label is laid out for, in inches.</summary>
    private const float SheetShortEdgeInches = 8.5f;

    /// <summary>The sheet's long edge, in inches; the label prints landscape.</summary>
    private const float SheetLongEdgeInches = 11f;

    private readonly IService_LoggingUtility _logger;
    private readonly IService_LabelPrintSettings _printSettings;

    /// <summary>
    /// Creates the printing service.
    /// </summary>
    /// <param name="logger">The application log.</param>
    /// <param name="printSettings">The per-operator, per-label print setup.</param>
    public Service_LabelPrinting(
        IService_LoggingUtility logger,
        IService_LabelPrintSettings printSettings
    )
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _printSettings = printSettings ?? throw new ArgumentNullException(nameof(printSettings));
    }

    /// <inheritdoc />
    public async Task<Model_LabelPrintResult> PreviewReceivingLabelsAsync(
        IReadOnlyList<Model_ReceivingLabelContent> tags,
        IntPtr ownerHandle
    )
    {
        var refusal = Validate(tags);
        if (refusal is not null)
        {
            return Model_LabelPrintResult.Failed(refusal);
        }

        var setup = await _printSettings.GetAsync(Label_ReceivingTemplate.LabelKey);

        if (string.IsNullOrWhiteSpace(setup.PrinterName))
        {
            var fallback = ResolvePrinterName(null);

            if (fallback is null)
            {
                return Model_LabelPrintResult.Failed(
                    "No printer is available. Install a printer or choose one in printer settings."
                );
            }

            setup.PrinterName = fallback;
        }

        try
        {
            var layouts = tags.Select(tag => Label_ReceivingTemplate.Create(tag)).ToList();

            using var document = CreateDocument(layouts, setup);
            var outcome = Helper_PrintPreview.Show(ownerHandle, document, setup);

            if (outcome.Error is not null)
            {
                return Model_LabelPrintResult.Failed(outcome.Error);
            }

            if (!outcome.WasPrinted)
            {
                return Model_LabelPrintResult.Cancelled();
            }

            if (outcome.Choice is not null)
            {
                await RememberChoiceAsync(setup, outcome.Choice);
            }

            _logger.LogInfo(
                $"Printed {layouts.Count} receiving label(s) on '{setup.PrinterName}' without LABELVIEW.",
                LogContext
            );

            return Model_LabelPrintResult.Printed(layouts.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                $"The receiving labels could not be printed on '{setup.PrinterName}'.",
                ex,
                LogContext
            );

            return Model_LabelPrintResult.Failed(
                $"The labels could not be printed on '{setup.PrinterName}': {ex.Message}"
            );
        }
    }

    /// <inheritdoc />
    public Task<Model_Dao_Result> PrintReceivingLabelsAsync(
        IReadOnlyList<Model_ReceivingLabelContent> tags,
        string? printerName = null
    )
    {
        var refusal = Validate(tags);
        if (refusal is not null)
        {
            return Task.FromResult(Model_Dao_Result_Factory.Failure(refusal));
        }

        var printer = ResolvePrinterName(printerName);
        if (printer is null)
        {
            return Task.FromResult(
                Model_Dao_Result_Factory.Failure(
                    "No printer is available. Install a printer or choose one in printer settings."
                )
            );
        }

        try
        {
            var layouts = tags.Select(tag => Label_ReceivingTemplate.Create(tag)).ToList();
            var setup = new Model_PrintSetup { PrinterName = printer };

            using var document = CreateDocument(layouts, setup);
            document.Print();

            _logger.LogInfo(
                $"Printed {layouts.Count} receiving label(s) on '{printer}' without LABELVIEW.",
                LogContext
            );

            return Task.FromResult(Model_Dao_Result_Factory.Success(layouts.Count));
        }
        catch (Exception ex)
        {
            _logger.LogError(
                $"The receiving labels could not be printed on '{printer}'.",
                ex,
                LogContext
            );

            return Task.FromResult(
                Model_Dao_Result_Factory.Failure(
                    $"The labels could not be printed on '{printer}': {ex.Message}",
                    ex
                )
            );
        }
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
    public IReadOnlyList<string> GetInstalledPrinters()
    {
        var printers = new List<string>();

        foreach (string printer in PrinterSettings.InstalledPrinters)
        {
            printers.Add(printer);
        }

        return printers;
    }

    /// <summary>
    /// The reasons a run cannot start, checked before any window opens.
    /// </summary>
    private static string? Validate(IReadOnlyList<Model_ReceivingLabelContent> tags)
    {
        if (tags is null || tags.Count == 0)
        {
            return "There are no queued labels to print.";
        }

        var missingPart = tags.FirstOrDefault(tag => string.IsNullOrWhiteSpace(tag.PartId));

        return missingPart is null
            ? null
            : "A queued label has no part number, so the tag would print blank. Correct the row and print again.";
    }

    /// <summary>
    /// Keeps what the operator printed with, so the next run opens on the same printer and tray.
    /// </summary>
    private async Task RememberChoiceAsync(Model_PrintSetup setup, Model_PrintDialogChoice choice)
    {
        setup.PrinterName = choice.PrinterName;
        setup.SetDevMode(choice.DevMode);
        setup.Copies = choice.Copies;
        setup.Landscape = choice.Landscape;

        if (!string.IsNullOrWhiteSpace(choice.PaperName))
        {
            setup.PaperName = choice.PaperName;
        }

        if (!string.IsNullOrWhiteSpace(choice.PaperSourceName))
        {
            setup.PaperSourceName = choice.PaperSourceName;
        }

        var saved = await _printSettings.SaveAsync(Label_ReceivingTemplate.LabelKey, setup);

        if (!saved.IsSuccess)
        {
            // The tags are already printed; a setup that could not be kept is only a warning.
            _logger.LogWarning($"The receiving label print setup was not saved: {saved.ErrorMessage}");
        }
    }

    /// <summary>
    /// Builds the job one page per tag. The page is set from the sheet the label is laid out for, so a
    /// stale driver default cannot rotate it, and each page is fitted into what the printer can mark.
    /// </summary>
    private static PrintDocument CreateDocument(
        IReadOnlyList<Model_LabelLayout> layouts,
        Model_PrintSetup setup
    )
    {
        var document = new PrintDocument();
        document.PrinterSettings.PrinterName = setup.PrinterName;
        document.DocumentName = Label_ReceivingTemplate.LabelName;
        document.PrintController = new StandardPrintController();

        // This output's own driver settings — tray, media, duplex, quality — for this job only.
        Helper_PrinterDevMode.TryApply(document.PrinterSettings, setup.GetDevMode());
        document.PrinterSettings.Copies = (short)setup.ResolveCopies();

        // The drawing origin stays at the page's own corner: the label's geometry is measured from
        // there, and OriginAtMargins would move it by the printer's hard margin.
        document.OriginAtMargins = false;
        document.DefaultPageSettings.Margins = new Margins(0, 0, 0, 0);
        ApplySheet(document, setup);

        var index = 0;

        // A preview pass and a print pass both start at the first page.
        document.BeginPrint += (_, _) => index = 0;

        document.PrintPage += (_, args) =>
        {
            var graphics = args.Graphics;
            if (graphics is null)
            {
                args.HasMorePages = false;
                return;
            }

            Helper_LabelPageRenderer.DrawFitted(
                graphics,
                layouts[index],
                ResolvePrintableArea(args, graphics)
            );

            index++;
            args.HasMorePages = index < layouts.Count;
        };

        return document;
    }

    /// <summary>
    /// The page area the printer will actually mark, in millimetres. A tag whose frames reach the paper's
    /// edge is otherwise cut off by the driver's unprintable margin, which is what clipped the last
    /// columns of the printed receiving label.
    /// </summary>
    private static RectangleF ResolvePrintableArea(PrintPageEventArgs args, Graphics graphics)
    {
        var previousUnit = graphics.PageUnit;
        graphics.PageUnit = GraphicsUnit.Millimeter;
        var clip = graphics.VisibleClipBounds;
        graphics.PageUnit = previousUnit;

        if (IsUsable(clip))
        {
            return clip;
        }

        var area = args.PageSettings.PrintableArea;

        return new RectangleF(0f, 0f, area.Width / 100f * 25.4f, area.Height / 100f * 25.4f);
    }

    private static bool IsUsable(RectangleF area) =>
        area.Width > 1f
        && area.Height > 1f
        && !float.IsNaN(area.Width)
        && !float.IsNaN(area.Height)
        && !float.IsInfinity(area.Width)
        && !float.IsInfinity(area.Height);

    /// <summary>
    /// Sets the sheet the label is laid out for. When the operator has already chosen the media in the
    /// print dialog, that choice is in the driver block and is left alone — only a job with no saved
    /// driver settings falls back to the label's own 11 x 8.5 landscape sheet.
    /// </summary>
    private static void ApplySheet(PrintDocument document, Model_PrintSetup setup)
    {
        if (setup.GetDevMode() is not null)
        {
            return;
        }

        var page = setup.ResolvePageSize();
        var shortEdge = (int)
            Math.Round(Math.Min(page.Width, page.Height) * 100f, MidpointRounding.AwayFromZero);
        var longEdge = (int)
            Math.Round(Math.Max(page.Width, page.Height) * 100f, MidpointRounding.AwayFromZero);

        shortEdge = shortEdge > 0 ? shortEdge : (int)(SheetShortEdgeInches * 100f);
        longEdge = longEdge > 0 ? longEdge : (int)(SheetLongEdgeInches * 100f);

        PaperSize? driverPaper = null;

        foreach (PaperSize candidate in document.PrinterSettings.PaperSizes)
        {
            if (
                (candidate.Width == shortEdge && candidate.Height == longEdge)
                || (candidate.Width == longEdge && candidate.Height == shortEdge)
            )
            {
                driverPaper = candidate;
                break;
            }
        }

        document.DefaultPageSettings.Landscape = setup.Landscape;
        document.DefaultPageSettings.PaperSize =
            driverPaper ?? new PaperSize("Receiving label (11 x 8.5)", shortEdge, longEdge);

        // Setting the paper can put the orientation back, so the rotation is set again afterwards.
        document.DefaultPageSettings.Landscape = setup.Landscape;
    }

    /// <summary>
    /// The printer to send to: the caller's choice when it is a printer that exists, otherwise the
    /// machine's default.
    /// </summary>
    private string? ResolvePrinterName(string? printerName)
    {
        if (!string.IsNullOrWhiteSpace(printerName))
        {
            return printerName.Trim();
        }

        try
        {
            using var probe = new PrintDocument();
            var defaultPrinter = probe.PrinterSettings.PrinterName;

            return string.IsNullOrWhiteSpace(defaultPrinter) ? null : defaultPrinter;
        }
        catch (InvalidPrinterException)
        {
            return null;
        }
    }
}
