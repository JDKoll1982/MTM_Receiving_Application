using System;
using System.IO;
using FluentAssertions;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.Views;

/// <summary>
/// Pins the master label entry point in every action module. A module that has moved to the one print
/// control reaches the master label through that control's menu; a module that has not yet moved still
/// carries the action row itself. Nothing is allowed to lose the entry point in between (FR-055,
/// SC-013).
/// </summary>
public sealed class MasterLabelActionRowContractTests
{
    private const string MasterLabelMenuItem = "Print Master Label";

    [Fact]
    public void ReceivingWorkflow_ShouldReachTheMasterLabelThroughTheOneControl_WhenTheFinishAreaIsRead()
    {
        var markup = ReadRepositoryFile(
            "Module_Receiving",
            "Views",
            "View_Receiving_Workflow.xaml"
        );

        markup.Should().Contain("Control_Shared_PrintControl");
        markup
            .Should()
            .NotContain("OpenMasterLabelDialogCommand", "the action row is gone with the one control");

        var viewModel = ReadRepositoryFile(
            "Module_Receiving",
            "ViewModels",
            "ViewModel_Receiving_Workflow.cs"
        );

        viewModel.Should().Contain(MasterLabelMenuItem, "the control's menu names the action");
    }

    [Theory]
    [InlineData("Module_Dunnage", "Views", "View_Dunnage_WorkflowView.xaml")]
    [InlineData("Module_Volvo", "Views", "View_Volvo_ShipmentEntry.xaml")]
    public void ActionModuleView_ShouldExposeTheMasterLabelAction_WhenTheModuleHasNotMovedToTheOneControl(
        string moduleFolder,
        string viewsFolder,
        string fileName
    )
    {
        var markup = ReadRepositoryFile(moduleFolder, viewsFolder, fileName);

        markup.Should().Contain(MasterLabelMenuItem);
        markup.Should().Contain("OpenMasterLabelDialogCommand");
    }

    private static string ReadRepositoryFile(string folder, string child, string fileName) =>
        File.ReadAllText(Path.Combine(FindRepositoryRoot(), folder, child, fileName));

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
