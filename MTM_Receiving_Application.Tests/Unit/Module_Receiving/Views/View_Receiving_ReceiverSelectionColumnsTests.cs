using System;
using System.IO;
using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;
using MTM_Receiving_Application.Module_Receiving.Settings;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.Views;

public sealed class View_Receiving_ReceiverSelectionColumnsTests
{
    private static readonly string[] s_headerNames =
    [
        "HeaderReceiverNumber",
        "HeaderPoNumber",
        "HeaderLineNumber",
        "HeaderPartNumber",
        "HeaderVendor",
        "HeaderLocationReceivedTo",
        "HeaderQtyReceived",
        "HeaderQtyOrdered",
        "HeaderQtyRemaining",
        "HeaderAvgPerPackage",
        "HeaderEstRemaining",
    ];

    private static readonly string[] s_columnKeys =
    [
        ReceivingSettingsKeys.ReceiverSelection.ColumnReceiverNumber,
        ReceivingSettingsKeys.ReceiverSelection.ColumnPoNumber,
        ReceivingSettingsKeys.ReceiverSelection.ColumnLineNumber,
        ReceivingSettingsKeys.ReceiverSelection.ColumnPartNumber,
        ReceivingSettingsKeys.ReceiverSelection.ColumnVendor,
        ReceivingSettingsKeys.ReceiverSelection.ColumnLocationReceivedTo,
        ReceivingSettingsKeys.ReceiverSelection.ColumnQtyReceived,
        ReceivingSettingsKeys.ReceiverSelection.ColumnQtyOrdered,
        ReceivingSettingsKeys.ReceiverSelection.ColumnQtyRemaining,
        ReceivingSettingsKeys.ReceiverSelection.ColumnAvgPerPackage,
        ReceivingSettingsKeys.ReceiverSelection.ColumnEstRemaining,
    ];

    private static readonly string[] s_expectedHeaders =
    [
        "Receiver Number",
        "PO #",
        "Line #",
        "Part Number",
        "Vendor",
        "Location Received to",
        "Qty Received",
        "Qty Ordered",
        "Qty Remaining on Line",
        "Avg / Package",
        "Est. Left",
    ];

    [Fact]
    public void ReceiverSelectionXaml_ShouldDeclareTheElevenHeaders_InContractOrder()
    {
        var path = FindRepoFile(
            Path.Combine("Module_Receiving", "Views", "View_Receiving_ReceiverSelection.xaml")
        );
        var content = File.ReadAllText(path);

        var indices = s_headerNames
            .Select(name => content.IndexOf($"x:Name=\"{name}\"", StringComparison.Ordinal))
            .ToArray();

        indices.Should().OnlyContain(index => index >= 0, "every header must be declared in the view");
        indices.Should().BeInAscendingOrder("the column order is the contract");
    }

    [Fact]
    public void StringDefaults_ShouldHoldTheElevenHeadersVerbatim_InContractOrder()
    {
        // The view binds these nine keys in that order, which is what makes the x:Name order above
        // and the settings order below a single contract.
        var defaults = ReceivingSettingsDefaults.StringDefaults;

        var headers = s_columnKeys.Select(key => defaults[key]).ToArray();

        headers.Should().Equal(s_expectedHeaders);
    }

    [Fact]
    public void LocationColumn_ShouldShowTheWarehouseAlone_WhenTheLineNamesNoLocation()
    {
        var warehouseOnly = new Model_InforVisualReceiverRow
        {
            Warehouse = "002",
            LocationReceivedTo = string.Empty,
        };
        var withLocation = new Model_InforVisualReceiverRow
        {
            Warehouse = "002",
            LocationReceivedTo = "RECV",
        };

        warehouseOnly.LocationReceivedToDisplay.Should().Be("002");
        withLocation.LocationReceivedToDisplay.Should().Be("RECV");
        warehouseOnly
            .LocationReceivedTo.Should()
            .BeEmpty("the carry into Load Entry keeps the raw location");

        var content = File.ReadAllText(
            FindRepoFile(
                Path.Combine("Module_Receiving", "Views", "View_Receiving_ReceiverSelection.xaml")
            )
        );

        content.Should().Contain("x:Bind LocationReceivedToDisplay");
    }

    private static string FindRepoFile(string relativePath)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, relativePath);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException(
            $"Could not find {relativePath} walking up from {AppContext.BaseDirectory}"
        );
    }
}
