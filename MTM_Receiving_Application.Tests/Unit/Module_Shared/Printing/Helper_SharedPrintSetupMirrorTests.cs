using System;
using System.IO;
using System.Threading.Tasks;
using FluentAssertions;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.Printing;

/// <summary>
/// The local mirror is a cache, not a store of record: it must round-trip one entry per operator and
/// print type, keep operators apart, and never throw on a file it cannot read (FR-037, FR-045).
/// </summary>
[Collection("print-setup-mirror")]
public sealed class Helper_SharedPrintSetupMirrorTests : IDisposable
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(),
        "mtm-print-mirror-" + Guid.NewGuid().ToString("N")
    );

    public Helper_SharedPrintSetupMirrorTests() =>
        Helper_SharedPrintSetupMirror.SetDirectoryPath(_directory);

    [Fact]
    public async Task ReadAsync_ShouldReturnTheSetupThatWasWritten_WhenTheSameOperatorAsksAgain()
    {
        await Helper_SharedPrintSetupMirror.WriteAsync(
            6229,
            PrintTypeCatalog.NormalLabelsKey,
            new Model_PrintSetup { PrinterName = "Receiving Printer", Copies = 2 }
        );

        var read = await Helper_SharedPrintSetupMirror.ReadAsync(
            6229,
            PrintTypeCatalog.NormalLabelsKey
        );

        read.Should().NotBeNull();
        read!.PrinterName.Should().Be("Receiving Printer");
        read.Copies.Should().Be(2);
    }

    [Fact]
    public async Task ReadAsync_ShouldKeepOperatorsApart_WhenTwoOperatorsUseOnePrintType()
    {
        await Helper_SharedPrintSetupMirror.WriteAsync(
            6229,
            PrintTypeCatalog.NormalLabelsKey,
            new Model_PrintSetup { PrinterName = "Tag Printer" }
        );
        await Helper_SharedPrintSetupMirror.WriteAsync(
            7001,
            PrintTypeCatalog.NormalLabelsKey,
            new Model_PrintSetup { PrinterName = "Mini Printer" }
        );

        (await Helper_SharedPrintSetupMirror.ReadAsync(6229, PrintTypeCatalog.NormalLabelsKey))!
            .PrinterName.Should()
            .Be("Tag Printer");
        (await Helper_SharedPrintSetupMirror.ReadAsync(7001, PrintTypeCatalog.NormalLabelsKey))!
            .PrinterName.Should()
            .Be("Mini Printer");
    }

    [Fact]
    public async Task ReadAsync_ShouldReturnNull_WhenNothingWasWritten()
    {
        var read = await Helper_SharedPrintSetupMirror.ReadAsync(
            6229,
            PrintTypeCatalog.MiniLabelsKey
        );

        read.Should().BeNull();
    }

    [Fact]
    public async Task ReadAsync_ShouldReturnNull_WhenTheFileCannotBeReadAsASetup()
    {
        Directory.CreateDirectory(_directory);
        await File.WriteAllTextAsync(Helper_SharedPrintSetupMirror.FilePath, "{ this is not json");

        var read = await Helper_SharedPrintSetupMirror.ReadAsync(
            6229,
            PrintTypeCatalog.NormalLabelsKey
        );

        read.Should().BeNull("an unreadable mirror is the same as no mirror at all");
    }

    public void Dispose()
    {
        Helper_SharedPrintSetupMirror.SetDirectoryPath(null);

        try
        {
            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, recursive: true);
            }
        }
        catch (IOException)
        {
            // A scratch folder that will not delete is not a test failure.
        }
    }
}
