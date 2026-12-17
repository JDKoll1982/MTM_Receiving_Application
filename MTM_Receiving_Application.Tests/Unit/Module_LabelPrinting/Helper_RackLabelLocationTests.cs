using FluentAssertions;
using MTM_Receiving_Application.Module_LabelPrinting.Services;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting;

public sealed class Helper_RackLabelLocationTests
{
    [Fact]
    public void Normalize_ShouldProduceTheCanonicalLocation_WhenTheInputIsCompact()
    {
        Helper_RackLabelLocation.Normalize("dce110").Should().Be("DC-E1-10");
        Helper_RackLabelLocation.Normalize("  dc-e1-10 ").Should().Be("DC-E1-10");
        Helper_RackLabelLocation.Normalize(" ").Should().BeEmpty();
    }

    [Fact]
    public void TryBuildRange_ShouldExpandEveryNumberInOrder_WhenTheBoundsShareAPrefix()
    {
        var plan = Helper_RackLabelLocation.TryBuildRange("DC-E1-10", "DC-E1-12", out var error);

        error.Should().BeNull();
        plan.Should().NotBeNull();
        plan!.WasSwapped.Should().BeFalse();
        plan.StartLocation.Should().Be("DC-E1-10");
        plan.StopLocation.Should().Be("DC-E1-12");
        plan.Locations.Should().Equal("DC-E1-10", "DC-E1-11", "DC-E1-12");
    }

    [Fact]
    public void TryBuildRange_ShouldSwapTheBounds_WhenStopIsBeforeStart()
    {
        var plan = Helper_RackLabelLocation.TryBuildRange("dc-e1-12", "DC-E1-10", out var error);

        error.Should().BeNull();
        plan.Should().NotBeNull();
        plan!.WasSwapped.Should().BeTrue();
        plan.StartLocation.Should().Be("DC-E1-10");
        plan.StopLocation.Should().Be("DC-E1-12");
        plan.Locations.Should().Equal("DC-E1-10", "DC-E1-11", "DC-E1-12");
    }

    [Fact]
    public void TryBuildRange_ShouldRefuseDifferentPrefixes_WhenTheBoundsDoNotMatch()
    {
        var plan = Helper_RackLabelLocation.TryBuildRange("DC-E1-10", "DC-E2-12", out var error);

        plan.Should().BeNull();
        error.Should().Contain("same rack, bay and height");
    }

    [Fact]
    public void TryBuildRange_ShouldRefuseMoreThanNinetyNineLabels_WhenTheRangeIsTooWide()
    {
        var plan = Helper_RackLabelLocation.TryBuildRange("DC-E1-00", "DC-E1-99", out var error);

        plan.Should().BeNull();
        error.Should().Contain("99");
    }

    [Fact]
    public void TryBuildRange_ShouldRefuseANumberTooLongToBeARangeEnd_WhenTheInputHasThreeDigits()
    {
        var plan = Helper_RackLabelLocation.TryBuildRange("DC-E1-100", "DC-E1-102", out var error);

        plan.Should().BeNull();
        error.Should().Contain("1–2 digit");
    }

    [Fact]
    public void ArrowFor_ShouldReturnTheMatchingDirection_WhenTheRackHeightDigitIsOneOrZero()
    {
        Helper_RackLabelLocation.ArrowFor("DC-E1-10").Should().Be("\u2191");
        Helper_RackLabelLocation.ArrowFor("DC-E0-10").Should().Be("\u2193");
    }

    [Fact]
    public void ArrowFor_ShouldReturnNoArrow_WhenTheMiddleSegmentHasNoZeroOrOne()
    {
        Helper_RackLabelLocation.ArrowFor("DC-E2-10").Should().BeEmpty();
        Helper_RackLabelLocation.ArrowFor("R-04").Should().BeEmpty();
        Helper_RackLabelLocation.ArrowFor("").Should().BeEmpty();
    }
}
