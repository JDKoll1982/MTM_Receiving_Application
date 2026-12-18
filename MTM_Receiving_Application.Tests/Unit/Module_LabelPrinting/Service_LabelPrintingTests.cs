using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Printing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Systems;
using MTM_Receiving_Application.Module_LabelPrinting.Contracts;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.Receiving;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_LabelPrinting.Services;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Services;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting;

/// <summary>
/// The direct path is the preview's path minus the window: the print type comes from the catalogue, the
/// complete saved setup is applied to the job, the spooling happens off the caller's thread, and the
/// result says what happened (FR-024, FR-039, FR-056, FR-069).
/// </summary>
public sealed class Service_LabelPrintingTests
{
    private static readonly string s_missingLogoPath = Path.Combine(
        Path.GetTempPath(),
        "mtm-label-tests",
        "no-logo.png"
    );

    /// <summary>The logo path used by tests that must not depend on the deployed asset.</summary>
    internal static string MissingLogoPath => s_missingLogoPath;

    [Fact]
    public async Task PreviewReceivingLabelsAsync_ShouldOpenTheOnePreview_WhenTheReprintPageAsks()
    {
        // The reprint page reaches the one preview through this call, so the page an operator sees in
        // the preview is the page the printer receives (FR-002, FR-067).
        var seen = new List<Model_PrintPreviewRequest>();
        var launcher = new Mock<IService_SharedPrintPreviewLauncher>();
        launcher
            .Setup(service => service.ShowAsync(It.IsAny<Model_PrintPreviewRequest>()))
            .Callback<Model_PrintPreviewRequest>(seen.Add)
            .ReturnsAsync(new Model_PrintJobResult { Outcome = Enum_PrintJobOutcome.Cancelled });

        var harness = LabelPrintingHarness.Create(
            new Model_PrintSetup { PrinterName = "Receiving Printer" },
            launcher: launcher
        );

        await harness.Service.PreviewReceivingLabelsAsync((Model_ReceivingLabelContent[])[SampleTag()], IntPtr.Zero);

        seen.Should().ContainSingle("the preview is the only way a label reaches a printer");
        seen[0].Document.Kind.Should().Be(Enum_PrintDocumentKind.Label);
    }

    [Fact]
    public async Task PreviewDunnageMiniLabelsAsync_ShouldUseTheRaffleLayout_WhenATagIsRaffle()
    {
        var seen = new List<Model_PrintPreviewRequest>();
        var launcher = new Mock<IService_SharedPrintPreviewLauncher>();
        launcher
            .Setup(service => service.ShowAsync(It.IsAny<Model_PrintPreviewRequest>()))
            .Callback<Model_PrintPreviewRequest>(seen.Add)
            .ReturnsAsync(new Model_PrintJobResult { Outcome = Enum_PrintJobOutcome.Cancelled });
        var harness = LabelPrintingHarness.Create(
            new Model_PrintSetup { PrinterName = "Mini Printer" },
            launcher: launcher
        );
        var raffle = new Model_DunnageLabelContent
        {
            PartId = "TEST-RAFFLE-ITEM",
            DunnageTypeName = "Raffle",
            Quantity = 1m,
            QuantityTypeName = "Pieces",
            PoNumber = "PO-073769",
            CreatedAt = new DateTime(2026, 12, 18, 10, 41, 12),
            EmployeeNumber = 6229,
        };

        await harness.Service.PreviewDunnageMiniLabelsAsync(
            (Model_DunnageLabelContent[])[raffle],
            IntPtr.Zero
        );

        seen.Should().ContainSingle();
        seen[0].Document.Pages.Should().ContainSingle();
        seen[0].Document.Pages![0].Name.Should().Be("MTM Raffle Label");
    }

    [Fact]
    public void RenderMessageLabel_ShouldDrawTheSixByFourPreview_WhenContentIsGiven()
    {
        var harness = LabelPrintingHarness.Create(new Model_PrintSetup());
        var content = new Model_MessageLabelContent(
            "TEST-MESSAGE",
            string.Empty,
            "PO Number",
            "PO-073464",
            "TEST-VENDOR",
            false,
            string.Empty,
            1,
            1
        );

        using var bitmap = harness.Service.RenderMessageLabel(content, 100f);

        bitmap.Width.Should().Be(600);
        bitmap.Height.Should().Be(400);
        CountDarkPixels(bitmap).Should().BeGreaterThan(400);
    }

    [Fact]
    public async Task PrintReceivingLabelsAsync_ShouldApplyTheWholeSavedSetup_WhenTheJobIsSent()
    {
        var harness = LabelPrintingHarness.Create(
            new Model_PrintSetup
            {
                PrinterName = "Receiving Printer",
                Copies = 2,
                Landscape = false,
                PaperName = "Letter",
            }
        );

        var result = await harness.Service.PrintReceivingLabelsAsync((Model_ReceivingLabelContent[])[SampleTag()]);

        result.Outcome.Should().Be(Enum_PrintJobOutcome.Sent);
        harness.AppliedSetup.Should().NotBeNull("the capability service owns applying the setup");
        harness.AppliedSetup!.PrinterName.Should().Be("Receiving Printer");
        harness.AppliedSetup.Copies.Should().Be(2);
        harness.AppliedSetup.Landscape.Should().BeFalse();
    }

    [Fact]
    public async Task PrintReceivingLabelsAsync_ShouldReportThePrinterCopiesAndPages_WhenTheJobIsSent()
    {
        var harness = LabelPrintingHarness.Create(
            new Model_PrintSetup { PrinterName = "Receiving Printer", Copies = 2 }
        );

        var result = await harness.Service.PrintReceivingLabelsAsync((Model_ReceivingLabelContent[])[SampleTag(), SampleTag()]);

        result.JobId.Should().NotBeNullOrWhiteSpace();
        result.PrinterName.Should().Be("Receiving Printer");
        result.Copies.Should().Be(2);
        result.PageCount.Should().Be(2);
        result.SentAt.Should().NotBeNull();
    }

    [Fact]
    public async Task PrintReceivingLabelsAsync_ShouldKeepTheSetupItUsed_WhenTheJobIsSent()
    {
        var harness = LabelPrintingHarness.Create(
            new Model_PrintSetup { PrinterName = "Receiving Printer", Copies = 2 }
        );

        await harness.Service.PrintReceivingLabelsAsync((Model_ReceivingLabelContent[])[SampleTag()]);

        harness
            .Settings.Verify(
                settings =>
                    settings.SaveAsync(
                        It.Is<string>(key => key == "Receiving"),
                        It.Is<Model_PrintSetup>(setup => setup.PrinterName == "Receiving Printer")
                    ),
                Times.Once
            );
    }

    [Fact]
    public async Task PrintReceivingLabelsAsync_ShouldSpoolOnAWorkerThread_WhenTheJobIsSent()
    {
        var harness = LabelPrintingHarness.Create(
            new Model_PrintSetup { PrinterName = "Receiving Printer" }
        );
        var callerThread = Environment.CurrentManagedThreadId;

        await harness.Service.PrintReceivingLabelsAsync((Model_ReceivingLabelContent[])[SampleTag()]);

        harness.SpoolThreadId.Should().NotBe(callerThread, "the caller's thread must stay free");
    }

    [Fact]
    public async Task PrintReceivingLabelsAsync_ShouldRefuse_WhenNoTagsAreGiven()
    {
        var harness = LabelPrintingHarness.Create(new Model_PrintSetup { PrinterName = "Receiving Printer" });

        var result = await harness.Service.PrintReceivingLabelsAsync((Model_ReceivingLabelContent[])[]);

        result.Outcome.Should().Be(Enum_PrintJobOutcome.Refused);
        result.Message.Should().Contain("no queued labels");
        harness.WasSent.Should().BeFalse();
    }

    [Fact]
    public void RenderReceivingLabel_ShouldFillTheWholeSheet_WhenTheTagIsComplete()
    {
        using var bitmap = LabelPrintingHarness
            .Create(new Model_PrintSetup())
            .Service.RenderReceivingLabel(SampleTag(), 100f);

        bitmap.Width.Should().Be(1100);
        bitmap.Height.Should().Be(850);
        CountDarkPixels(bitmap).Should().BeGreaterThan(10000);
    }

    [Fact]
    public void RenderReceivingLabel_ShouldDrawTheBars_WhenTheValueIsEncodable()
    {
        var layout = Label_ReceivingTemplate.Create(SampleTag(), MissingLogoPath);
        var barcode = layout.Elements.OfType<Model_LabelBarcodeElement>().First();

        using var bitmap = Helper_LabelPageRenderer.Render(layout, 100f);

        // The bar code's own frame has to be inked; a font or layout fault would leave it blank.
        var scale = 100f / 25.4f;
        CountDarkPixels(
                bitmap,
                (int)(barcode.LeftMillimeters * scale),
                (int)(barcode.TopMillimeters * scale),
                (int)(barcode.RightMillimeters * scale),
                (int)(barcode.BottomMillimeters * scale)
            )
            .Should()
            .BeGreaterThan(500);
    }

    internal static Model_ReceivingLabelContent SampleTag() =>
        new()
        {
            PartId = "TEST-961614",
            PartDescription = "TEST-Nut, Weld M8",
            PartType = "DEFAULT",
            Quantity = 2400,
            UnitOfMeasure = "LBS",
            EmployeeNumber = 6229,
            TransactionDate = new DateTime(2026, 12, 8, 8, 15, 0, DateTimeKind.Local),
            InitialLocation = "TEST-RECV DESK",
            PackagesPerLoad = 1,
            PackageTypeName = "Boxes",
            WeightPerPackage = 2400m,
            VendorName = "TEST-Facil North America Inc",
            PoNumber = "TEST-066868",
            HeatLotNumber = "TEST-093B908",
            SkidSequence = 1,
            SkidTotal = 2,
            ScrapType = "TEST-No Lube Oil",
        };

    private static int CountDarkPixels(Bitmap bitmap) =>
        CountDarkPixels(bitmap, 0, 0, bitmap.Width, bitmap.Height);

    private static int CountDarkPixels(Bitmap bitmap, int left, int top, int right, int bottom)
    {
        var count = 0;

        for (var y = Math.Max(0, top); y < Math.Min(bitmap.Height, bottom); y++)
        {
            for (var x = Math.Max(0, left); x < Math.Min(bitmap.Width, right); x++)
            {
                var pixel = bitmap.GetPixel(x, y);

                if (pixel.R < 128 && pixel.G < 128 && pixel.B < 128)
                {
                    count++;
                }
            }
        }

        return count;
    }
}

/// <summary>
/// The service with its spooler replaced by a recorder, so a probe can inspect the job without spending
/// paper, plus the doubles every label print test needs.
/// </summary>
internal sealed class LabelPrintingHarness
{
    private LabelPrintingHarness(
        InspectingLabelPrinting service,
        Mock<IService_LabelPrintSettings> settings,
        Mock<IService_SharedPrinterCapabilities> capabilities
    )
    {
        Service = service;
        Settings = settings;
        Capabilities = capabilities;
    }

    public InspectingLabelPrinting Service { get; }

    public Mock<IService_LabelPrintSettings> Settings { get; }

    public Mock<IService_SharedPrinterCapabilities> Capabilities { get; }

    public bool WasSent => Service.WasSent;

    public int SpoolThreadId => Service.SpoolThreadId;

    public Model_PrintSetup? AppliedSetup => Service.AppliedSetup;

    public static LabelPrintingHarness Create(
        Model_PrintSetup setup,
        Action<Mock<IService_SharedPrinterCapabilities>>? capabilities = null,
        Mock<IService_SharedPrintPreviewLauncher>? launcher = null
    )
    {
        var logger = new Mock<IService_LoggingUtility>();

        var settings = new Mock<IService_LabelPrintSettings>();
        settings
            .Setup(service => service.GetAsync(It.IsAny<string>()))
            .ReturnsAsync(() => setup.Clone());
        settings
            .Setup(service => service.SaveAsync(It.IsAny<string>(), It.IsAny<Model_PrintSetup>()))
            .ReturnsAsync(Model_Dao_Result_Factory.Success());

        var capabilityMock = new Mock<IService_SharedPrinterCapabilities>();
        capabilityMock
            .Setup(service => service.GetInstalledPrinters())
            .Returns((string[])["Receiving Printer"]);
        capabilityMock
            .Setup(service => service.GetCapabilities(It.IsAny<string>()))
            .Returns(
                new Model_PrinterCapabilities(
                    "Receiving Printer",
                    true,
                    (string[])["Letter"],
                    (string[])["Tray 1"],
                    true,
                    270.9f,
                    207.4f
                )
            );
        capabilityMock
            .Setup(service => service.Resolve(It.IsAny<string>(), It.IsAny<Model_PrintSetup>()))
            .Returns(new Model_PrintResolution(true, (string[])[]));

        InspectingLabelPrinting? service = null;

        capabilityMock
            .Setup(mock => mock.ApplyToJob(It.IsAny<PrintDocument>(), It.IsAny<Model_PrintSetup>()))
            .Callback<PrintDocument, Model_PrintSetup>(
                (_, given) =>
                {
                    if (service is not null)
                    {
                        service.AppliedSetup = given;
                    }
                }
            )
            .Returns(true);

        capabilities?.Invoke(capabilityMock);

        var sessionManager = new Mock<IService_UserSessionManager>();
        sessionManager
            .SetupGet(manager => manager.CurrentSession)
            .Returns(new Model_UserSession { User = new Model_User { EmployeeNumber = 6229 } });

        service = new InspectingLabelPrinting(
            logger.Object,
            settings.Object,
            capabilityMock.Object,
            (
                launcher
                ?? new Mock<MTM_Receiving_Application.Module_Shared.Contracts.IService_SharedPrintPreviewLauncher>()
            ).Object,
            new Service_SharedPrintJobValidator(capabilityMock.Object, logger.Object),
            new Service_SharedPrintJobLogger(logger.Object),
            sessionManager.Object
        );

        return new LabelPrintingHarness(service, settings, capabilityMock);
    }
}

/// <summary>Records the job instead of sending it.</summary>
internal sealed class InspectingLabelPrinting : Service_LabelPrinting
{
    public InspectingLabelPrinting(
        IService_LoggingUtility logger,
        IService_LabelPrintSettings printSettings,
        IService_SharedPrinterCapabilities capabilities,
        IService_SharedPrintPreviewLauncher launcher,
        Service_SharedPrintJobValidator validator,
        Service_SharedPrintJobLogger jobLogger,
        IService_UserSessionManager sessionManager
    )
        : base(logger, printSettings, capabilities, launcher, validator, jobLogger, sessionManager) { }

    public bool WasSent { get; private set; }

    public int SpoolThreadId { get; private set; }

    /// <summary>The setup the job was handed, as the capability service saw it.</summary>
    public Model_PrintSetup? AppliedSetup { get; set; }

    protected override void SendToSpooler(PrintDocument document)
    {
        WasSent = true;
        SpoolThreadId = Environment.CurrentManagedThreadId;
    }
}
