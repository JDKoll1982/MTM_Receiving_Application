using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.Receiving;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;
using MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.Labels.Fixtures;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.Labels;

/// <summary>
/// How many pages a job of tags makes and in what order: one page per tag, in the order the surface
/// supplied them, and a saved copies count of two taking each page twice without moving anything
/// (FR-024, FR-025).
/// </summary>
public sealed class LabelReceivingCopiesTests
{
    [Fact]
    public void Expand_ShouldKeepOnePagePerTagInOrder_WhenOneCopyIsAskedFor()
    {
        var pages = Layouts("A", "B", "C");

        var plan = Helper_PrintPagePlan.Expand(pages, null, 1);

        plan.Should().HaveCount(3);
        plan[0].Should().BeSameAs(pages[0]);
        plan[1].Should().BeSameAs(pages[1]);
        plan[2].Should().BeSameAs(pages[2]);
    }

    [Fact]
    public void Expand_ShouldTakeEachPageTwiceWithoutReordering_WhenTwoCopiesAreAskedFor()
    {
        var pages = Layouts("A", "B");

        var plan = Helper_PrintPagePlan.Expand(pages, null, 2);

        plan.Should().HaveCount(4);
        plan[0].Should().BeSameAs(pages[0]);
        plan[1].Should().BeSameAs(pages[0]);
        plan[2].Should().BeSameAs(pages[1]);
        plan[3].Should().BeSameAs(pages[1]);
    }

    [Fact]
    public void Expand_ShouldHoldTheCopiesAtFifty_WhenMoreAreAskedFor()
    {
        var pages = Layouts("A");

        var plan = Helper_PrintPagePlan.Expand(
            pages,
            null,
            Model_PrintSetup.MaximumCopies + 25
        );

        plan.Should().HaveCount(Model_PrintSetup.MaximumCopies);
    }

    [Fact]
    public void Expand_ShouldKeepOnlyTheChosenSpan_WhenTheOperatorAskedForPages()
    {
        var pages = Layouts("A", "B", "C", "D");

        var plan = Helper_PrintPagePlan.Expand(
            pages,
            new Model_PrintPageRange(Enum_PrintPageRangeKind.Custom, 2, 3),
            1
        );

        plan.Should().HaveCount(2);
        plan[0].Should().BeSameAs(pages[1]);
        plan[1].Should().BeSameAs(pages[2]);
    }

    private static IReadOnlyList<Model_LabelLayout> Layouts(params string[] partIds) =>
        partIds
            .Select(_ =>
                Label_ReceivingTemplate.Create(ReceivingSample.Tag(), ReceivingSample.MissingLogoPath)
            )
            .ToList();
}
