using System;
using System.IO;
using FluentAssertions;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.Views;

/// <summary>
/// Pins the master label entry point in all three action modules. Volvo draws Print Label beside
/// it; Receiving and Dunnage have no in-view Print Label, because their ordinary print action is
/// the MainWindow footer button, so the master action is the only one the pages can carry.
/// </summary>
public sealed class MasterLabelActionRowContractTests
{
    [Theory]
    [InlineData("Module_Receiving", "Views", "View_Receiving_Workflow.xaml")]
    [InlineData("Module_Dunnage", "Views", "View_Dunnage_WorkflowView.xaml")]
    [InlineData("Module_Volvo", "Views", "View_Volvo_ShipmentEntry.xaml")]
    public void ActionModuleView_ShouldExposeTheMasterLabelAction_WhenTheEndOfWorkflowAreaIsRead(
        string moduleFolder,
        string viewsFolder,
        string fileName
    )
    {
        var markup = File.ReadAllText(
            Path.Combine(FindRepositoryRoot(), moduleFolder, viewsFolder, fileName)
        );

        markup.Should().Contain("Print Master Label");
        markup.Should().Contain("OpenMasterLabelDialogCommand");
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "MainWindow.xaml")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException("Could not find the repository root");
    }
}
