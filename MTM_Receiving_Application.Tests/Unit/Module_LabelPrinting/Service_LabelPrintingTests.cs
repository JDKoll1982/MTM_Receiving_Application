using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_LabelPrinting.Contracts;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.Receiving;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_LabelPrinting.Services;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting;

public sealed class Service_LabelPrintingTests
{
    private static readonly string s_missingLogo = Path.Combine(
        Path.GetTempPath(),
        "mtm-label-tests",
        "no-logo.png"
    );

    /// <summary>The logo path used by tests that must not depend on the deployed asset.</summary>
    internal static string MissingLogoPath => s_missingLogo;

    [Fact]
    public async Task PrintReceivingLabelsAsync_ShouldFail_WhenNoTagsAreGiven()
    {
        var service = CreateService();

        var result = await service.PrintReceivingLabelsAsync([]);

        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Contain("no queued labels");
    }

    [Fact]
    public async Task PrintReceivingLabelsAsync_ShouldFail_WhenATagHasNoPartNumber()
    {
        var service = CreateService();

        var result = await service.PrintReceivingLabelsAsync(
            [SampleTag() with { PartId = "  " }]
        );

        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Contain("no part number");
    }

    [Fact]
    public async Task PrintReceivingLabelsAsync_ShouldReportThePrinter_WhenTheJobCannotBeSent()
    {
        var service = CreateService();

        var result = await service.PrintReceivingLabelsAsync(
            [SampleTag()],
            printerName: "MTM No Such Printer"
        );

        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Contain("MTM No Such Printer");
    }

    [Fact]
    public void RenderReceivingLabel_ShouldFillTheWholeSheet_WhenTheTagIsComplete()
    {
        var service = CreateService();

        using var bitmap = service.RenderReceivingLabel(SampleTag(), 100f);

        bitmap.Width.Should().Be(1100);
        bitmap.Height.Should().Be(850);
        CountDarkPixels(bitmap).Should().BeGreaterThan(10000);
    }

    [Fact]
    public void RenderReceivingLabel_ShouldDrawTheBars_WhenTheValueIsEncodable()
    {
        var service = CreateService();
        var layout = Label_ReceivingTemplate.Create(SampleTag(), s_missingLogo);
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

    private static Service_LabelPrinting CreateService()
    {
        var logger = new Mock<IService_LoggingUtility>();
        var printSettings = new Mock<IService_LabelPrintSettings>();
        printSettings
            .Setup(service => service.GetAsync(It.IsAny<string>()))
            .ReturnsAsync(new MTM_Receiving_Application.Module_Shared.Models.Printing.Model_PrintSetup());

        return new Service_LabelPrinting(logger.Object, printSettings.Object);
    }

    internal static Model_ReceivingLabelContent SampleTag() =>
        new()
        {
            PartId = "961614",
            PartDescription = "Nut, Weld M8",
            PartType = "DEFAULT",
            Quantity = 2400,
            UnitOfMeasure = "LBS",
            EmployeeNumber = 6229,
            TransactionDate = new DateTime(2026, 12, 8, 8, 15, 0, DateTimeKind.Local),
            InitialLocation = "RECV DESK",
            PackagesPerLoad = 1,
            PackageTypeName = "Boxes",
            WeightPerPackage = 2400m,
            VendorName = "Facil North America Inc",
            PoNumber = "PO-066868",
            HeatLotNumber = "TC093B908",
            SkidSequence = 1,
            SkidTotal = 2,
            ScrapType = "No Lube Oil",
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
