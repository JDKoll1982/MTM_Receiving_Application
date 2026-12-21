using System;
using System.IO;
using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_Volvo.ViewModels;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Volvo.Views;

/// <summary>
/// Pins the Volvo action row: no mini label, a working Print Label, and the shared master label
/// action beside it. The view is read as text because there is no UI thread in a unit run.
/// </summary>
public sealed class View_Volvo_ShipmentEntryContractTests
{
    [Fact]
    public void ShipmentEntryView_ShouldShowTheMasterAndLabelActions_InAPrintFlyout_WhenTheActionRowIsRead()
    {
        var markup = File.ReadAllText(ViewPath());

        markup.Should().Contain("<DropDownButton");
        markup.Should().Contain("Text=\"Print\"");
        markup.Should().Contain("<MenuFlyout>");
        markup.Should().Contain("Print Master Volvo Label(s)");
        markup.Should().Contain("Print Volvo Label(s)");
        markup.Should().Contain("OpenMasterLabelDialogCommand");
        markup.Should().Contain("OpenVolvoLabelCommand");
    }

    [Fact]
    public void ShipmentEntryView_ShouldPlaceEditButtonBetweenReportAndRemove_WhenTheActionRowIsRead()
    {
        var markup = File.ReadAllText(ViewPath());

        var reportIndex = markup.IndexOf("Content=\"Report\"", StringComparison.Ordinal);
        var editIndex = markup.IndexOf("Content=\"Edit\"", StringComparison.Ordinal);
        var removeIndex = markup.IndexOf("Content=\"Remove\"", StringComparison.Ordinal);

        reportIndex.Should().BeGreaterThanOrEqualTo(0);
        editIndex.Should().BeGreaterThan(reportIndex);
        removeIndex.Should().BeGreaterThan(editIndex);
        markup.Should().Contain("Click=\"EditDiscrepancyButton_Click\"");
    }

    [Fact]
    public void ShipmentEntryView_ShouldNotShowTheLabelViewOrSavedActions_WhenTheActionRowIsRead()
    {
        var markup = File.ReadAllText(ViewPath());

        markup.Should().NotContain("OpenVolvoLabelFileCommand");
        markup.Should().NotContain("Print Saved Volvo Label(s)");
        markup.Should().NotContain("PrintSavedLabelsCommand");
    }

    [Fact]
    public void ShipmentEntryView_ShouldNotMentionAMiniLabel_WhenTheActionRowIsRead()
    {
        var markup = File.ReadAllText(ViewPath());

        markup.Should().NotContain("Print Mini Volvo Label(s)");
        markup.Should().NotContain("OpenMiniVolvoLabelCommand");
    }

    [Fact]
    public void ShipmentEntryViewModel_ShouldExposeNoMiniLabelCommand_WhenItsMembersAreRead()
    {
        var miniCommands = typeof(ViewModel_Volvo_ShipmentEntry)
            .GetProperties()
            .Where(property => property.Name.Contains("Mini", StringComparison.OrdinalIgnoreCase))
            .Select(property => property.Name)
            .ToList();

        miniCommands.Should().BeEmpty("Volvo has no mini label and no command behind one");
    }

    private static string ViewPath()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            var candidate = Path.Combine(
                directory.FullName,
                "Module_Volvo",
                "Views",
                "View_Volvo_ShipmentEntry.xaml"
            );

            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException("Could not find View_Volvo_ShipmentEntry.xaml");
    }
}
