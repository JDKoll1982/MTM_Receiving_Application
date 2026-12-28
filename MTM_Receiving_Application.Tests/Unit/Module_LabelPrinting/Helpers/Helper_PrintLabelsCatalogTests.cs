using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_LabelPrinting.Helpers;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.Helpers;

public sealed class Helper_PrintLabelsCatalogTests
{
    [Fact]
    public void CreatePanels_ShouldReturnFivePanelsInOrder_WhenCalled()
    {
        var panels = Helper_PrintLabelsCatalog.CreatePanels();

        panels
            .Select(panel => panel.Title)
            .Should()
            .Equal(
                "Location Labels",
                "Saved & Reprint",
                "Reporting",
                "Analysis",
                "Utilities"
            );
    }

    [Fact]
    public void CreatePanels_ShouldIncludeEveryRequiredItemTitle_WhenCalled()
    {
        var allItems = Helper_PrintLabelsCatalog
            .CreatePanels()
            .SelectMany(panel => panel.Items)
            .Select(item => item.Title)
            .ToList();

        allItems
            .Should()
            .Contain(
                (string[])[
                    "Rack Label",
                    "Home Location Label",
                    "Die Location Label",
                    "Print Saved Labels (Receiving)",
                    "Print Saved Labels (Non-Inventoried)",
                    "Reprint Labels",
                    "End of Day Report",
                    "Delivery Schedule",
                    "Receiving Analytics",
                    "Stock & Supply Report (Part Dossier)",
                    "Stock & Supply Transaction Sheet",
                    "Heat / Lot Management Report",
                    "Non-Inventoried Book",
                    "Message Label",
                ]
            );
        allItems.Should().HaveCount(14);
    }

    [Fact]
    public void CreatePanels_ShouldExcludeLookupAndExcludedTools_WhenCalled()
    {
        var panels = Helper_PrintLabelsCatalog.CreatePanels();

        panels.Select(panel => panel.Title).Should().NotContain("Lookup");
        panels
            .Select(panel => panel.Title)
            .Should()
            .NotContain((string[])["Receiving Labels", "Non-Inventoried Labels", "Volvo Labels"]);
        panels
            .SelectMany(panel => panel.Items)
            .Select(item => item.Title)
            .Should()
            .NotContain("Outside Service History");
        panels
            .SelectMany(panel => panel.Items)
            .Select(item => item.Title)
            .Should()
            .NotContain("PO Line Spec Search");
    }

    [Fact]
    public void CreatePanels_ShouldReturnFreshItemInstances_WhenCalledTwice()
    {
        var first = Helper_PrintLabelsCatalog.CreatePanels();
        var second = Helper_PrintLabelsCatalog.CreatePanels();

        first[0].Items[0].Should().NotBeSameAs(second[0].Items[0]);
        first[1].Items[0].Should().NotBeSameAs(second[1].Items[0]);
    }

    [Fact]
    public void CreatePanels_ShouldMapEveryItemToItsPackagedArtwork_WhenCalled()
    {
        var items = Helper_PrintLabelsCatalog
            .CreatePanels()
            .SelectMany(panel => panel.Items)
            .ToList();

        items
            .Select(item => item.Key)
            .Should()
            .Equal(
                "rack-label",
                "home-location-label",
                "die-location-label",
                "print-saved-labels-receiving",
                "print-saved-labels-dunnage",
                "reprint-labels",
                "end-of-day-report",
                "delivery-schedule",
                "receiving-analytics",
                "part-dossier",
                "transaction-sheet",
                "message-label",
                "heat-lot-report",
                "non-inventoried-book"
            );
        items.Select(item => item.Key).Should().OnlyHaveUniqueItems();
        items
            .Select(item => item.ArtworkUri)
            .Should()
            .Equal(
                items.Select(item =>
                    $"ms-appx:///Assets/Icons/PrintLabels/{item.Key}.png"
                )
            );
    }
}
