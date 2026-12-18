using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_LabelPrinting.Helpers;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.Helpers;

public sealed class Helper_PrintLabelsCatalogTests
{
    [Fact]
    public void CreatePanels_ShouldReturnEightPanelsInOrder_WhenCalled()
    {
        var panels = Helper_PrintLabelsCatalog.CreatePanels();

        panels
            .Select(panel => panel.Title)
            .Should()
            .Equal(
                "Receiving Labels",
                "Non-Inventoried Labels",
                "Volvo Labels",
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
                    "Receiving Label",
                    "Mini Receiving Label",
                    "Master Receiving Label",
                    "Lot Code Cards",
                    "Blank Labels",
                    "Non-Inventoried Label",
                    "Mini Non-Inventoried Label",
                    "Master Non-Inventoried Label",
                    "Mini Part Labels",
                    "Volvo Label",
                    "Master Volvo Label",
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
                ]
            );
        allItems.Should().HaveCount(24);
    }

    [Fact]
    public void CreatePanels_ShouldExcludeLookupAndExcludedTools_WhenCalled()
    {
        var panels = Helper_PrintLabelsCatalog.CreatePanels();

        panels.Select(panel => panel.Title).Should().NotContain("Lookup");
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
}
