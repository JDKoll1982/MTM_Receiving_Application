using System;
using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_LabelPrinting.Services;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting;

public sealed class Helper_Code39Tests
{
    [Fact]
    public void Encode_ShouldWrapTheValueWithStartStopAndNarrowGaps_WhenTheValueIsGiven()
    {
        var widths = Helper_Code39.Encode("A");

        // Start *, gap, A, gap, stop * — each symbol is 6 narrow + 3 wide modules (15), gaps are 1.
        Helper_Code39.TotalModules(widths).Should().Be((15 + 1 + 15 + 1 + 15));
        widths.Count.Should().Be((3 * 9) + 2);
    }

    [Fact]
    public void Encode_ShouldEncodeALocationWithFiftyBars_WhenTheValueIsEightCharacters()
    {
        var widths = Helper_Code39.Encode("DC-E1-10");

        // Ten symbols (start, eight data characters, stop) each carry five bars.
        Helper_Code39.Bars(widths).Should().HaveCount(50);
    }

    [Fact]
    public void Encode_ShouldThrow_WhenACharacterIsOutsideTheCode39Set()
    {
        var encode = () => Helper_Code39.Encode("DC_E1");

        encode.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Sanitize_ShouldUppercaseAndDropUnsupportedCharacters_WhenTheValueCarriesThem()
    {
        Helper_Code39.Sanitize("dc-e1-10\t*!").Should().Be("DC-E1-10");
    }

    [Fact]
    public void Sanitize_ShouldReturnEmpty_WhenTheValueIsMissing()
    {
        Helper_Code39.Sanitize(null).Should().BeEmpty();
        Helper_Code39.Sanitize("   ").Should().BeEmpty();
    }

    [Fact]
    public void IsSupported_ShouldRefuseTheStartStopCharacter_WhenTestedAsData()
    {
        Helper_Code39.IsSupported('*').Should().BeFalse();
        Helper_Code39.IsSupported('D').Should().BeTrue();
        Helper_Code39.IsSupported('-').Should().BeTrue();
    }
}
