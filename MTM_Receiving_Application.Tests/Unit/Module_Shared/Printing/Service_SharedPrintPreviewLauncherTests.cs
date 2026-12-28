using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Printing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Systems;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.Receiving;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Services;
using MTM_Receiving_Application.Module_Shared.Settings;
using MTM_Receiving_Application.Module_Shared.ViewModels;
using MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.Labels.Fixtures;
using MTM_Receiving_Application.Tests.Unit.Module_Shared.Helpers;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.Printing;

/// <summary>
/// The launcher shows the pages the job's own document produced under a preview controller and prints
/// that same document under a standard controller, so the page on screen is the page the printer gets
/// (FR-003, FR-010, FR-070, FR-078).
/// </summary>
public sealed class Service_SharedPrintPreviewLauncherTests
{
    private const string ReferenceFileName = "LabelReceiving.Reference.png";

    [SkippableFact]
    public async Task ShowAsync_ShouldShowTheJobsOwnPages_WhenTheJobIsPreviewed()
    {
        var launcher = CreateProbe(printPressed: false);
        Skip.If(launcher is null, NoPrinterReason);

        var result = await launcher!.ShowAsync(Request());

        result.Outcome.Should().Be(Enum_PrintJobOutcome.Cancelled);
        launcher.Seen.Should().NotBeNull();
        launcher.Seen!.Pages.Should().ContainSingle();
        launcher
            .Seen.Pages[0]
            .Should()
            .BeAssignableTo<Bitmap>("a label page is drawn on the sheet rather than recorded as a metafile");
        launcher.Seen.Pages[0].Width.Should().BeGreaterThan(0);
        launcher.Seen.Pages[0].Height.Should().BeGreaterThan(0);
    }

    [SkippableFact]
    public async Task ShowAsync_ShouldSpoolTheSameDocument_WhenTheOperatorPrints()
    {
        var launcher = CreateProbe(printPressed: true);
        Skip.If(launcher is null, NoPrinterReason);

        var result = await launcher!.ShowAsync(Request());

        result.Outcome.Should().Be(Enum_PrintJobOutcome.Sent);
        result.SentAt.Should().NotBeNull();
        launcher.WasSpooled.Should().BeTrue();
        launcher.SpooledDocumentName.Should().Be("Receiving labels");
    }

    [SkippableFact]
    public async Task ShowAsync_ShouldOpenThePreview_WhenTheSavedPrinterIsNotOnTheMachine()
    {
        var launcher = CreateProbe(printPressed: false, savedPrinter: "TEST-No Such Printer");
        Skip.If(launcher is null, NoPrinterReason);

        var result = await launcher!.ShowAsync(Request());

        launcher
            .Seen.Should()
            .NotBeNull("the window opens so the operator can choose another printer (FR-006, FR-062)");
        launcher
            .Seen!.PrinterNames.Should()
            .NotContain("TEST-No Such Printer", "the missing printer is not offered");
        launcher.Seen.SelectedPrinter.Should().NotBe("TEST-No Such Printer");
        launcher.Seen.CanPrint.Should().BeTrue("the usable printer it opened on can take the job");
        result.Outcome.Should().Be(Enum_PrintJobOutcome.Cancelled);
    }

    [SkippableFact]
    public async Task ShowAsync_ShouldOpenThePreviewOnDefaultSetting_WhenTheSavedFavoriteIsGone()
    {
        var launcher = CreateProbe(
            printPressed: false,
            savedFavorite: "TEST-No Such Favorite"
        );
        Skip.If(launcher is null, NoPrinterReason);

        var result = await launcher!.ShowAsync(Request());

        launcher.Seen.Should().NotBeNull("the preview opens so another Favorite Setting can be chosen");
        launcher
            .Seen!.SelectedFavoriteSetting.Should()
            .Be(Model_PrinterFavoriteSetting.DefaultSettingName);
        launcher.Seen.CanPrint.Should().BeTrue();
        result.Outcome.Should().Be(Enum_PrintJobOutcome.Cancelled);
    }

    [SkippableFact]
    public async Task ShowAsync_ShouldOpenNothing_WhenTheJobIsCancelledBeforeItIsRendered()
    {
        var launcher = CreateProbe(printPressed: true);
        Skip.If(launcher is null, NoPrinterReason);

        using var source = new System.Threading.CancellationTokenSource();
        source.Cancel();

        var result = await launcher!.ShowAsync(Request() with { CancellationToken = source.Token });

        result.Outcome.Should().Be(Enum_PrintJobOutcome.Cancelled);
        launcher
            .Seen.Should()
            .BeNull("a job abandoned before its pages were rendered never opens a window (FR-069)");
        launcher.WasSpooled.Should().BeFalse();
    }

    [SkippableFact]
    public async Task ShowAsync_ShouldSendNothing_WhenThePreviewIsClosed()
    {
        var launcher = CreateProbe(printPressed: false);
        Skip.If(launcher is null, NoPrinterReason);

        var result = await launcher!.ShowAsync(Request());

        result.Outcome.Should().Be(Enum_PrintJobOutcome.Cancelled);
        launcher.WasSpooled.Should().BeFalse();
    }

    [SkippableFact]
    public async Task ShowAsync_ShouldRefuseASecondCall_WhenOnePreviewIsStillOpen()
    {
        var launcher = CreateProbe(printPressed: false);
        Skip.If(launcher is null, NoPrinterReason);

        launcher!.HoldOpen = true;

        var first = launcher.ShowAsync(Request());
        var second = await launcher.ShowAsync(Request());

        second.Outcome.Should().Be(Enum_PrintJobOutcome.Refused);
        second.Message.Should().Contain("already open");

        launcher.Release.TrySetResult();
        await first;
    }

    [SkippableFact]
    public async Task ShowAsync_ShouldShowTheReferenceLayout_WhenAReceivingTagIsPreviewed()
    {
        var launcher = CreateProbe(printPressed: false);
        Skip.If(launcher is null, NoPrinterReason);

        var (printableWidth, printableHeight) = PrintableAreaMillimeters();

        // The reference is the tag drawn on an 8.5 x 11 sheet. A driver set to another medium reports an
        // area no 8.5 x 11 sheet has, so the comparison would measure the machine instead of the layout.
        Skip.If(
            !PrinterMedia.IsSupported(printableWidth, printableHeight),
            $"The installed printer reports a {printableWidth:0.#} x {printableHeight:0.#} mm printable area. "
                + "This comparison needs one of the media the app prints on: 8.5 x 11, a 6 x 4 thermal label, "
                + "or 8.5 x 11 thick label stock."
        );

        await launcher!.ShowAsync(Request());

        using var preview = Rasterise(launcher.Seen!.Pages[0]);
        using var reference = Image.FromFile(ReferencePath());

        var previewInk = InkBox(preview);
        var referenceInk = InkBox(reference);

        /*
         * Tolerance. The reference is the receiving tag drawn into the whole sheet; the job draws the
         * same layout fitted into the printer's printable area, centred there, and the printer places
         * that area on the sheet at its hard margin. The raster puts the page back where the driver
         * puts it, so what is left is one uniform scale of at most 1 on an unchanged layout.
         *
         *   aspect ratio  within 2%      - a different layout, or the narrow column where the wide one
         *                                  belongs, changes the shape rather than the size
         *   ink centre    within 2.5 mm  - catches a shifted origin or a rotated page
         *   ink size      85% .. 100.5%  - catches a double unit conversion (about 25%) or a lost
         *                                  element, and allows the printable-area shrink
         *   ink on paper  none outside   - the tag must land on the sheet, not off its edge
         */
        var previewAspect = previewInk.Width / previewInk.Height;
        var referenceAspect = referenceInk.Width / referenceInk.Height;

        previewAspect.Should().BeApproximately(referenceAspect, 0.02f);

        (previewInk.Left + (previewInk.Width / 2f)).Should().BeApproximately(
            referenceInk.Left + (referenceInk.Width / 2f),
            2.5f
        );
        (previewInk.Top + (previewInk.Height / 2f)).Should().BeApproximately(
            referenceInk.Top + (referenceInk.Height / 2f),
            2.5f
        );

        previewInk.Width.Should().BeInRange(referenceInk.Width * 0.85f, referenceInk.Width * 1.005f);
        previewInk.Height.Should().BeInRange(referenceInk.Height * 0.85f, referenceInk.Height * 1.005f);

        previewInk.Left.Should().BeGreaterThanOrEqualTo(-0.5f);
        previewInk.Top.Should().BeGreaterThanOrEqualTo(-0.5f);
        previewInk.Right.Should().BeLessThanOrEqualTo(279.4f + 0.5f);
        previewInk.Bottom.Should().BeLessThanOrEqualTo(215.9f + 0.5f);
    }

    [SkippableFact]
    public async Task ShowAsync_ShouldRenderAndSpoolReferenceBookPages_WhenTheBookIsPreviewedAndPrinted()
    {
        var launcher = CreateProbe(printPressed: true);
        Skip.If(launcher is null, NoPrinterReason);

        var book = new Model_PrintReferenceBook(
            "Non-Inventoried Reference Book",
            "December 28, 2026",
            "TEST-Operator",
            true,
            true,
            Logo: null,
            FallbackPhoto: null,
            (Model_PrintReferenceSection[])[
                new(
                    "Pallets",
                    (Model_PrintReferenceCard[])[
                        new("TEST-PLT-001", "DOCK-B02", "Pieces", [], null, false),
                        new("TEST-PLT-002", "DOCK-B05", "Pieces", [], null, false),
                    ]
                ),
                new(
                    "Totes",
                    (Model_PrintReferenceCard[])[
                        new("TEST-TOTE-001", "RECV-C03", "Pieces", [], null, false),
                    ]
                ),
            ]
        );
        var document = new Model_PrintDocument(
            Enum_PrintDocumentKind.Table,
            book.Title,
            "normal-print-paper",
            Blocks: (Model_PrintBlock[])[new Model_PrintBlock(Enum_PrintBlockKind.ReferenceBook, ReferenceBook: book)]
        );

        var result = await launcher!.ShowAsync(
            new Model_PrintPreviewRequest(document, document.PrintTypeKey, IntPtr.Zero)
        );

        result.Outcome.Should().Be(Enum_PrintJobOutcome.Sent);
        launcher.Seen.Should().NotBeNull();
        launcher.Seen!.Pages.Should().NotBeEmpty();
        launcher.Seen.Pages.Should().OnlyContain(page => page.Width > 0 && page.Height > 0);
        launcher.Seen.Table.Should().BeNull("the fixed reference book has no generic table shaping");
        launcher.Seen.PageCount.Should().Be(launcher.Seen.Pages.Count);
        launcher.WasSpooled.Should().BeTrue();
    }

    private const string NoPrinterReason = "No installed printer is available to preview against.";

    /// <summary>
    /// The area the driver says it can mark on the default page, in millimetres, so a probe can tell
    /// whether this machine is configured for a medium the application prints on.
    /// </summary>
    private static (float WidthMillimeters, float HeightMillimeters) PrintableAreaMillimeters()
    {
        var printerName = DefaultPrinterName()!;

        using var document = new PrintDocument();

        document.PrinterSettings.PrinterName = printerName;
        document.DefaultPageSettings.Landscape = true;

        var area = document.DefaultPageSettings.PrintableArea;

        return (area.Width * 25.4f / 100f, area.Height * 25.4f / 100f);
    }

    private static ProbeLauncher? CreateProbe(
        bool printPressed,
        string? savedPrinter = null,
        string? savedFavorite = null
    )
    {
        var printerName = savedPrinter ?? DefaultPrinterName();

        if (printerName is null)
        {
            return null;
        }

        var logger = new Mock<IService_LoggingUtility>();
        var capabilities = new Service_SharedPrinterCapabilities();
        var favoriteName =
            savedFavorite
            ?? capabilities
                .GetFavoriteSettings(printerName)
                .FirstOrDefault(item => !item.IsDefault)
                ?.Name
            ?? Model_PrinterFavoriteSetting.DefaultSettingName;

        var settings = new Mock<IService_SharedPrintSettings>();
        settings
            .Setup(store => store.GetAsync(It.IsAny<string>()))
            .ReturnsAsync(
                new Model_PrintSetup
                {
                    PrinterName = printerName,
                    FavoriteSettingName = favoriteName,
                    Copies = 1,
                }
            );
        settings
            .Setup(store => store.SaveAsync(It.IsAny<string>(), It.IsAny<Model_PrintSetup>()))
            .ReturnsAsync(Model_Dao_Result_Factory.Success());

        var session = new Mock<IService_UserSessionManager>();
        session
            .SetupGet(manager => manager.CurrentSession)
            .Returns(new Model_UserSession { User = new Model_User { EmployeeNumber = 6229 } });

        return new ProbeLauncher(
            settings.Object,
            capabilities,
            new Service_SharedPrintJobValidator(capabilities, logger.Object),
            new Service_SharedPrintJobLogger(logger.Object),
            session.Object,
            logger.Object
        )
        {
            PrintPressed = printPressed,
        };
    }

    private static Model_PrintPreviewRequest Request()
    {
        var layout = Label_ReceivingTemplate.Create(
            ReceivingSample.Tag(),
            ReceivingSample.MissingLogoPath
        );

        var document = new Model_PrintDocument(
            Enum_PrintDocumentKind.Label,
            "Receiving labels",
            PrintTypeCatalog.NormalLabelsKey,
            Pages: (MTM_Receiving_Application.Module_LabelPrinting.Models.Model_LabelLayout[])[layout]
        );

        return new Model_PrintPreviewRequest(document, document.PrintTypeKey, IntPtr.Zero);
    }

    private static string? DefaultPrinterName()
    {
        using var probe = new PrintDocument();

        try
        {
            var name = probe.PrinterSettings.PrinterName;

            return string.IsNullOrWhiteSpace(name) || !probe.PrinterSettings.IsValid ? null : name;
        }
        catch (InvalidPrinterException)
        {
            return null;
        }
    }

    /// <summary>
    /// Rasterises a preview page at the reference's 300 dpi. A preview page is the whole sheet now, drawn
    /// at its own size, so it goes on the canvas at the sheet's corner rather than at a hard margin.
    /// </summary>
    private static Bitmap Rasterise(Image page)
    {
        const float dpi = 300f;

        var width = (int)Math.Round(279.4f / 25.4f * dpi);
        var height = (int)Math.Round(215.9f / 25.4f * dpi);

        var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        bitmap.SetResolution(dpi, dpi);

        var scale = page.HorizontalResolution > 0 ? dpi / page.HorizontalResolution : 1f;

        using var graphics = Graphics.FromImage(bitmap);
        graphics.Clear(Color.White);
        graphics.DrawImage(
            page,
            new RectangleF(0f, 0f, page.Width * scale, page.Height * scale),
            new RectangleF(0f, 0f, page.Width, page.Height),
            GraphicsUnit.Pixel
        );

        return bitmap;
    }

    /// <summary>The box the page's ink occupies, in millimetres from the page's corner.</summary>
    private static RectangleF InkBox(Image page)
    {
        const float dpi = 300f;

        using var bitmap = new Bitmap(page);
        var width = bitmap.Width;
        var height = bitmap.Height;

        var data = bitmap.LockBits(
            new Rectangle(0, 0, width, height),
            ImageLockMode.ReadOnly,
            PixelFormat.Format32bppArgb
        );

        var bytes = new byte[Math.Abs(data.Stride) * height];
        var stride = data.Stride;

        try
        {
            Marshal.Copy(data.Scan0, bytes, 0, bytes.Length);
        }
        finally
        {
            bitmap.UnlockBits(data);
        }

        var minX = int.MaxValue;
        var minY = int.MaxValue;
        var maxX = -1;
        var maxY = -1;

        for (var y = 0; y < height; y++)
        {
            var row = y * stride;

            for (var x = 0; x < width; x++)
            {
                var pixel = row + (x * 4);

                if (bytes[pixel] < 200 || bytes[pixel + 1] < 200 || bytes[pixel + 2] < 200)
                {
                    if (x < minX) minX = x;
                    if (y < minY) minY = y;
                    if (x > maxX) maxX = x;
                    if (y > maxY) maxY = y;
                }
            }
        }

        if (maxX < 0)
        {
            return RectangleF.Empty;
        }

        var perPixel = 25.4f / dpi;

        return new RectangleF(
            minX * perPixel,
            minY * perPixel,
            (maxX + 1 - minX) * perPixel,
            (maxY + 1 - minY) * perPixel
        );
    }

    private static string ReferencePath()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            var candidate = Path.Combine(
                directory.FullName,
                "MTM_Receiving_Application.Tests",
                "Unit",
                "Module_LabelPrinting",
                "Labels",
                "Fixtures",
                ReferenceFileName
            );

            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException($"Could not find {ReferenceFileName}");
    }

    /// <summary>The launcher with its window and spooler replaced, so a probe can drive the whole path.</summary>
    private sealed class ProbeLauncher : Service_SharedPrintPreviewLauncher
    {
        public ProbeLauncher(
            IService_SharedPrintSettings settings,
            IService_SharedPrinterCapabilities capabilities,
            Service_SharedPrintJobValidator validator,
            Service_SharedPrintJobLogger jobLogger,
            IService_UserSessionManager sessionManager,
            IService_LoggingUtility logger
        )
            : base(settings, capabilities, validator, jobLogger, sessionManager, logger) { }

        public bool PrintPressed { get; set; }

        public bool HoldOpen { get; set; }

        public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public ViewModel_Shared_PrintPreview? Seen { get; private set; }

        public bool WasSpooled { get; private set; }

        public string? SpooledDocumentName { get; private set; }

        protected override async Task ShowWindowAsync(ViewModel_Shared_PrintPreview viewModel)
        {
            Seen = viewModel;

            if (HoldOpen)
            {
                await Release.Task;
            }

            // The window's own Print button does exactly this: send, then let the operator read the
            // outcome before the window goes (FR-011).
            if (PrintPressed)
            {
                await viewModel.PrintAsync();
            }

            viewModel.Dismiss();
        }

        protected override void SendToSpooler(PrintDocument document)
        {
            WasSpooled = true;
            SpooledDocumentName = document.DocumentName;
        }
    }
}
