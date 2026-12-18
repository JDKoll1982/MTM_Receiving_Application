using System;
using System.IO;
using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.Raffle;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_LabelPrinting.Services;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.Labels;

public sealed class LabelRaffleTemplateTests
{
    private static readonly string s_missingLogoPath = Path.Combine(
        Path.GetTempPath(),
        "mtm-label-tests",
        "no-logo.png"
    );

    private static readonly string s_missingGiftPath = Path.Combine(
        Path.GetTempPath(),
        "mtm-label-tests",
        "no-gift.png"
    );

    private static Model_LabelLayout CreateLayout() => CreateLayout(Sample());

    private static Model_LabelLayout CreateLayout(Model_DunnageLabelContent content) =>
        Label_RaffleTemplate.Create(content, s_missingLogoPath, s_missingGiftPath);

    private static string TextOf(Model_LabelLayout layout, string name) =>
        layout
            .Elements.OfType<Model_LabelTextElement>()
            .Single(element => element.Name == name)
            .Text;

    [Fact]
    public void Create_ShouldUseTheSixByFourSheetWithLogoHeaderAndGiftGraphic_WhenContentIsGiven()
    {
        var layout = CreateLayout();

        layout.Name.Should().Be("MTM Raffle Label");
        layout.Page.WidthMillimeters.Should().Be(152.4);
        layout.Page.HeightMillimeters.Should().Be(101.6);
        TextOf(layout, "HeaderText").Should().Be("RAFFLE PRIZE");

        var images = layout.Elements.OfType<Model_LabelImageElement>().ToList();
        images.Should().HaveCount(2);
        images.Single(element => element.Name == "Image1").ImagePath.Should().Be(s_missingLogoPath);
        images.Single(element => element.Name == "Image2").ImagePath.Should().Be(s_missingGiftPath);
    }

    [Fact]
    public void Create_ShouldPrintTheItemPoReceiverDateAndQuantity_WhenContentIsGiven()
    {
        var layout = CreateLayout();

        TextOf(layout, "ItemText").Should().Be("Stanley Quencher - Green");
        TextOf(layout, "QuantityText").Should().Be("Pieces: 1");
        TextOf(layout, "PurchaseOrderText").Should().Be("PO-073769");
        TextOf(layout, "ReceivedByText").Should().Be("6229");
        TextOf(layout, "DateText").Should().Be("12/18/2026 10:41:12 AM");
        TextOf(layout, "FooterText").Should().Be("RAFFLE PRIZE  -  NO INVENTORY REQUIRED");
    }

    [Fact]
    public void Create_ShouldNotPrintAnyUdcLines_WhenContentCarriesUdcSlots()
    {
        var layout = CreateLayout(
            Sample() with
            {
                Udcs =
                (Model_DunnageUdc[])[
                    new(1, "UDC1", string.Empty),
                    new(2, "Customer", "TEST-CUSTOMER"),
                    new(3, "Quantity Type", "Pieces"),
                ],
            }
        );

        layout
            .Elements.OfType<Model_LabelTextElement>()
            .Should()
            .NotContain(element => element.Text.Contains("UDC", StringComparison.OrdinalIgnoreCase));
        layout.Elements.Select(element => element.Name).Should().NotContain("UDC1 Textbox");
    }

    [Fact]
    public void Create_ShouldPrintCustomerSuppliedWithoutPoPrefix_WhenPoIsAlternative()
    {
        var layout = CreateLayout(Sample() with { PoNumber = "Customer Supplied" });

        TextOf(layout, "PurchaseOrderText").Should().Be("Customer Supplied");
    }

    [Theory]
    [InlineData("Raffle", true)]
    [InlineData(" raffle ", true)]
    [InlineData("Plastic Dunnage", false)]
    [InlineData("", false)]
    public void IsRaffle_ShouldMatchTheRaffleTypeIgnoringCaseAndWhitespace_WhenTypeIsGiven(
        string typeName,
        bool expected
    )
    {
        var content = Sample() with { DunnageTypeName = typeName };

        Label_RaffleTemplate.IsRaffle(content).Should().Be(expected);
    }

    [Fact]
    public void Create_ShouldInkTheItemDetailsAndFooter_WhenTheLabelIsRendered()
    {
        var layout = CreateLayout();
        using var bitmap = Helper_LabelPageRenderer.Render(layout, 100f);
        var scale = 100f / 25.4f;

        CountDarkPixels(bitmap, 0, (int)(24 * scale), bitmap.Width, (int)(49 * scale))
            .Should()
            .BeGreaterThan(400, "the item text must reach the sheet");
        CountDarkPixels(bitmap, 0, (int)(53 * scale), bitmap.Width, (int)(84 * scale))
            .Should()
            .BeGreaterThan(250, "the PO, receiver and date text must reach the sheet");
        CountDarkPixels(bitmap, 0, (int)(86 * scale), bitmap.Width, (int)(96 * scale))
            .Should()
            .BeGreaterThan(100, "the footer rule and caption must reach the sheet");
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

    private static Model_DunnageLabelContent Sample() =>
        new()
        {
            PartId = "Stanley Quencher - Green",
            DunnageTypeName = "Raffle",
            Quantity = 1m,
            QuantityTypeName = "Pieces",
            PoNumber = "PO-073769",
            CreatedAt = new DateTime(2026, 12, 18, 10, 41, 12),
            EmployeeNumber = 6229,
            Location = "RECV",
            LabelSequence = 1,
            LabelTotal = 1,
            PartInventoryStatus = "Not Inventoried",
        };
}
