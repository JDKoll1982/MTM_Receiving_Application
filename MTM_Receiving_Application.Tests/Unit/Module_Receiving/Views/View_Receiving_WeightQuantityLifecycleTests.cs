using System;
using System.Collections.Generic;
using System.IO;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.ViewModels;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.Views;

public sealed class View_Receiving_WeightQuantityLifecycleTests
{
    [Fact]
    public async Task CurrentTotalCue_ShouldPlayOnce_WhenTheTotalChanges()
    {
        var load = new Model_ReceivingLoad { LoadNumber = 1, WeightQuantity = 4m };
        var viewModel = CreateViewModel(CreateWorkflowMock(load));
        await viewModel.OnNavigatedToAsync();

        var cues = 0;
        viewModel.CurrentTotalCueRequested += (_, _) => cues++;

        load.WeightQuantity = 6m;

        viewModel.CurrentTotal.Should().Be("6.00");
        cues.Should().Be(1);
    }

    [Fact]
    public async Task CurrentTotalCue_ShouldLeaveTheStaticTotal_WhenAnimationsAreDisabled()
    {
        var load = new Model_ReceivingLoad { LoadNumber = 1, WeightQuantity = 4m };
        var viewModel = CreateViewModel(CreateWorkflowMock(load));
        await viewModel.OnNavigatedToAsync();
        viewModel.AnimationsEnabled = false;

        var cues = 0;
        viewModel.CurrentTotalCueRequested += (_, _) => cues++;

        load.WeightQuantity = 9m;

        viewModel.ShowStaticCurrentTotal.Should().BeTrue();
        viewModel.CurrentTotal.Should().Be("9.00");
        cues.Should().Be(0);
    }

    [Fact]
    public async Task CurrentTotalCue_ShouldNotifyOncePerChange_WhenTheSameInstanceIsReloaded()
    {
        var load = new Model_ReceivingLoad { LoadNumber = 1, WeightQuantity = 4m };
        var viewModel = CreateViewModel(CreateWorkflowMock(load));
        await viewModel.OnNavigatedToAsync();
        await viewModel.OnNavigatedToAsync();

        var cues = 0;
        var totalNotifications = 0;
        viewModel.CurrentTotalCueRequested += (_, _) => cues++;
        viewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(ViewModel_Receiving_WeightQuantity.CurrentTotal))
            {
                totalNotifications++;
            }
        };

        load.WeightQuantity = 11m;

        cues.Should().Be(1);
        totalNotifications.Should().Be(1);
    }

    [Fact]
    public void WeightQuantityCodeBehind_ShouldHonorTheSystemAnimationSetting_WhenTheViewIsCreated()
    {
        var codeBehind = ReadRepositoryFile(
            "Module_Receiving",
            "Views",
            "View_Receiving_WeightQuantity.xaml.cs"
        );

        codeBehind.Should().Contain("new UISettings().AnimationsEnabled");
        codeBehind.Should().Contain("ViewModel.AnimationsEnabled =");
        codeBehind.Should().Contain("ViewModel.ShowStaticCurrentTotal");
    }

    [Fact]
    public void WeightQuantityCodeBehind_ShouldPlayOneShortCue_WhenTheTotalChanges()
    {
        var codeBehind = ReadRepositoryFile(
            "Module_Receiving",
            "Views",
            "View_Receiving_WeightQuantity.xaml.cs"
        );

        codeBehind.Should().NotContain("RepeatBehavior.Forever");
        codeBehind.Should().Contain("ViewModel.CurrentTotalCueRequested");
        codeBehind.Should().Contain("_currentTotalReminderStoryboard.Begin()");
        codeBehind.Should().Contain("_currentTotalReminderStoryboard.Stop()");
    }

    [Fact]
    public async Task StepHidden_ShouldBeRaised_WhenTheWorkflowLeavesTheWeightStep()
    {
        var load = new Model_ReceivingLoad { LoadNumber = 1, WeightQuantity = 4m };
        var workflow = CreateWorkflowMock(load);
        var currentStep = Enum_ReceivingWorkflowStep.WeightQuantityEntry;
        workflow.SetupGet(service => service.CurrentStep).Returns(() => currentStep);
        var viewModel = CreateViewModel(workflow);
        viewModel.Activate();
        var hidden = 0;
        viewModel.StepHidden += (_, _) => hidden++;

        currentStep = Enum_ReceivingWorkflowStep.HeatLotEntry;
        workflow.Raise(service => service.StepChanged += null, workflow.Object, EventArgs.Empty);

        hidden.Should().Be(1);
    }

    [Fact]
    public void WeightQuantityCodeBehind_ShouldStopTheCue_WhenTheStepIsHidden()
    {
        var codeBehind = ReadRepositoryFile(
            "Module_Receiving",
            "Views",
            "View_Receiving_WeightQuantity.xaml.cs"
        );

        codeBehind.Should().Contain("ViewModel.StepHidden += ViewModel_StepHidden");

        var handler = MethodText(codeBehind, "private void ViewModel_StepHidden");

        handler.Should().Contain("StopCurrentTotalReminderAnimation()");
    }

    [Fact]
    public void WeightQuantityCodeBehind_ShouldStopTheCue_WhenTheViewUnloads()
    {
        var codeBehind = ReadRepositoryFile(
            "Module_Receiving",
            "Views",
            "View_Receiving_WeightQuantity.xaml.cs"
        );

        var handler = MethodText(codeBehind, "private void View_Receiving_WeightQuantity_Unloaded");

        handler.Should().Contain("StopCurrentTotalReminderAnimation()");
    }

    [Fact]
    public void WeightQuantityCodeBehind_ShouldReattachItsNotifications_WhenTheSameInstanceLoadsAgain()
    {
        var codeBehind = ReadRepositoryFile(
            "Module_Receiving",
            "Views",
            "View_Receiving_WeightQuantity.xaml.cs"
        );

        codeBehind.Should().NotContain("Loaded -= View_Receiving_WeightQuantity_Loaded");
        codeBehind.Should().NotContain("Unloaded -= View_Receiving_WeightQuantity_Unloaded");

        var loaded = MethodText(codeBehind, "private void View_Receiving_WeightQuantity_Loaded");
        loaded.Should().Contain("ApplyAdaptiveLayout()");
        loaded.Should().Contain("SizeChanged -= View_Receiving_WeightQuantity_SizeChanged");
        loaded.Should().Contain("SizeChanged += View_Receiving_WeightQuantity_SizeChanged");
        loaded
            .Should()
            .Contain("ViewModel.CurrentTotalCueRequested -= ViewModel_CurrentTotalCueRequested");
        loaded
            .Should()
            .Contain("ViewModel.CurrentTotalCueRequested += ViewModel_CurrentTotalCueRequested");

        var unloaded = MethodText(codeBehind, "private void View_Receiving_WeightQuantity_Unloaded");
        unloaded.Should().Contain("SizeChanged -= View_Receiving_WeightQuantity_SizeChanged");
        unloaded
            .Should()
            .Contain("ViewModel.CurrentTotalCueRequested -= ViewModel_CurrentTotalCueRequested");
    }

    [Fact]
    public void WeightQuantityXaml_ShouldKeepTheTotalReadable_WhenTheCueIsStatic()
    {
        var xaml = ReadRepositoryFile(
            "Module_Receiving",
            "Views",
            "View_Receiving_WeightQuantity.xaml"
        );

        xaml.Should().Contain("x:Name=\"CurrentTotalReminderCard\"");
        xaml.Should().Contain("Text=\"{x:Bind ViewModel.CurrentTotal, Mode=OneWay}\"");
    }

    [Fact]
    public void WeightQuantityXaml_ShouldShowGreenCheckAndMatchedText_WhenReceiverQuantityMatches()
    {
        var xaml = ReadRepositoryFile(
            "Module_Receiving",
            "Views",
            "View_Receiving_WeightQuantity.xaml"
        );

        xaml.Should().Contain("Glyph=\"&#xE73E;\"");
        xaml.Should().Contain("Foreground=\"{ThemeResource SystemFillColorSuccessBrush}\"");
        xaml.Should().Contain("ViewModel.CurrentTotalReminderText");
        xaml.Should().Contain("InverseBooleanToVisibilityConverter");
    }

    [Fact]
    public async Task ReceiverQuantityMatch_ShouldShowMatchedText_WhenByReceiverTotalEqualsReceiverQuantity()
    {
        var load = new Model_ReceivingLoad { LoadNumber = 1, WeightQuantity = 4m };
        var workflow = CreateWorkflowMock(load);
        workflow.SetupGet(service => service.IsByReceiverFlow).Returns(true);
        workflow
            .SetupGet(service => service.SelectedReceiver)
            .Returns(new Model_InforVisualReceiverRow { QtyReceived = 10m });
        var viewModel = CreateViewModel(workflow);
        await viewModel.OnNavigatedToAsync();

        viewModel.IsReceiverQuantityMatched.Should().BeFalse();
        viewModel
            .CurrentTotalReminderText.Should()
            .Be(ViewModel_Receiving_WeightQuantity.CurrentTotalWarningText);

        load.WeightQuantity = 10m;

        viewModel.IsReceiverQuantityMatched.Should().BeTrue();
        viewModel
            .CurrentTotalReminderText.Should()
            .Be(ViewModel_Receiving_WeightQuantity.CurrentTotalMatchedText);

        load.WeightQuantity = 12m;

        viewModel.IsReceiverQuantityMatched.Should().BeFalse();
        viewModel
            .CurrentTotalReminderText.Should()
            .Be(ViewModel_Receiving_WeightQuantity.CurrentTotalWarningText);
    }

    [Fact]
    public async Task ReceiverQuantityMatch_ShouldStayFalse_WhenReceptionIsNotInByReceiverMode()
    {
        var load = new Model_ReceivingLoad { LoadNumber = 1, WeightQuantity = 10m };
        var workflow = CreateWorkflowMock(load);
        workflow.SetupGet(service => service.IsByReceiverFlow).Returns(false);
        workflow
            .SetupGet(service => service.SelectedReceiver)
            .Returns(new Model_InforVisualReceiverRow { QtyReceived = 10m });
        var viewModel = CreateViewModel(workflow);

        await viewModel.OnNavigatedToAsync();

        viewModel.IsReceiverQuantityMatched.Should().BeFalse();
        viewModel
            .CurrentTotalReminderText.Should()
            .Be(ViewModel_Receiving_WeightQuantity.CurrentTotalWarningText);
    }

    private static Mock<IService_ReceivingWorkflow> CreateWorkflowMock(params Model_ReceivingLoad[] loads)
    {
        var session = new Model_ReceivingSession { Loads = new List<Model_ReceivingLoad>(loads) };
        var workflow = new Mock<IService_ReceivingWorkflow>();
        workflow.SetupGet(service => service.CurrentSession).Returns(session);
        return workflow;
    }

    private static ViewModel_Receiving_WeightQuantity CreateViewModel(
        Mock<IService_ReceivingWorkflow> workflow
    )
    {
        var settings = new Mock<IService_ReceivingSettings>();
        settings
            .Setup(service => service.GetStringAsync(It.IsAny<string>(), It.IsAny<int?>()))
            .ReturnsAsync(string.Empty);

        return new ViewModel_Receiving_WeightQuantity(
            workflow.Object,
            new Mock<IService_ReceivingValidation>().Object,
            new Mock<IService_Help>().Object,
            settings.Object,
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Notification>().Object
        );
    }

    private static string MethodText(string source, string signature)
    {
        var start = source.IndexOf(signature, StringComparison.Ordinal);
        start.Should().BeGreaterThanOrEqualTo(0, $"{signature} must exist in the code-behind");

        var openBrace = source.IndexOf('{', start);
        var depth = 0;
        for (var index = openBrace; index < source.Length; index++)
        {
            if (source[index] == '{')
            {
                depth++;
            }
            else if (source[index] == '}')
            {
                depth--;
                if (depth == 0)
                {
                    return source.Substring(openBrace, index - openBrace + 1);
                }
            }
        }

        throw new InvalidOperationException($"{signature} has no closing brace");
    }

    private static string ReadRepositoryFile(params string[] relativePathParts)
    {
        var relativePath = Path.Combine(relativePathParts);
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, relativePath);
            if (File.Exists(candidate))
            {
                return File.ReadAllText(candidate);
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException(
            $"Could not find {relativePath} walking up from {AppContext.BaseDirectory}"
        );
    }
}
