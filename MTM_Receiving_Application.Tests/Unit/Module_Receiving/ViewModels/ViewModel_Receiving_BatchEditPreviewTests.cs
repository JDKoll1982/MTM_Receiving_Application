using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using MTM_Receiving_Application.Module_Receiving.Models;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.ViewModels;

/// <summary>
/// Covers the reviewed action: what a part change re-derives per skid, what the preview lists, that
/// Apply stays in memory, and that doing nothing writes nothing.
/// </summary>
public sealed class ViewModel_Receiving_BatchEditPreviewTests
{
    [Fact]
    public async Task ApplyAsync_ShouldReDeriveEachSkidsPartRecord_WhenThePartChanges()
    {
        var rows = TestSupport_BatchEditViewModelFactory.Rows(count: 3);
        var viewModel = TestSupport_BatchEditViewModelFactory.Create(rows);
        OverridePart(viewModel, "MMC000767");

        await viewModel.ApplyAsync();

        rows.Should().OnlyContain(row => row.PartID == "MMC000767");
        rows.Should().OnlyContain(row => row.PartDescription == "COIL 0.250 X 48");
        rows.Should().OnlyContain(row => row.UnitOfMeasure == "LB");
        rows.Should().OnlyContain(row => row.PartType == "Coil");
    }

    [Fact]
    public async Task PreviewRows_ShouldListEveryBeforeAndAfterValue_ForEverySkidAndField()
    {
        var viewModel = TestSupport_BatchEditViewModelFactory.Create(
            TestSupport_BatchEditViewModelFactory.Rows(count: 3)
        );
        var heatField = viewModel.Fields.Single(field =>
            field.FieldKey == Enum_ReceivingBatchFieldKey.HeatLot
        );
        heatField.IsOverridden = true;
        heatField.NewValueText = "25-9999";

        await viewModel.ValidateAsync();

        viewModel.PreviewRows.Should().HaveCount(3);
        viewModel.PreviewRows.Should().OnlyContain(row =>
            row.Changes.Count == 1
            && row.Changes[0].BeforeText == "25-1043"
            && row.Changes[0].AfterText == "25-9999"
        );
        viewModel.PreviewRows[0].Changes[0].Changes.Should().BeTrue();
    }

    [Fact]
    public async Task PreviewRows_ShouldReportNoChange_WhenTheValueAlreadyMatches()
    {
        var viewModel = TestSupport_BatchEditViewModelFactory.Create(
            TestSupport_BatchEditViewModelFactory.Rows(count: 2)
        );
        var heatField = viewModel.Fields.Single(field =>
            field.FieldKey == Enum_ReceivingBatchFieldKey.HeatLot
        );
        heatField.IsOverridden = true;
        heatField.NewValueText = "25-1043";

        await viewModel.ValidateAsync();

        viewModel.PreviewRows.Should().BeEmpty("nothing changes, so the compact preview lists nothing");

        viewModel.ShowOnlyChanged = false;

        viewModel.PreviewRows.Should().HaveCount(2);
        viewModel.PreviewRows.Should().OnlyContain(row =>
            row.Changes.Count == viewModel.Fields.Count
            && row.Changes.All(change => !change.Changes)
        );
    }

    [Fact]
    public async Task PreviewRows_ShouldListEveryField_WhenTheOperatorAsksForTheFullList()
    {
        var viewModel = TestSupport_BatchEditViewModelFactory.Create(
            TestSupport_BatchEditViewModelFactory.Rows(count: 2)
        );
        var heatField = viewModel.Fields.Single(field =>
            field.FieldKey == Enum_ReceivingBatchFieldKey.HeatLot
        );
        heatField.IsOverridden = true;
        heatField.NewValueText = "25-9999";
        var locationField = viewModel.Fields.Single(field =>
            field.FieldKey == Enum_ReceivingBatchFieldKey.Location
        );
        locationField.IsOverridden = true;
        locationField.NewValueText = "V-F1-02";
        await viewModel.ValidateAsync();

        viewModel.PreviewRows.Should().OnlyContain(row => row.Changes.Count == 2);

        viewModel.ShowOnlyChanged = false;

        viewModel.PreviewRows.Should().HaveCount(2);
        viewModel.PreviewRows.Should().OnlyContain(row =>
            row.Changes.Count == viewModel.Fields.Count
            && row.Changes.Count(change => change.Changes) == 2
        );
        viewModel.ChangedOnlyText.Should().Be(
            MTM_Receiving_Application.Module_Receiving.Settings.ReceivingSettingsDefaults.StringDefaults[
                MTM_Receiving_Application.Module_Receiving.Settings.ReceivingSettingsKeys.BatchEdit.UiTextKeys.ChangedOnly
            ]
        );
    }

    [Fact]
    public async Task ApplyAsync_ShouldWriteOnlyIntoTheRowsInMemory_AndMarkThemPending()
    {
        var rows = TestSupport_BatchEditViewModelFactory.Rows(count: 3);
        var viewModel = TestSupport_BatchEditViewModelFactory.Create(rows);
        var heatField = viewModel.Fields.Single(field =>
            field.FieldKey == Enum_ReceivingBatchFieldKey.HeatLot
        );
        heatField.IsOverridden = true;
        heatField.NewValueText = "25-9999";

        var result = await viewModel.ApplyAsync();

        result.AppliedRows.Should().BeEquivalentTo(rows);
        rows.Should().OnlyContain(row => row.HasPendingBatchChange);
        result.BatchId.Should().MatchRegex("^B-\\d{8}-\\d{3}$");
    }

    [Fact]
    public async Task ApplyAsync_ShouldBlockAWarning_WhenItWasNeverAcknowledged()
    {
        var viewModel = TestSupport_BatchEditViewModelFactory.Create(
            TestSupport_BatchEditViewModelFactory.Rows(),
            restrictedPart: true
        );
        OverridePart(viewModel, "MMC000767");

        var result = await viewModel.ApplyAsync();

        result.HasChanges.Should().BeFalse("the batch still needs its acknowledgement");

        viewModel.Acknowledge();
        var acknowledged = await viewModel.ApplyAsync();

        acknowledged.HasChanges.Should().BeTrue();
    }

    [Fact]
    public async Task ValidateAsync_ShouldLeaveEveryRowUntouched_WhenTheOperatorCancels()
    {
        var rows = TestSupport_BatchEditViewModelFactory.Rows(count: 3);
        var viewModel = TestSupport_BatchEditViewModelFactory.Create(rows);
        var heatField = viewModel.Fields.Single(field =>
            field.FieldKey == Enum_ReceivingBatchFieldKey.HeatLot
        );
        heatField.IsOverridden = true;
        heatField.NewValueText = "25-9999";

        await viewModel.ValidateAsync();

        rows.Should().OnlyContain(row => row.HeatLotNumber == "25-1043");
        rows.Should().OnlyContain(row => !row.HasPendingBatchChange);
    }

    [Fact]
    public async Task ValidateAsync_ShouldLeaveTheSkidsUnchanged_WhenAValidPartIsTypedButNeverApplied()
    {
        var rows = TestSupport_BatchEditViewModelFactory.Rows(count: 3);
        foreach (var row in rows)
        {
            row.PartDescription = "OLD DESCRIPTION";
            row.UnitOfMeasure = "EA";
            row.PartType = "Standard";
        }

        var viewModel = TestSupport_BatchEditViewModelFactory.Create(rows);
        OverridePart(viewModel, "MMC000767");

        await viewModel.ValidateAsync();

        rows.Should().OnlyContain(row => row.PartID == "MMC000659");
        rows.Should().OnlyContain(row => row.PartDescription == "OLD DESCRIPTION");
        rows.Should().OnlyContain(row => row.UnitOfMeasure == "EA");
        rows.Should().OnlyContain(row => row.PartType == "Standard");
        rows.Should().OnlyContain(row => !row.HasPendingBatchChange);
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
