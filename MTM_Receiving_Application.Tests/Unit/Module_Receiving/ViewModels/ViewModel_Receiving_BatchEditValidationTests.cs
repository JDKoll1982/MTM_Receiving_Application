using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.Settings;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.ViewModels;

/// <summary>
/// Covers validation and severity: what blocks, what merely needs one acknowledgement, that every
/// finding names its skids, and that a lookup nobody could reach never counts as valid.
/// </summary>
public sealed class ViewModel_Receiving_BatchEditValidationTests
{
    [Fact]
    public async Task ValidateAsync_ShouldBlock_WhenThePartHasNoExactMatch()
    {
        var viewModel = TestSupport_BatchEditViewModelFactory.Create(
            TestSupport_BatchEditViewModelFactory.Rows(),
            exactPartMatch: false
        );
        OverridePart(viewModel, "MMC999999");

        await viewModel.ValidateAsync();

        viewModel.Findings.Should().Contain(finding =>
            finding.Severity == Enum_ReceivingBatchSeverity.Block
            && finding.FieldKey == Enum_ReceivingBatchFieldKey.PartId
        );
        viewModel.CanApply.Should().BeFalse();
    }

    [Fact]
    public async Task ValidateAsync_ShouldAskForOneConfirmation_WhenThePartMatchesApproximately()
    {
        var viewModel = TestSupport_BatchEditViewModelFactory.Create(
            TestSupport_BatchEditViewModelFactory.Rows(),
            exactPartMatch: false,
            fuzzyMatch: true
        );
        OverridePart(viewModel, "MMC00076");

        await viewModel.ValidateAsync();

        viewModel.Findings.Should().Contain(finding =>
            finding.Severity == Enum_ReceivingBatchSeverity.Confirm
        );
        viewModel.CanApply.Should().BeTrue("a confirmation keeps Apply enabled behind its gate");
        viewModel.RequiresAcknowledgement.Should().BeTrue();

        viewModel.Acknowledge();

        viewModel.RequiresAcknowledgement.Should().BeFalse();
    }

    [Fact]
    public async Task ValidateAsync_ShouldAskForOneAcknowledgement_WhenThePartIsRestricted()
    {
        var viewModel = TestSupport_BatchEditViewModelFactory.Create(
            TestSupport_BatchEditViewModelFactory.Rows(),
            restrictedPart: true
        );
        OverridePart(viewModel, "MMC000767");

        await viewModel.ValidateAsync();

        viewModel.Findings.Should().Contain(finding =>
            finding.Severity == Enum_ReceivingBatchSeverity.Confirm
            && finding.FieldKey == Enum_ReceivingBatchFieldKey.PartId
        );
    }

    [Fact]
    public async Task Findings_ShouldNameTheirSkids_AndListEveryFindingNotJustTheFirst()
    {
        var viewModel = TestSupport_BatchEditViewModelFactory.Create(
            TestSupport_BatchEditViewModelFactory.Rows(count: 3, weight: 10m)
        );
        var weightField = viewModel.Fields.Single(field =>
            field.FieldKey == Enum_ReceivingBatchFieldKey.WeightQuantity
        );
        weightField.IsOverridden = true;
        weightField.Operation = Enum_ReceivingBatchOperation.Subtract;
        weightField.NewValueText = "500";

        await viewModel.ValidateAsync();

        viewModel.Findings.Should().HaveCountGreaterThanOrEqualTo(3);
        viewModel.Findings.Should().OnlyContain(finding =>
            finding.AffectedLoadNumbers.Count > 0 || finding.Message.Length > 0
        );
        viewModel.Findings.Select(finding => finding.AffectedLoadNumbers).Should()
            .Contain(numbers => numbers.Contains("2"));
        viewModel.Findings.Should().Contain(finding =>
            finding.AffectedSkidsText.Contains("Skids:")
            && finding.AffectedSkidsText.Contains("2")
        );
    }

    [Fact]
    public async Task CanApply_ShouldStayTrue_WhenOnlyAConfirmationIsLeft()
    {
        var viewModel = TestSupport_BatchEditViewModelFactory.Create(
            TestSupport_BatchEditViewModelFactory.Rows(),
            restrictedPart: true
        );
        OverridePart(viewModel, "MMC000767");

        await viewModel.ValidateAsync();

        viewModel.HasBlockingFinding.Should().BeFalse();
        viewModel.CanApply.Should().BeTrue();
        viewModel.RequiresAcknowledgement.Should().BeTrue();
    }

    [Fact]
    public async Task CanApply_ShouldBeFalse_WhenTheSelectionIsEmpty()
    {
        var viewModel = TestSupport_BatchEditViewModelFactory.Create((Model_ReceivingLoad[])[]);
        OverridePart(viewModel, "MMC000767");

        await viewModel.ValidateAsync();

        viewModel.CanApply.Should().BeFalse();
        (await viewModel.ApplyAsync()).HasChanges.Should().BeFalse();
    }

    [Fact]
    public async Task ValidateAsync_ShouldSurfaceAnErrorWithRetry_WhenTheLookupCannotBeReached()
    {
        var viewModel = TestSupport_BatchEditViewModelFactory.Create(
            TestSupport_BatchEditViewModelFactory.Rows(),
            lookupFails: true
        );
        OverridePart(viewModel, "MMC000767");

        await viewModel.ValidateAsync();

        viewModel.HasLookupError.Should().BeTrue();
        viewModel.CanApply.Should().BeFalse("an unreachable lookup never defaults to valid");
        viewModel.RetryValidationCommand.Should().NotBeNull();
    }

    [Fact]
    public async Task ValidateAsync_ShouldDiscardASupersededResult_WhenTheFieldChangedWhileItRan()
    {
        var pending = new TaskCompletionSource<Model_Dao_Result<Model_InforVisualPart?>>();
        var viewModel = TestSupport_BatchEditViewModelFactory.Create(
            TestSupport_BatchEditViewModelFactory.Rows(),
            pendingPartLookup: pending.Task
        );
        OverridePart(viewModel, "MMC000767");

        var superseded = viewModel.ValidateAsync();

        // The operator changes the field before the lookup answers, so a new validation starts.
        viewModel.Fields.Single(field => field.FieldKey == Enum_ReceivingBatchFieldKey.PartId)
            .IsOverridden = false;
        await viewModel.ValidateAsync();

        pending.SetResult(
            Model_Dao_Result_Factory.Failure<Model_InforVisualPart?>("late answer")
        );
        await superseded;

        viewModel.HasLookupError.Should().BeFalse("the late answer belongs to a batch that changed");
        viewModel.Findings.Should().BeEmpty();
    }

    [Fact]
    public async Task ValidateAsync_ShouldBlockWithTheHeaderName_WhenANumberFieldHoldsText()
    {
        var viewModel = TestSupport_BatchEditViewModelFactory.Create(
            TestSupport_BatchEditViewModelFactory.Rows()
        );
        var weightField = viewModel.Fields.Single(field =>
            field.FieldKey == Enum_ReceivingBatchFieldKey.WeightQuantity
        );
        weightField.IsOverridden = true;
        weightField.NewValueText = "forty-five thousand";

        await viewModel.ValidateAsync();

        viewModel.Findings.Should().Contain(finding =>
            finding.Severity == Enum_ReceivingBatchSeverity.Block
            && finding.FieldKey == Enum_ReceivingBatchFieldKey.WeightQuantity
            && finding.Message
                == string.Format(
                    CultureInfo.CurrentCulture,
                    ReceivingSettingsDefaults.StringDefaults[
                        ReceivingSettingsKeys.BatchEdit.UiTextKeys.FindingNumberRequired
                    ],
                    weightField.Header
                )
        );
        viewModel.CanApply.Should().BeFalse();
    }

    [Fact]
    public async Task ValidateAsync_ShouldBlock_WhenTheLocationLookupCannotBeReached()
    {
        var viewModel = TestSupport_BatchEditViewModelFactory.Create(
            TestSupport_BatchEditViewModelFactory.Rows(),
            locationLookupFails: true
        );
        OverrideLocation(viewModel, "V-F1-02");

        await viewModel.ValidateAsync();

        viewModel.HasLookupError.Should().BeTrue();
        viewModel.Findings.Should().Contain(finding =>
            finding.Severity == Enum_ReceivingBatchSeverity.Block
            && finding.FieldKey == Enum_ReceivingBatchFieldKey.Location
            && finding.Message
                == ReceivingSettingsDefaults.StringDefaults[
                    ReceivingSettingsKeys.BatchEdit.UiTextKeys.FindingLookupUnavailable
                ]
        );
        viewModel.CanApply.Should().BeFalse("a location nobody could look up never counts as valid");
    }

    [Fact]
    public async Task ValidateAsync_ShouldBlock_WhenTheLocationHasNoExactMatch()
    {
        var viewModel = TestSupport_BatchEditViewModelFactory.Create(
            TestSupport_BatchEditViewModelFactory.Rows(),
            locationExists: false
        );
        OverrideLocation(viewModel, "V-ZZ-99");

        await viewModel.ValidateAsync();

        viewModel.Findings.Should().Contain(finding =>
            finding.Severity == Enum_ReceivingBatchSeverity.Block
            && finding.FieldKey == Enum_ReceivingBatchFieldKey.Location
            && finding.Message
                == string.Format(
                    CultureInfo.CurrentCulture,
                    ReceivingSettingsDefaults.StringDefaults[
                        ReceivingSettingsKeys.BatchEdit.UiTextKeys.FindingLocationNoExactMatch
                    ],
                    "V-ZZ-99"
                )
        );
        viewModel.CanApply.Should().BeFalse();
    }

    private static void OverrideLocation(
        MTM_Receiving_Application.Module_Receiving.ViewModels.ViewModel_Receiving_BatchEdit viewModel,
        string location
    )
    {
        var field = viewModel.Fields.Single(candidate =>
            candidate.FieldKey == Enum_ReceivingBatchFieldKey.Location
        );
        field.IsOverridden = true;
        field.NewValueText = location;
    }

    private static void OverridePart(
        MTM_Receiving_Application.Module_Receiving.ViewModels.ViewModel_Receiving_BatchEdit viewModel,
        string partId
    )
    {
        var field = viewModel.Fields.Single(candidate =>
            candidate.FieldKey == Enum_ReceivingBatchFieldKey.PartId
        );
        field.IsOverridden = true;
        field.NewValueText = partId;
    }
}
