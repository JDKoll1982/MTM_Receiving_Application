using System.Threading.Tasks;
using FluentAssertions;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.ViewModels;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.ViewModels;

/// <summary>
/// A custom range whose last page precedes its first, or runs past the count, is refused with the reason,
/// and nothing is sent (FR-009, FR-018).
/// </summary>
public sealed class ViewModel_Shared_PrintPreviewRangeTests
{
    [Fact]
    public void FindRangeRefusal_ShouldAllowTheWholeJob_WhenTheRangeIsAllPages()
    {
        ViewModel_Shared_PrintPreviewTests
            .CreatePreview(pageCount: 3)
            .FindRangeRefusal()
            .Should()
            .BeNull();
    }

    [Fact]
    public void FindRangeRefusal_ShouldNameTheOrder_WhenTheLastPagePrecedesTheFirst()
    {
        var preview = ViewModel_Shared_PrintPreviewTests.CreatePreview(pageCount: 3);
        preview.PageRange = new Model_PrintPageRange(Enum_PrintPageRangeKind.Custom, 3, 1);

        preview.FindRangeRefusal().Should().Contain("last page");
    }

    [Fact]
    public void FindRangeRefusal_ShouldNameTheCount_WhenTheLastPageRunsPastTheJob()
    {
        var preview = ViewModel_Shared_PrintPreviewTests.CreatePreview(pageCount: 3);
        preview.PageRange = new Model_PrintPageRange(Enum_PrintPageRangeKind.Custom, 1, 9);

        preview.FindRangeRefusal().Should().Contain("page").And.Contain("3");
    }

    [Fact]
    public async Task PrintAsync_ShouldRefuseToSend_WhenTheCustomRangeIsNotUsable()
    {
        var preview = ViewModel_Shared_PrintPreviewTests.CreatePreview(pageCount: 3);
        preview.PageRange = new Model_PrintPageRange(Enum_PrintPageRangeKind.Custom, 3, 1);

        await preview.PrintAsync();

        preview.WasPrinted.Should().BeFalse("a range that cannot be honoured sends nothing");
        preview.ResultText.Should().Contain("last page");
    }

    [Fact]
    public void Includes_ShouldKeepOnlyTheSpan_WhenTheRangeIsCustom()
    {
        var range = new Model_PrintPageRange(Enum_PrintPageRangeKind.Custom, 2, 3);

        range.Includes(1, 4).Should().BeFalse();
        range.Includes(2, 4).Should().BeTrue();
        range.Includes(3, 4).Should().BeTrue();
        range.Includes(4, 4).Should().BeFalse();
    }

    [Fact]
    public void Includes_ShouldKeepOnlyTheShownPage_WhenTheRangeIsOnePage()
    {
        var range = new Model_PrintPageRange(Enum_PrintPageRangeKind.Current, 2, 2);

        range.Includes(2, 3).Should().BeTrue();
        range.Includes(1, 3).Should().BeFalse();
        range.Includes(3, 3).Should().BeFalse();
    }

    [Fact]
    public void Includes_ShouldKeepEveryPage_WhenTheRangeIsAllPages()
    {
        var range = new Model_PrintPageRange();

        range.Includes(1, 9).Should().BeTrue();
        range.Includes(9, 9).Should().BeTrue();
    }
}
