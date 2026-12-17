using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Settings;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.Printing;

/// <summary>
/// The print-type catalogue is the one definition every surface, settings screen and test reads, so its
/// three keys and three display names are asserted rather than assumed (FR-033, FR-034, FR-035).
/// </summary>
public sealed class PrintTypeCatalogTests
{
    [Fact]
    public void All_ShouldHoldTheFourDisplayNamesVerbatim_WhenReadFromTheCatalogue()
    {
        PrintTypeCatalog
            .All.Select(definition => definition.DisplayName)
            .Should()
            .BeEquivalentTo("normal labels", "mini labels", "rack labels", "normal print paper");
    }

    [Fact]
    public void All_ShouldHoldDistinctKeys_WhenReadFromTheCatalogue()
    {
        var keys = PrintTypeCatalog.All.Select(definition => definition.Key).ToList();

        keys.Should().OnlyHaveUniqueItems();
        keys.Should()
            .BeEquivalentTo("normal-labels", "mini-labels", "rack-labels", "normal-print-paper");
    }

    [Fact]
    public void GetRackLabels_ShouldReportNoTrayAndALabelShape_WhenTheRackTypeIsRead()
    {
        var rackLabels = PrintTypeCatalog.Get(PrintTypeCatalog.RackLabelsKey);

        rackLabels.UsesTray.Should().BeFalse("the rack label prints on the Zebra without a tray");
        rackLabels.Shape.Should().Be(Enum_PrintTypeShape.Label);
        rackLabels.DisplayName.Should().Be("rack labels");
    }

    [Fact]
    public void GetMiniLabels_ShouldReportNoTrayAndALabelShape_WhenTheZebraTypeIsRead()
    {
        var miniLabels = PrintTypeCatalog.Get(PrintTypeCatalog.MiniLabelsKey);

        miniLabels.UsesTray.Should().BeFalse("the Zebra type ignores a saved tray rather than checking it");
        miniLabels.Shape.Should().Be(Enum_PrintTypeShape.Label);
        miniLabels.DisplayName.Should().Be("mini labels");
    }

    [Fact]
    public void All_ShouldHoldALabelShape_WhenTheTypePrintsLabels()
    {
        PrintTypeCatalog
            .Get(PrintTypeCatalog.NormalLabelsKey)
            .Shape.Should()
            .Be(Enum_PrintTypeShape.Label);

        PrintTypeCatalog
            .Get(PrintTypeCatalog.NormalPrintPaperKey)
            .Shape.Should()
            .Be(Enum_PrintTypeShape.Table);
    }

    [Fact]
    public void All_ShouldHoldFiftyCopiesAsTheCeiling_WhenAnyTypeIsRead()
    {
        PrintTypeCatalog
            .All.Should()
            .OnlyContain(definition => definition.MaximumCopies == 50 && definition.DefaultCopies == 1);
    }

    [Fact]
    public void Get_ShouldThrow_WhenTheKeyIsUnknown()
    {
        var act = () => PrintTypeCatalog.Get("no-such-print-type");

        act.Should().Throw<System.ArgumentException>();
    }

    [Fact]
    public void TryGet_ShouldReturnFalseAndNoDefinition_WhenTheKeyIsUnknown()
    {
        var found = PrintTypeCatalog.TryGet("no-such-print-type", out var definition);

        found.Should().BeFalse();
        definition.Should().BeNull();
    }
}
