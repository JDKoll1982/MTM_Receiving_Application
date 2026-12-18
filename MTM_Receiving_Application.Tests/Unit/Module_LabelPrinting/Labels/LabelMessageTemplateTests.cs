using System.IO;
using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.Message;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_LabelPrinting.Services;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.Labels;

public sealed class LabelMessageTemplateTests
{
    private static readonly string s_missingLogoPath = Path.Combine(
        Path.GetTempPath(),
        "mtm-label-tests",
        "no-logo.png"
    );

    private static Model_LabelLayout CreateLayout(
        string line1 = "TEST-MESSAGE",
        string line2 = "",
        string bottomLabel = "Attention",
        string bottomText = "",
        string vendorName = "",
        bool isBoxCounted = false,
        string boxName = "",
        int labelNumber = 1,
        int totalLabels = 1
    ) =>
        Label_MessageTemplate.Create(
            new Model_MessageLabelContent(
                line1,
                line2,
                bottomLabel,
                bottomText,
                vendorName,
                isBoxCounted,
                boxName,
                labelNumber,
                totalLabels
            ),
            s_missingLogoPath
        );

    private static string TextOf(Model_LabelLayout layout, string name) =>
        layout
            .Elements.OfType<Model_LabelTextElement>()
            .Single(element => element.Name == name)
            .Text;

    [Fact]
    public void Create_ShouldUseASixByFourLandscapePageWithTheLogoHeader_WhenTheContentIsGiven()
    {
        var layout = CreateLayout();

        layout.Name.Should().Be("MTM Message Label");
        layout.Page.WidthMillimeters.Should().Be(152.4);
        layout.Page.HeightMillimeters.Should().Be(101.6);

        var logo = layout.Elements.OfType<Model_LabelImageElement>().Single();
        logo.Name.Should().Be("Image1");
        logo.ImagePath.Should().Be(s_missingLogoPath);
        TextOf(layout, "HeaderText").Should().Be("MATERIAL TAG");
    }

    [Fact]
    public void Create_ShouldUseOneLargeLine_WhenOnlyLine1IsGiven()
    {
        var layout = CreateLayout(line1: "TEST-HELLO");

        TextOf(layout, "MessageLargeText").Should().Be("TEST-HELLO");
        layout
            .Elements.OfType<Model_LabelTextElement>()
            .Should()
            .NotContain(element => element.Name == "MessageLine1" || element.Name == "MessageLine2");
    }

    [Fact]
    public void Create_ShouldUseTwoHalfLines_WhenLine2IsGiven()
    {
        var layout = CreateLayout(line1: "TEST-FIRST", line2: "TEST-SECOND");

        TextOf(layout, "MessageLine1").Should().Be("TEST-FIRST");
        TextOf(layout, "MessageLine2").Should().Be("TEST-SECOND");
        layout
            .Elements.OfType<Model_LabelTextElement>()
            .Should()
            .NotContain(element => element.Name == "MessageLargeText");
    }

    [Fact]
    public void Create_ShouldPrintTheCoCaptionAndNumber_WhenLine1ContainsCoPrefix()
    {
        var layout = CreateLayout(line1: "TEST-CO-12345", line2: "TEST-IGNORED");

        TextOf(layout, "MessageLine1").Should().Be("CO Number");
        TextOf(layout, "MessageLine2").Should().Be("TEST-CO-12345");
    }

    [Fact]
    public void Create_ShouldPrintTheWorkOrderCaptionAndNumber_WhenLine1ContainsWoPrefix()
    {
        var layout = CreateLayout(line1: "TEST-WO-987");

        TextOf(layout, "MessageLine1").Should().Be("Work Order Number");
        TextOf(layout, "MessageLine2").Should().Be("TEST-WO-987");
    }

    [Fact]
    public void Create_ShouldPrintTheBoxCountLine_WhenBoxCountIsOn()
    {
        var layout = CreateLayout(isBoxCounted: true, boxName: "TEST-BOX-A", labelNumber: 2, totalLabels: 5);

        TextOf(layout, "BoxCountText").Should().Be("TEST-BOX-A: 2 of 5");
    }

    [Fact]
    public void Create_ShouldOmitTheBoxCountLine_WhenBoxCountIsOff()
    {
        var layout = CreateLayout(isBoxCounted: false, boxName: "TEST-BOX-A", labelNumber: 2, totalLabels: 5);

        layout
            .Elements.OfType<Model_LabelTextElement>()
            .Should()
            .NotContain(element => element.Name == "BoxCountText");
    }

    [Fact]
    public void Create_ShouldPrintTheAttentionLine_WhenAttentionIsSelected()
    {
        var layout = CreateLayout(bottomLabel: "Attention", bottomText: "TEST-CALL-FIRST");

        TextOf(layout, "BottomText").Should().Be("Attention: TEST-CALL-FIRST");
        layout
            .Elements.OfType<Model_LabelTextElement>()
            .Should()
            .NotContain(element => element.Name == "VendorText");
    }

    [Fact]
    public void Create_ShouldDefaultTheAttentionCaption_WhenTheBottomLabelIsBlank()
    {
        var layout = CreateLayout(bottomText: "TEST-CALL-FIRST", bottomLabel: "  ");

        TextOf(layout, "BottomText").Should().Be("Attention: TEST-CALL-FIRST");
    }

    [Fact]
    public void Create_ShouldPrintThePoNumberAndVendor_WhenPurchaseOrderIsSelected()
    {
        var layout = CreateLayout(
            bottomLabel: "PO Number",
            bottomText: "PO-073464",
            vendorName: "TEST-VENDOR"
        );

        TextOf(layout, "BottomText").Should().Be("PO Number: PO-073464");
        TextOf(layout, "VendorText").Should().Be("Vendor: TEST-VENDOR");
    }

    [Fact]
    public void Create_ShouldPrintThePoNumberWithoutVendor_WhenVendorIsBlank()
    {
        var layout = CreateLayout(
            bottomLabel: "PO Number",
            bottomText: "073464",
            vendorName: "  "
        );

        TextOf(layout, "BottomText").Should().Be("PO Number: PO-073464");
        layout
            .Elements.OfType<Model_LabelTextElement>()
            .Should()
            .NotContain(element => element.Name == "VendorText");
    }

    [Fact]
    public void Create_ShouldOmitTheBottomLine_WhenBottomTextIsBlank()
    {
        var layout = CreateLayout(bottomLabel: "Attention", bottomText: "  ");

        layout
            .Elements.OfType<Model_LabelTextElement>()
            .Should()
            .NotContain(element => element.Name == "BottomText" || element.Name == "VendorText");
        layout
            .Elements.OfType<Model_LabelLineElement>()
            .Should()
            .NotContain(element => element.Name == "FooterDivider");
    }

    [Fact]
    public void Create_ShouldInkTheMessageAndHeader_WhenTheLabelIsRendered()
    {
        var layout = CreateLayout(line1: "TEST-MESSAGE", isBoxCounted: true, boxName: "TEST-BOX", bottomText: "TEST-ATTENTION");
        using var bitmap = Helper_LabelPageRenderer.Render(layout, 100f);
        var scale = 100f / 25.4f;

        CountDarkPixels(bitmap, 0, 0, bitmap.Width, (int)(21 * scale))
            .Should()
            .BeGreaterThan(500, "the header caption and rules must reach the sheet");
        CountDarkPixels(bitmap, 0, (int)(26 * scale), bitmap.Width, (int)(79 * scale))
            .Should()
            .BeGreaterThan(400, "the message type must reach the sheet");
        CountDarkPixels(bitmap, 0, (int)(84 * scale), bitmap.Width, (int)(97 * scale))
            .Should()
            .BeGreaterThan(150, "the footer lines must reach the sheet");
    }

    private static int CountDarkPixels(
        System.Drawing.Bitmap bitmap,
        int left,
        int top,
        int right,
        int bottom
    )
    {
        var count = 0;
        for (var y = top; y < bottom && y < bitmap.Height; y++)
        {
            for (var x = left; x < right && x < bitmap.Width; x++)
            {
                if (bitmap.GetPixel(x, y).R < 128)
                {
                    count++;
                }
            }
        }

        return count;
    }
}
