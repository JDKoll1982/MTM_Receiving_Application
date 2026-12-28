using System.Collections.Generic;
using System.Linq;
using System.Text;
using FluentAssertions;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.Printing;

/// <summary>
/// Reads the printer driver's Favorite Setting records without relying on a favorite's name: the
/// driver's order list names them and each record supplies its own values.
/// </summary>
public sealed class Helper_PrinterFavoriteSettingsTests
{
    [Fact]
    public void ParseFavoriteData_ShouldReturnOfferedOrderWithDefaults_WhenRecordsSpanChunks()
    {
        var first = BuildRecord(
            "First Favorite",
            @"Tray 2\r\nThick 3",
            "nOrientation=2",
            "nPhysPaperSize=1",
            "nDefaultSource=258",
            "nMediaType=268",
            "nDuplex=1"
        );
        var second = BuildRecord(
            "Second Favorite",
            "Tray 1",
            "nDefaultSource=257"
        );
        var data = first.Concat(second).ToArray();
        var split = data.Length / 2;
        var combined = Helper_PrinterFavoriteSettings.CombineChunks(
            new List<(int Index, byte[] Data)>
            {
                (3, data[split..]),
                (1, data[..split]),
            }
        );

        var favorites = Helper_PrinterFavoriteSettings.ParseFavoriteData(
            combined,
            (string[])["Second Favorite", "Missing Favorite", "First Favorite", "First Favorite"]
        );

        favorites.Select(item => item.Name)
            .Should()
            .Equal("Default Setting", "Second Favorite", "First Favorite");
        favorites[0].IsDefault.Should().BeTrue();
        favorites[1].Orientation.Should().Be(1);
        favorites[1].PaperSource.Should().Be(257);
        favorites[1].MediaType.Should().Be(256u);
        favorites[1].Duplex.Should().Be(2);
        favorites[2].Orientation.Should().Be(2);
        favorites[2].PaperSize.Should().Be(1);
        favorites[2].PaperSource.Should().Be(258);
        favorites[2].MediaType.Should().Be(268u);
        favorites[2].Duplex.Should().Be(1);
        favorites[2].Summary.Should().Be("Tray 2 · Thick 3");
    }

    [Fact]
    public void ParseFavoriteData_ShouldUseCommentOrientation_WhenOemDevOrientationDisagrees()
    {
        var portrait = BuildRecord(
            "Tray1 Plain",
            @"Tray 1\r\nPlain Paper\r\nPortrait\r\n1 Sided",
            "nOrientation=2",
            "nPhysPaperSize=1",
            "nDefaultSource=257"
        );
        var landscape = BuildRecord(
            "Tray1 Landscape",
            @"Tray 1\r\nPlain Paper\r\nLandscape\r\n1 Sided",
            "nPhysPaperSize=1",
            "nDefaultSource=257"
        );

        var favorites = Helper_PrinterFavoriteSettings.ParseFavoriteData(
            portrait.Concat(landscape).ToArray(),
            (string[])["Tray1 Plain", "Tray1 Landscape"]
        );

        favorites[1].Orientation.Should().Be(1);
        favorites[2].Orientation.Should().Be(2);
    }

    [Fact]
    public void CombineChunks_ShouldJoinByIndex_WhenChunksArriveOutOfOrder()
    {
        var chunks = new List<(int Index, byte[] Data)>
        {
            (3, [3]),
            (1, [1]),
            (2, [2]),
        };

        Helper_PrinterFavoriteSettings.CombineChunks(chunks).Should().Equal((byte[])[1, 2, 3]);
    }

    [Fact]
    public void Summary_ShouldJoinLinesOnOneLine_WhenCommentHoldsEscapedNewlines()
    {
        new Model_PrinterFavoriteSetting(
            "Favorite",
            @"Tray 2\r\nThick 3\r\n Landscape "
        )
            .Summary.Should()
            .Be("Tray 2 · Thick 3 · Landscape");
    }

    private static byte[] BuildRecord(string name, string comment, params string[] oemDevLines)
    {
        var text =
            $"name=\"{name}\"\r\ncomment=\"{comment}\"\r\n[OEMDEV]\r\n"
            + string.Join("\r\n", oemDevLines)
            + "\r\n[Overlay]\r\n";
        var textBytes = Encoding.Unicode.GetBytes(text);
        var record = new byte[8 + textBytes.Length];
        Encoding.ASCII.GetBytes("KMES").CopyTo(record, 0);
        System.BitConverter.GetBytes(4).CopyTo(record, 4);
        textBytes.CopyTo(record, 8);
        return record;
    }
}
