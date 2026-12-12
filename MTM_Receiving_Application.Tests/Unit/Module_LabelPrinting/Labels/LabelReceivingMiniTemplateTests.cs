using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.ReceivingMini;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_LabelPrinting.Services;
using MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.Labels.Fixtures;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.Labels;

/// <summary>
/// The miniature receiving label against its decoded definition: the 6 x 4 inch sheet, every control's
/// own frame, the caption band's blue, the RCK25 warning rule, and the two attributes this label does not
/// have (a barcode, and a lot marking) so a later edit cannot add one by accident (FR-020, FR-021, FR-074).
/// </summary>
/// <remarks>
/// The title band is checked twice over. The label file does not record the binding, but the label's own
/// preview prints a part number in that band (GENFOAM3) and this tag carries no bar code, so the band is
/// the tag's only part identifier; the *frame* is asserted against the decode and the band's *ink* against
/// a crop of the designer's own thumbnail, measured as a fraction of the frame so the comparison does not
/// depend on resolution.
/// </remarks>
public sealed class LabelReceivingMiniTemplateTests
{
    private const string HeaderBandReferenceFileName = "LabelReceivingMini.HeaderBand.Reference.png";

    /// <summary>The scale the designer's thumbnail renders the tag at: 562 pixels across 6 inches.</summary>
    private const float ThumbnailDpi = 562f / 6f;

    [Fact]
    public void Create_ShouldProduceTheSixByFourInchSheet_WhenTheSampleIsBuilt()
    {
        var layout = Label_ReceivingMiniTemplate.Create(
            ReceivingSample.Tag(),
            ReceivingSample.MissingLogoPath
        );

        layout.Page.WidthMillimeters.Should().Be(152.4, "the label file declares 15240 x 10160 hundredths");
        layout.Page.HeightMillimeters.Should().Be(101.6);
        layout.Page.WidthMillimeters.Should().BeGreaterThan(layout.Page.HeightMillimeters, "the tag is landscape");
    }

    [Theory]
    [InlineData("Text9", 6.405, 2.815, 139.755, 34.565)]
    [InlineData("QuantityText", 3.1, 37.64, 149.3, 46.25)]
    [InlineData("POText", 3.1, 49.3, 149.3, 57.91)]
    [InlineData("HeatText", 3.1, 60.96, 149.3, 69.57)]
    [InlineData("RCKFormula", 3.1, 37.64, 149.3, 69.57)]
    [InlineData("DescriptionText", 3.1, 72.62, 149.3, 81.23)]
    [InlineData("Text16", 1.27, 84.12, 58.55, 88.31)]
    [InlineData("Text14", 1.26, 90.11, 58.54, 94.3)]
    [InlineData("Text13", 1.27, 96.14, 58.55, 100.33)]
    [InlineData("Text12", 63.21, 84.1, 120.49, 88.29)]
    [InlineData("Text11", 63.22, 90.09, 120.5, 94.28)]
    [InlineData("Text20", 63.22, 96.11, 120.5, 100.3)]
    [InlineData("Image1", 120.47, 84.1, 150.19, 100.31)]
    public void Create_ShouldPlaceTheControlOnItsDecodedFrame_WhenTheSampleIsBuilt(
        string name,
        double left,
        double top,
        double right,
        double bottom
    )
    {
        var element = Element(name);

        element.LeftMillimeters.Should().BeApproximately(left, 0.001);
        element.TopMillimeters.Should().BeApproximately(top, 0.001);
        element.RightMillimeters.Should().BeApproximately(right, 0.001);
        element.BottomMillimeters.Should().BeApproximately(bottom, 0.001);
    }

    [Fact]
    public void Create_ShouldDrawTheOneBarLine_WhenTheSampleIsBuilt()
    {
        var line = Element("LowLine");

        line.LeftMillimeters.Should().Be(0.0);
        line.TopMillimeters.Should().Be(82.55);
        line.RightMillimeters.Should().Be(152.4);
    }

    [Fact]
    public void Create_ShouldDrawNoBarcode_WhenTheLabelHasNone()
    {
        // Stronger than asserting a payload: the label file holds 13 text controls, one line and one
        // image, so any barcode on this tag would be an addition rather than a reproduction.
        var layout = Label_ReceivingMiniTemplate.Create(
            ReceivingSample.Tag(),
            ReceivingSample.MissingLogoPath
        );

        layout.Elements.Should().NotContain(element => element is Model_LabelBarcodeElement);
    }

    [Fact]
    public void Create_ShouldCarryNoLotMarking_WhenTheTagNeedsOne()
    {
        // The lot marking belongs to the full tag. The miniature has no gutter for it, so printing one
        // here would put a circle over the part number.
        var layout = Label_ReceivingMiniTemplate.Create(
            ReceivingSample.Tag(),
            ReceivingSample.MissingLogoPath
        );

        layout.Elements.Should().NotContain(element => element.Name.Contains("Lot", StringComparison.Ordinal));
    }

    [Fact]
    public void Create_ShouldSetTheCaptionBandInTheLabelsBlue_WhenTheSampleIsBuilt()
    {
        string[] captions = ["Text16", "Text14", "Text13", "Text12", "Text11", "Text20"];

        foreach (var name in captions)
        {
            ((Model_LabelTextElement)Element(name))
                .Style.Colour.Should()
                .Be(Color.FromArgb(85, 165, 235), $"{name} is set in the label's caption blue");
        }

        foreach (var name in new[] { "QuantityText", "POText", "HeatText", "DescriptionText" })
        {
            ((Model_LabelTextElement)Element(name)).Style.Colour.Should().Be(Color.Black);
        }
    }

    [Fact]
    public void Create_ShouldLineUpTheCaptionColumns_WhenTheSampleIsBuilt()
    {
        // Two columns, each reading down the same left edge. The decoder calls Text12 and Text14 centred,
        // but the label's own rendering puts their ink at the left of their frames like the other four, so
        // centring them made the location and vendor lines sit in from the column they belong to.
        string[] leftColumn = ["Text16", "Text14", "Text13"];
        string[] rightColumn = ["Text12", "Text11", "Text20"];

        foreach (var name in leftColumn.Concat(rightColumn))
        {
            ((Model_LabelTextElement)Element(name))
                .Style.Alignment.Should()
                .Be(Enum_LabelAlignment.Left, $"{name} starts at its frame's left edge");
        }

        // The design's own frames differ by a hundredth of a millimetre, which is below the printer's
        // resolution; what matters is that the three lines start on the same edge.
        leftColumn
            .Select(name => Element(name).LeftMillimeters)
            .Should()
            .OnlyContain(
                left => Math.Abs(left - 1.27) < 0.02,
                "the three lines under the date share one column"
            );
        rightColumn
            .Select(name => Element(name).LeftMillimeters)
            .Should()
            .OnlyContain(
                left => Math.Abs(left - 63.21) < 0.02,
                "the three lines under the location share one column"
            );
    }

    [Fact]
    public void Create_ShouldPrintTheWeightCaption_WhenThePartIsMeasuredInPounds()
    {
        Text("QuantityText").Should().Be("Weight: 2400");
    }

    [Fact]
    public void Create_ShouldPrintTheQuantityCaption_WhenThePartIsNotMeasuredInPounds()
    {
        var tag = ReceivingSample.Tag() with { UnitOfMeasure = "EA", Quantity = 7 };

        var layout = Label_ReceivingMiniTemplate.Create(tag, ReceivingSample.MissingLogoPath);

        TextOf(layout, "QuantityText").Should().Be("Quantity: 7");
    }

    [Fact]
    public void Create_ShouldAddThePoPrefix_WhenTheNumberHasNone()
    {
        var tag = ReceivingSample.Tag() with { PoNumber = "073284" };

        var layout = Label_ReceivingMiniTemplate.Create(tag, ReceivingSample.MissingLogoPath);

        TextOf(layout, "POText").Should().Be("PO Number: PO-073284");
    }

    [Fact]
    public void Create_ShouldLeaveAnExistingPoPrefixAlone_WhenTheNumberHasOne()
    {
        var tag = ReceivingSample.Tag() with { PoNumber = "PO-073284" };

        var layout = Label_ReceivingMiniTemplate.Create(tag, ReceivingSample.MissingLogoPath);

        TextOf(layout, "POText").Should().Be("PO Number: PO-073284");
    }

    [Fact]
    public void Create_ShouldLeaveANonNumericPoAlone_WhenTheNumberIsNotANumber()
    {
        // The design tests value({po_number}) = 0, so a word in the PO column prints unaltered rather
        // than taking a prefix it never had.
        var tag = ReceivingSample.Tag() with { PoNumber = "Customer Supplied" };

        var layout = Label_ReceivingMiniTemplate.Create(tag, ReceivingSample.MissingLogoPath);

        TextOf(layout, "POText").Should().Be("PO Number: Customer Supplied");
    }

    [Fact]
    public void Create_ShouldStripThePoToItsCaption_WhenTheNumberIsBlank()
    {
        var tag = ReceivingSample.Tag() with { PoNumber = string.Empty };

        var layout = Label_ReceivingMiniTemplate.Create(tag, ReceivingSample.MissingLogoPath);

        TextOf(layout, "POText").Should().Be("PO Number: ");
    }

    [Fact]
    public void Create_ShouldPrintTheTransferWarningInsteadOfQuantityAndHeat_WhenThePartIsRck25()
    {
        var tag = ReceivingSample.Tag() with { PartId = "RCK25" };

        var layout = Label_ReceivingMiniTemplate.Create(tag, ReceivingSample.MissingLogoPath);

        TextOf(layout, "RCKFormula").Should().Be("This MUST be transfered to WC in Visual");
        TextOf(layout, "QuantityText").Should().BeEmpty("the warning takes the quantity and heat's place");
        TextOf(layout, "HeatText").Should().BeEmpty();
    }

    [Fact]
    public void Create_ShouldPrintNoWarning_WhenThePartIsNotRck25()
    {
        var layout = Label_ReceivingMiniTemplate.Create(
            ReceivingSample.Tag(),
            ReceivingSample.MissingLogoPath
        );

        TextOf(layout, "RCKFormula").Should().BeEmpty();
    }

    [Fact]
    public void Create_ShouldPrintNothingInTheTitleBand_WhenThePartIdIsBlank()
    {
        var tag = ReceivingSample.Tag() with { PartId = "  " };

        var layout = Label_ReceivingMiniTemplate.Create(tag, ReceivingSample.MissingLogoPath);

        TextOf(layout, "Text9").Should().BeEmpty();
    }

    [Fact]
    public void Create_ShouldPrintThePartNumberInTheTitleBand_WhenTheSampleIsBuilt()
    {
        // Evidence: the label's own preview prints a part number in the band (GENFOAM3), and the tag has
        // no other part identifier because it carries no bar code.
        var tag = ReceivingSample.Tag() with { PartId = "GENFOAM3" };

        var layout = Label_ReceivingMiniTemplate.Create(tag, ReceivingSample.MissingLogoPath);

        TextOf(layout, "Text9").Should().Be("GENFOAM3");
    }

    [Fact]
    public void Create_ShouldPrintTheRevisionStampAQuarterTurnDownTheRightEdge_WhenTheSampleIsBuilt()
    {
        // The label file records this stamp at 90 degrees. The parser's thumbnail drew it unrotated and
        // clipped it at the sheet edge, so the stamp is asserted here rather than compared to that image.
        var stamp = (Model_LabelTextElement)
            Label_ReceivingMiniTemplate
                .Create(ReceivingSample.Tag(), ReceivingSample.MissingLogoPath)
                .Elements.Single(element => element.Name == "QFCode - DONT DELETE");

        stamp.Text.Should().Be("QF840-3-2 Rev. A.");
        stamp.RotationDegrees.Should().Be(90);
        stamp.Style.Underlined.Should().BeTrue("the design underlines the stamp");
        stamp.Style.Colour.Should().Be(Color.FromArgb(85, 165, 235));
    }

    [Fact]
    public void Create_ShouldDrawTheWarningsRedBox_WhenThePartIsRck25()
    {
        // The decoded record has no border properties and the label's preview never prints the warning, so
        // the box is carried over from the application's earlier rendering and still awaits sign-off.
        var warning = (Model_LabelTextElement)
            Label_ReceivingMiniTemplate
                .Create(ReceivingSample.Tag() with { PartId = "RCK25" }, ReceivingSample.MissingLogoPath)
                .Elements.Single(element => element.Name == "RCKFormula");

        warning.BorderColour.Should().Be(Color.FromArgb(220, 20, 20));
        warning.BorderWidthMillimeters.Should().BeApproximately(0.27, 0.001);
    }

    [Fact]
    public void Create_ShouldDrawNoRedBox_WhenTheWarningIsNotPrinted()
    {
        var warning = (Model_LabelTextElement)
            Label_ReceivingMiniTemplate
                .Create(ReceivingSample.Tag(), ReceivingSample.MissingLogoPath)
                .Elements.Single(element => element.Name == "RCKFormula");

        warning.BorderColour.Should().BeNull("a part that is not RCK25 has nothing to box");
    }

    [Fact]
    public void Create_ShouldPrintNoPoLine_WhenThePartIsRck25()
    {
        // The warning's box covers the quantity, PO and lot rows, and the label's own rendering shows only
        // the warning inside it.
        var layout = Label_ReceivingMiniTemplate.Create(
            ReceivingSample.Tag() with { PartId = "RCK25" },
            ReceivingSample.MissingLogoPath
        );

        TextOf(layout, "POText").Should().BeEmpty();
    }

    [Fact]
    public void TitleBandInk_ShouldSitWhereTheDesignersThumbnailPutsIt_WhenTheSampleIsRendered()
    {
        /*
         * What this proves. The label file does not record the band's binding, but the designer's preview
         * prints a part number there, and this rendering prints the same part number, so the comparison is
         * between two renders of the same kind of value. What is compared is where the ink sits inside the
         * frame, measured as a fraction of the frame on both images: the band's cap height and its centring
         * are properties of the frame and the font size. A band that printed at the wrong size, sat at the
         * wrong height, or grew to fill the frame would fail here; the glyph shapes are not compared,
         * because the two renderers use different faces.
         *
         * Tolerance. The reference is the designer's own raster at 93.7 dpi and this rendering is made at
         * the same scale, so a tenth of the frame height is more than a typeface substitution can explain
         * and far less than a wrong font size would move.
         */
        var (referenceTop, referenceBottom, referenceCentre) = InkProfile(Reference());
        var (renderedTop, renderedBottom, renderedCentre) = InkProfile(RenderBand());

        renderedTop.Should().BeApproximately(referenceTop, 0.1, "the ink starts where the design starts it");
        renderedBottom.Should().BeApproximately(referenceBottom, 0.1, "the ink ends where the design ends it");
        renderedCentre
            .Should()
            .BeApproximately(referenceCentre, 0.03, "the band is centred in its frame");
    }

    private static Model_LabelElement Element(string name) =>
        Label_ReceivingMiniTemplate
            .Create(ReceivingSample.Tag(), ReceivingSample.MissingLogoPath)
            .Elements.Single(element => element.Name == name);

    private static string Text(string name) => ((Model_LabelTextElement)Element(name)).Text;

    private static string TextOf(Model_LabelLayout layout, string name) =>
        ((Model_LabelTextElement)layout.Elements.Single(element => element.Name == name)).Text;

    private static Bitmap RenderBand()
    {
        // The reference crop prints GENFOAM3, so the render uses the same part number: the band's
        // fit-to-frame sizing depends on the string's length.
        var layout = Label_ReceivingMiniTemplate.Create(
            ReceivingSample.Tag() with { PartId = "GENFOAM3" },
            ReceivingSample.MissingLogoPath
        );

        using var page = Helper_LabelPageRenderer.Render(layout, ThumbnailDpi);

        var band = layout.Elements.Single(element => element.Name == "Text9");

        return Crop(page, band);
    }

    private static Bitmap Reference()
    {
        var path = ReferencePath();

        using var image = Image.FromFile(path);
        return new Bitmap(image);
    }

    /// <summary>Walks up from the test output folder to the source tree, the way the receiving reference does.</summary>
    private static string ReferencePath()
    {
        var directory = new System.IO.DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            var candidate = System.IO.Path.Combine(
                directory.FullName,
                "MTM_Receiving_Application.Tests",
                "Unit",
                "Module_LabelPrinting",
                "Labels",
                "Fixtures",
                HeaderBandReferenceFileName
            );

            if (System.IO.File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new System.IO.FileNotFoundException(
            $"The designer's header band crop '{HeaderBandReferenceFileName}' was not found."
        );
    }

    private static Bitmap Crop(Bitmap page, Model_LabelElement element)
    {
        var scale = ThumbnailDpi / 25.4f;

        var rectangle = new Rectangle(
            (int)Math.Round(element.LeftMillimeters * scale),
            (int)Math.Round(element.TopMillimeters * scale),
            Math.Max(1, (int)Math.Round(element.WidthMillimeters * scale)),
            Math.Max(1, (int)Math.Round(element.HeightMillimeters * scale))
        );

        rectangle.Intersect(new Rectangle(0, 0, page.Width, page.Height));

        return page.Clone(rectangle, page.PixelFormat);
    }

    /// <summary>
    /// Where the ink sits inside an image, as fractions of its height and width, so two images of
    /// different sizes can be compared without either one's resolution entering the answer.
    /// </summary>
    private static (double Top, double Bottom, double Centre) InkProfile(Bitmap image)
    {
        var rows = new List<int>();
        var columns = new List<int>();

        for (var y = 0; y < image.Height; y++)
        {
            for (var x = 0; x < image.Width; x++)
            {
                if (!IsInk(image.GetPixel(x, y)))
                {
                    continue;
                }

                rows.Add(y);
                columns.Add(x);
            }
        }

        if (rows.Count == 0)
        {
            return (0, 0, 0);
        }

        return (
            rows.Min() / (double)image.Height,
            rows.Max() / (double)image.Height,
            (columns.Min() + columns.Max()) / 2.0 / image.Width
        );
    }

    private static bool IsInk(Color colour) =>
        colour.R < 160 || colour.G < 160 || colour.B < 160;
}
