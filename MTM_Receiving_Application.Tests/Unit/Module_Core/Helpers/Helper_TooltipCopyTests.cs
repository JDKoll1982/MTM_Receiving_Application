using FluentAssertions;
using MTM_Receiving_Application.Module_Core.Helpers;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Core.Helpers;

public sealed class Helper_TooltipCopyTests
{
    [Theory]
    [InlineData("make Guided my default", "Set Guided as my default.")]
    [InlineData("make By Receiver my default", "Set By Receiver as my default.")]
    [InlineData(
        "Fill blank heat numbers from rows above",
        "Fill blank heat/lot numbers using the rows above."
    )]
    public void NormalizeLegacyDefault_ShouldReturnCorrectedCopy_WhenTheStoredValueIsALegacyDefault(
        string storedValue,
        string expected
    )
    {
        Helper_TooltipCopy.NormalizeLegacyDefault(storedValue).Should().Be(expected);
    }

    [Fact]
    public void NormalizeLegacyDefault_ShouldReturnTheOriginalValue_WhenTheValueIsCustomOrEmpty()
    {
        Helper_TooltipCopy.NormalizeLegacyDefault("Make Guided my default mode.").Should().Be(
            "Make Guided my default mode."
        );
        Helper_TooltipCopy.NormalizeLegacyDefault(string.Empty).Should().BeEmpty();
    }
}
