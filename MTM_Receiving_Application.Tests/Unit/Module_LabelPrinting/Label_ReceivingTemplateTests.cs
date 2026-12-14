using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.Receiving;
using MTM_Receiving_Application.Module_LabelPrinting.Models;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting;

public sealed class Label_ReceivingTemplateTests
{
    private static readonly string s_missingLogo = Path.Combine(
        Path.GetTempPath(),
        "mtm-label-tests",
        "no-logo.png"
    );

    private static readonly string s_missingWeld = Path.Combine(
        Path.GetTempPath(),
        "mtm-label-tests",
        "no-weld.png"
    );

    [Fact]
    public void Create_ShouldPrintEveryLineTheDesignPrints_WhenTheTagIsComplete()
    {
        var texts = Texts(Label_ReceivingTemplate.Create(SampleTag(), s_missingLogo));

        texts["NormalLabelHeader"].Text.Should().Be("Manitowoc Tool and Manufacturing");
        texts["NormalLabelTagText"].Text.Should().Be("Receiving Tag");
        texts["MaterialIDLabel"].Text.Should().Be("Standard ID");
        texts["Part ID"].Text.Should().Be("961614");
        texts["Quantity/WeightLabel"].Text.Should().Be("Quantity / Weight");
        texts["Quantity"].Text.Should().Be("2400");
        texts["Description"].Text.Should().Be("Description: Nut, Weld M8");
        texts["Text2"].Text.Should().Be("Location: RECV DESK");
        texts["ScrapType"].Text.Should().Be("Scrap Type: No Lube Oil");
        texts["Right3TextBox"].Text.Should().Be("Label Created By: 6229");
        texts["Left1TextBox"].Text.Should().Be("Label Created on: 12/8/2026");
        texts["Left2Textbox"].Text.Should().Be("PO Number: PO-066868");
        texts["Left3TextBox"].Text.Should().Be("Boxes: 1 @ 2400 LBS");
        texts["Right1TexBox"].Text.Should().Be("Lot Number: TC093B908");
        texts["Right2TextBox"].Text.Should().Be("Vendor: Facil North America Inc");
        texts["Text1"].Text.Should().Be("Label Number: 1 of 2");
        texts["RevisionNumberLabel"].Text.Should().Be("QF840-3-1 Rev. B.");
    }

    [Fact]
    public void Create_ShouldKeepTheParsedFrameAndStyle_WhenThePartIdIsBuilt()
    {
        var partId = Texts(Label_ReceivingTemplate.Create(SampleTag(), s_missingLogo))["Part ID"];

        partId.LeftMillimeters.Should().Be(5.7);
        partId.TopMillimeters.Should().Be(61.5);
        partId.RightMillimeters.Should().Be(209.2);
        partId.BottomMillimeters.Should().Be(92.0);
        partId.Style.Bold.Should().BeTrue();
        partId.Style.CapHeightMillimeters.Should().Be(19.53);
        partId.Style.Alignment.Should().Be(Enum_LabelAlignment.Center);
    }

    [Fact]
    public void Create_ShouldUnderlineTheCaptions_WhenTheDesignUnderlinesThem()
    {
        var texts = Texts(Label_ReceivingTemplate.Create(SampleTag(), s_missingLogo));

        texts["MaterialIDLabel"].Style.Underlined.Should().BeTrue();
        texts["Quantity/WeightLabel"].Style.Underlined.Should().BeTrue();
        texts["Part ID"].Style.Underlined.Should().BeFalse();
    }

    [Fact]
    public void Create_ShouldOmitTheScrapLine_WhenNoScrapTypeIsKnown()
    {
        var tag = SampleTag() with { ScrapType = string.Empty };

        Texts(Label_ReceivingTemplate.Create(tag, s_missingLogo))["ScrapType"].Text.Should().BeEmpty();
    }

    [Fact]
    public void Create_ShouldReplaceTheLocation_WhenTheOperatorSetTheirOwnVariable()
    {
        var tag = SampleTag() with
        {
            UserSetVariableLabel = "Heat Treat",
            UserSetVariable = "Normalized",
        };

        Texts(Label_ReceivingTemplate.Create(tag, s_missingLogo))["Text2"]
            .Text.Should()
            .Be("Heat Treat: Normalized");
    }

    [Fact]
    public void Create_ShouldPrintTheReprintBanner_WhenTheTagIsAReprint()
    {
        var layout = Label_ReceivingTemplate.Create(
            SampleTag() with { IsReprint = true },
            s_missingLogo
        );

        var banner = Texts(layout)["Text3"];

        banner.Text.Should().Be("Reprinted: Not Original Label");
        banner.Style.Colour.Should().Be(Color.Red);
        banner.Style.CapHeightMillimeters.Should().BeLessThan(6.51);
    }

    [Fact]
    public void Create_ShouldPlaceTheLotMarkingInTheFreeGutter_WhenTheTagCarriesOne()
    {
        var layout = Label_ReceivingTemplate.Create(
            SampleTag() with
            {
                LotMarkGlyph = "⭕",
                LotMarkFillColor = ColorTranslator.FromHtml("#1E6FD9"),
                LotMarkCaption = "Blue Circle",
            },
            s_missingLogo
        );

        var marking = layout.Elements.OfType<Model_LabelLotMarkElement>().Should().ContainSingle().Subject;

        marking.Glyph.Should().Be("⭕");
        marking.Caption.Should().Be("Blue Circle");
        marking.Heading.Should().Be("Lot Code");
        marking.FillColor.Should().Be(ColorTranslator.FromHtml("#1E6FD9"));

        // The position taken from a printed, hand-marked tag, so a printed mark lands where theirs does.
        marking.CentreXMillimeters.Should().BeApproximately(33.3, 0.01);
        marking.CentreYMillimeters.Should().BeApproximately(108.1, 0.01);
        marking.DiameterMillimeters.Should().BeApproximately(50.165, 0.01);
    }

    [Fact]
    public void Create_ShouldMoveTheIdBlockRightOfTheMarking_WhenTheTagCarriesAMarking()
    {
        var layout = Label_ReceivingTemplate.Create(
            SampleTag() with
            {
                PartType = "Coil",
                LotMarkGlyph = "⭕",
                LotMarkFillColor = ColorTranslator.FromHtml("#1E6FD9"),
                LotMarkCaption = "Blue Circle",
            },
            s_missingLogo
        );

        var texts = Texts(layout);
        var marking = layout.Elements.OfType<Model_LabelLotMarkElement>().Single();

        // The marked layout's column is the design's narrow set: it starts clear of the circle.
        texts["Part ID"].LeftMillimeters.Should().Be(56.6);
        texts["Part ID"].RightMillimeters.Should().Be(209.0);
        texts["Part ID"].Style.Alignment.Should().Be(Enum_LabelAlignment.Center);
        texts["Quantity"].LeftMillimeters.Should().Be(56.6);

        // The frames overlap by a millimetre or so, exactly as they do on the design; what keeps the two
        // apart is that the part number is centred, so its ink starts right of the ring.
        marking.RightMillimeters.Should().BeLessThan(60d);
    }

    [Fact]
    public void Create_ShouldPrintNoLotMarking_WhenTheTagCarriesNone()
    {
        var layout = Label_ReceivingTemplate.Create(SampleTag(), s_missingLogo);

        layout.Elements.OfType<Model_LabelLotMarkElement>().Should().BeEmpty();
    }

    [Fact]
    public void Create_ShouldSwapTheRightLogoForTheWelder_WhenThePartMustBeWelded()
    {
        var images = Label_ReceivingTemplate
            .Create(SampleTag() with { RequiresWeld = true }, s_missingLogo, s_missingWeld)
            .Elements.OfType<Model_LabelImageElement>()
            .ToList();

        images.Select(image => image.Name).Should().Equal("LeftLogo", "WeldImage");
        images.Single(image => image.Name == "WeldImage").ImagePath.Should().Be(s_missingWeld);
    }

    [Fact]
    public void Create_ShouldPrintWeldedBeneathTheWelder_WhenThePartMustBeWelded()
    {
        var layout = Label_ReceivingTemplate.Create(
            SampleTag() with { RequiresWeld = true },
            s_missingLogo,
            s_missingWeld
        );

        var caption = Texts(layout)["WeldCaption"];
        var welder = layout.Elements.OfType<Model_LabelImageElement>().Single(e => e.Name == "WeldImage");

        caption.Text.Should().Be("Requires Welding");
        caption.Style.Bold.Should().BeTrue();
        caption.TopMillimeters.Should().BeGreaterThanOrEqualTo(welder.BottomMillimeters);

        var captionCentreX = caption.LeftMillimeters + (caption.WidthMillimeters / 2d);
        var welderCentreX = welder.LeftMillimeters + (welder.WidthMillimeters / 2d);

        captionCentreX.Should().BeApproximately(
            welderCentreX,
            0.01,
            "the word sits under the middle of the welder"
        );
    }

    [Fact]
    public void Create_ShouldPrintAnEmptyTickBoxBeneathTheWord_WhenThePartMustBeWelded()
    {
        var layout = Label_ReceivingTemplate.Create(
            SampleTag() with { RequiresWeld = true },
            s_missingLogo,
            s_missingWeld
        );

        var caption = Texts(layout)["WeldCaption"];
        var box = Texts(layout)["WeldCheckBox"];

        box.Text.Should().BeEmpty("the handler ticks it once the coil has been welded");
        box.BorderColour.Should().NotBeNull("an unticked box is a printed outline");
        box.TopMillimeters.Should().BeGreaterThanOrEqualTo(caption.BottomMillimeters);

        var boxCentreX = box.LeftMillimeters + (box.WidthMillimeters / 2d);
        var captionCentreX = caption.LeftMillimeters + (caption.WidthMillimeters / 2d);

        boxCentreX.Should().BeApproximately(captionCentreX, 0.01, "the box sits under the middle of the word");
        box.WidthMillimeters.Should().BeApproximately(box.HeightMillimeters, 0.01);
    }

    [Fact]
    public void Create_ShouldPrintNoTickBox_WhenThePartNeedsNoWeld()
    {
        var layout = Label_ReceivingTemplate.Create(SampleTag(), s_missingLogo, s_missingWeld);

        Texts(layout).Should().NotContainKey("WeldCheckBox");
    }

    [Fact]
    public void Create_ShouldKeepBothLogos_WhenThePartNeedsNoWeld()
    {
        var layout = Label_ReceivingTemplate.Create(SampleTag(), s_missingLogo, s_missingWeld);

        layout
            .Elements.OfType<Model_LabelImageElement>()
            .Select(image => image.Name)
            .Should()
            .Equal("LeftLogo", "RightLogo");

        Texts(layout).Should().NotContainKey("WeldCaption");
    }

    [Fact]
    public void Create_ShouldNameThePartIdCaptionAfterThePartType_WhenTheTagCarriesAMarking()
    {
        var tag = SampleTag() with
        {
            PartType = "Coil",
            LotMarkGlyph = "⭕",
            LotMarkFillColor = ColorTranslator.FromHtml("#1E6FD9"),
            LotMarkCaption = "Blue Circle",
        };

        Texts(Label_ReceivingTemplate.Create(tag, s_missingLogo))["MaterialIDLabel"]
            .Text.Should()
            .Be("Coil ID");
    }

    [Fact]
    public void Create_ShouldKeepTheStandardCaption_WhenTheTagCarriesNoMarking()
    {
        Texts(
                Label_ReceivingTemplate.Create(
                    SampleTag() with { PartType = "Coil" },
                    s_missingLogo
                )
            )["MaterialIDLabel"]
            .Text.Should()
            .Be("Standard ID");
    }

    [Fact]
    public void Create_ShouldKeepTheStandardCaption_WhenTheMarkedPartNamesNoType()
    {
        var tag = SampleTag() with
        {
            PartType = "DEFAULT",
            LotMarkGlyph = "⭐",
            LotMarkFillColor = ColorTranslator.FromHtml("#202124"),
            LotMarkCaption = "Black Star",
        };

        Texts(Label_ReceivingTemplate.Create(tag, s_missingLogo))["MaterialIDLabel"]
            .Text.Should()
            .Be("Standard ID");
    }

    [Fact]
    public void Create_ShouldNotPrintTheReprintBanner_WhenTheTagIsTheOriginal()
    {
        var layout = Label_ReceivingTemplate.Create(SampleTag(), s_missingLogo);

        Texts(layout).Should().NotContainKey("Text3");
    }

    [Fact]
    public void Create_ShouldPrintThePerPackageWeight_WhenTheLoadHasSeveralPackages()
    {
        var tag = SampleTag() with
        {
            PackagesPerLoad = 27,
            WeightPerPackage = 1250m,
        };

        Texts(Label_ReceivingTemplate.Create(tag, s_missingLogo))["Left3TextBox"]
            .Text.Should()
            .Be("Boxes: 27 (~1250 LBS Each)");
    }

    [Fact]
    public void Create_ShouldSayCustomerSupplied_WhenThePoCarriesNoVendor()
    {
        var tag = SampleTag() with { PoNumber = "Customer Supplied", VendorName = null };

        var texts = Texts(Label_ReceivingTemplate.Create(tag, s_missingLogo));

        texts["Left2Textbox"].Text.Should().Be("PO Number: PO-Customer Supplied");
        texts["Right2TextBox"].Text.Should().Be("Vendor: Customer Supplied");
    }

    [Fact]
    public void Create_ShouldPrintThePartTypesOwnTagTitle_WhenThePartTypeNamesOne()
    {
        var tag = SampleTag() with { PartType = "Coil" };

        Texts(Label_ReceivingTemplate.Create(tag, s_missingLogo))["NormalLabelTagText"]
            .Text.Should()
            .Be("Coil Tag");
    }

    [Fact]
    public void Create_ShouldEncodeThePartIdAndQuantity_WhenBuildingTheBarcodes()
    {
        var barcodes = Label_ReceivingTemplate
            .Create(SampleTag(), s_missingLogo)
            .Elements.OfType<Model_LabelBarcodeElement>()
            .ToList();

        barcodes.Should().HaveCount(2);
        barcodes.Select(barcode => barcode.Name).Should().Equal("Material Barcode", "Barcode2");
        barcodes.Select(barcode => barcode.Value).Should().Equal("961614", "2400");
        barcodes
            .Should()
            .OnlyContain(barcode => barcode.Symbology == Enum_LabelBarcodeSymbology.Code128);
    }

    [Fact]
    public void Create_ShouldPlaceEverythingOnTheSheet_WhenTheLabelIsBuilt()
    {
        var layout = Label_ReceivingTemplate.Create(SampleTag(), s_missingLogo);

        layout.Page.WidthMillimeters.Should().Be(279.4);
        layout.Page.HeightMillimeters.Should().Be(215.9);

        foreach (var element in layout.Elements)
        {
            element.LeftMillimeters.Should().BeGreaterThanOrEqualTo(0);
            element.TopMillimeters.Should().BeGreaterThanOrEqualTo(0);
            element.RightMillimeters.Should().BeLessThanOrEqualTo(layout.Page.WidthMillimeters);
            element.BottomMillimeters.Should().BeLessThanOrEqualTo(layout.Page.HeightMillimeters);
        }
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

    private static Dictionary<string, Model_LabelTextElement> Texts(Model_LabelLayout layout) =>
        layout
            .Elements.OfType<Model_LabelTextElement>()
            .ToDictionary(element => element.Name, StringComparer.Ordinal);
}
