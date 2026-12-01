using FluentAssertions;
using MTM_Receiving_Application.Module_Receiving.Helpers;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.Helpers;

public class Helper_ReceivingPoNumberTests
{
    [Theory]
    [InlineData("64489", "PO-064489")]
    [InlineData("064489", "PO-064489")]
    [InlineData("PO-64489", "PO-064489")]
    [InlineData("po-64489", "PO-064489")]
    [InlineData("PO64489", "PO-064489")]
    [InlineData("64489B", "PO-064489B")]
    [InlineData("64489b", "PO-064489B")]
    [InlineData("PO-64489B", "PO-064489B")]
    [InlineData("  64489  ", "PO-064489")]
    public void FormatCanonical_ShouldZeroPadAndNormaliseThePrefix_WhenTheInputIsRecognised(
        string input,
        string expected
    )
    {
        Helper_ReceivingPoNumber.FormatCanonical(input).Should().Be(expected);
    }

    [Theory]
    [InlineData("ABC-123")]
    [InlineData("1234567")]
    [InlineData("PO-")]
    [InlineData("PO")]
    public void FormatCanonical_ShouldReturnTheTrimmedInput_WhenTheShapeIsNotRecognised(
        string input
    )
    {
        Helper_ReceivingPoNumber.FormatCanonical(input).Should().Be(input);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void FormatCanonical_ShouldReturnEmpty_WhenTheInputIsBlank(string? input)
    {
        Helper_ReceivingPoNumber.FormatCanonical(input).Should().BeEmpty();
    }
}
