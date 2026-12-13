using System.Globalization;
using FluentAssertions;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Receiving.Settings;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.ViewModels;

/// <summary>
/// Every label the batch window shows is a settings string, so an operator who renames "Preview" gets
/// the new word here too, and the source mode says which rows the batch will overwrite.
/// </summary>
public sealed class ViewModel_Receiving_BatchEditLabelsTests
{
    [Fact]
    public void Labels_ShouldComeFromTheSettingsDefaults_WhenTheWindowIsBuilt()
    {
        var viewModel = TestSupport_BatchEditViewModelFactory.Create(
            TestSupport_BatchEditViewModelFactory.Rows(count: 3)
        );

        viewModel.CancelText.Should().Be(Default(ReceivingSettingsKeys.BatchEdit.UiTextKeys.Cancel));
        viewModel.TitleText.Should().Be(Default(ReceivingSettingsKeys.BatchEdit.UiTextKeys.Title));
        viewModel
            .FindingsPaneText.Should()
            .Be(Default(ReceivingSettingsKeys.BatchEdit.UiTextKeys.FindingsPane));
        viewModel.PreviewText.Should().Be(Default(ReceivingSettingsKeys.BatchEdit.UiTextKeys.Preview));
        viewModel
            .AcknowledgementText.Should()
            .Be(Default(ReceivingSettingsKeys.BatchEdit.UiTextKeys.Acknowledgement));
        viewModel
            .ChangedOnlyText.Should()
            .Be(Default(ReceivingSettingsKeys.BatchEdit.UiTextKeys.ChangedOnly));
        viewModel
            .FieldsToChangeText.Should()
            .Be(Default(ReceivingSettingsKeys.BatchEdit.UiTextKeys.FieldsToChangeAccessible));
        viewModel
            .LookupUnavailableText.Should()
            .Be(Default(ReceivingSettingsKeys.BatchEdit.UiTextKeys.FindingLookupUnavailable));
        viewModel.RetryText.Should().Be(Default(ReceivingSettingsKeys.BatchEdit.UiTextKeys.Retry));
        viewModel
            .ApplyToSkidsText.Should()
            .Be(
                string.Format(
                    CultureInfo.CurrentCulture,
                    Default(ReceivingSettingsKeys.BatchEdit.UiTextKeys.ApplyToSkids),
                    3
                ),
                "the button names how many skids it will touch"
            );
    }

    [Theory]
    [InlineData(
        Enum_DataSourceType.CurrentLabels,
        ReceivingSettingsKeys.BatchEdit.UiTextKeys.SourceModeCurrentLabels
    )]
    [InlineData(
        Enum_DataSourceType.History,
        ReceivingSettingsKeys.BatchEdit.UiTextKeys.SourceModeHistory
    )]
    [InlineData(
        Enum_DataSourceType.Memory,
        ReceivingSettingsKeys.BatchEdit.UiTextKeys.SourceModeMemory
    )]
    public void SourceModeText_ShouldNameTheRowsBeingOverwritten_ForEverySourceMode(
        Enum_DataSourceType sourceMode,
        string expectedKey
    )
    {
        var viewModel = TestSupport_BatchEditViewModelFactory.Create(
            TestSupport_BatchEditViewModelFactory.Rows(),
            sourceMode: sourceMode
        );

        viewModel.SourceModeText.Should().Be(Default(expectedKey));
    }

    private static string Default(string key) => ReceivingSettingsDefaults.StringDefaults[key];
}
