using System;
using System.Text;
using FluentAssertions;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.Printing;

/// <summary>
/// Applies a Favorite Setting's orientation, tray, media type and duplex to a private copy of a
/// KONICA MINOLTA Universal PS <c>DEVMODE</c> block and keeps the driver's additive checksum in step.
/// </summary>
public sealed class Helper_PrinterDevModeTests
{
    private const int PublicSizeOffset = 68;
    private const int PublicDriverExtraOffset = 70;
    private const int PublicOrientationOffset = 76;
    private const int PublicSourceOffset = 88;
    private const int PublicDuplexOffset = 94;
    private const int PublicMediaTypeOffset = 196;
    private const int PrivateChecksumOffset = 1200;
    private const int PrivateOrientationOffset = 1264;
    private const int PrivateSourceOffset = 1320;
    private const int PrivateMediaTypeOffset = 1322;
    private const int PrivateDuplexOffset = 4180;
    private const int BlockLength = 4300;

    [Fact]
    public void PatchKonicaFavorite_ShouldWriteFieldsAndChecksum_WhenBlockHasKonicaSignature()
    {
        var block = BuildKonicaBlock();

        var applied = Helper_PrinterDevMode.PatchKonicaFavorite(
            block,
            new Model_PrinterFavoriteSetting(
                "Tray 2 Thick 3",
                Orientation: 2,
                PaperSource: 258,
                MediaType: 268,
                Duplex: 1
            )
        );

        applied.Should().BeTrue();
        BitConverter.ToInt16(block, PublicOrientationOffset).Should().Be(2);
        BitConverter.ToInt16(block, PublicSourceOffset).Should().Be(258);
        BitConverter.ToUInt32(block, PublicMediaTypeOffset).Should().Be(268u);
        BitConverter.ToInt16(block, PublicDuplexOffset).Should().Be(1);
        BitConverter.ToUInt16(block, PrivateOrientationOffset).Should().Be(2);
        BitConverter.ToUInt16(block, PrivateSourceOffset).Should().Be(258);
        BitConverter.ToUInt16(block, PrivateMediaTypeOffset).Should().Be(268);
        BitConverter.ToUInt16(block, PrivateDuplexOffset).Should().Be(1);
        BitConverter.ToUInt32(block, PrivateChecksumOffset).Should().Be(0x001C011Bu);
    }

    [Fact]
    public void PatchKonicaFavorite_ShouldRefuseTheBlock_WhenSignatureIsNotKonica()
    {
        var block = BuildKonicaBlock();
        Encoding.ASCII.GetBytes("        ").CopyTo(block, 220);

        Helper_PrinterDevMode
            .PatchKonicaFavorite(block, new Model_PrinterFavoriteSetting("Any", PaperSource: 258))
            .Should()
            .BeFalse();
        BitConverter.ToInt16(block, PublicSourceOffset).Should().Be(7);
    }

    private static byte[] BuildKonicaBlock()
    {
        var block = new byte[BlockLength];
        BitConverter.GetBytes((short)220).CopyTo(block, PublicSizeOffset);
        BitConverter.GetBytes((short)(BlockLength - 220)).CopyTo(block, PublicDriverExtraOffset);
        BitConverter.GetBytes((short)1).CopyTo(block, PublicOrientationOffset);
        BitConverter.GetBytes((short)7).CopyTo(block, PublicSourceOffset);
        BitConverter.GetBytes((short)2).CopyTo(block, PublicDuplexOffset);
        BitConverter.GetBytes(256u).CopyTo(block, PublicMediaTypeOffset);
        BitConverter.GetBytes(0x00100020u).CopyTo(block, PrivateChecksumOffset);
        BitConverter.GetBytes((ushort)1).CopyTo(block, PrivateOrientationOffset);
        BitConverter.GetBytes((ushort)7).CopyTo(block, PrivateSourceOffset);
        BitConverter.GetBytes((ushort)256).CopyTo(block, PrivateMediaTypeOffset);
        BitConverter.GetBytes((ushort)2).CopyTo(block, PrivateDuplexOffset);
        Encoding.ASCII.GetBytes("UPD_OWN").CopyTo(block, 220);
        return block;
    }
}
