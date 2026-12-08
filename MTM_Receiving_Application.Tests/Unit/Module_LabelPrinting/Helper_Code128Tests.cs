using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_LabelPrinting.Services;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting;

public sealed class Helper_Code128Tests
{
    /// <summary>Code 128 start B, the symbol a subset B value opens with.</summary>
    private static readonly int[] s_startB = [2, 1, 1, 2, 1, 4];

    /// <summary>The stop symbol, the only 13-module pattern in the symbology.</summary>
    private static readonly int[] s_stop = [2, 3, 3, 1, 1, 1, 2];

    [Fact]
    public void Encode_ShouldProduceElevenModulesPerSymbolPlusTheStop_WhenTheValueIsNumeric()
    {
        var widths = Helper_Code128.Encode("961614");

        // One start symbol, six data symbols and one checksum symbol, then the 13-module stop.
        Helper_Code128.TotalModules(widths).Should().Be(((6 + 2) * 11) + 13);
    }

    [Fact]
    public void Encode_ShouldOpenWithStartB_WhenTheValueIsGiven()
    {
        var widths = Helper_Code128.Encode("961614");

        widths.Take(6).Should().Equal(s_startB);
    }

    [Fact]
    public void Encode_ShouldCloseWithTheStopPattern_WhenTheValueIsGiven()
    {
        var widths = Helper_Code128.Encode("961614");

        widths.TakeLast(7).Should().Equal(s_stop);
    }

    [Fact]
    public void Encode_ShouldCarryTheModulo103Checksum_WhenTheValueIsKnown()
    {
        // "A" is symbol 33, so the checksum is (104 + 33 * 1) mod 103 = 34.
        var widths = Helper_Code128.Encode("A");

        widths.Skip(6 + 6).Take(6).Should().Equal([1, 3, 1, 1, 2, 3]);
    }

    [Fact]
    public void Bars_ShouldAlternateFromTheFirstRun_WhenTheValueIsEncoded()
    {
        var widths = Helper_Code128.Encode("1250");
        var bars = Helper_Code128.Bars(widths);

        bars.Should().HaveCount((widths.Count + 1) / 2);
        bars[0].Offset.Should().Be(0);
        bars[1].Offset.Should().Be(widths[0] + widths[1]);
    }

    [Fact]
    public void Encode_ShouldThrow_WhenACharacterIsOutsideSubsetB()
    {
        var encode = () => Helper_Code128.Encode("961614\t");

        encode.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Sanitize_ShouldDropUnprintableCharacters_WhenTheValueCarriesThem()
    {
        Helper_Code128.Sanitize("96\t16\r\n14").Should().Be("961614");
    }

    [Fact]
    public void Sanitize_ShouldReturnEmpty_WhenTheValueIsMissing()
    {
        Helper_Code128.Sanitize(null).Should().BeEmpty();
        Helper_Code128.Sanitize("   ").Should().BeEmpty();
    }
}
