using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.ViewModels;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.ViewModels;

/// <summary>
/// Covers field application: the nine fields, the untouched field, how mixed and blank values read,
/// the five operations, and the refusal to drive a row below zero.
/// </summary>
public sealed class ViewModel_Receiving_BatchEditFieldTests
{
    [Fact]
    public void Fields_ShouldOfferTheNinePinnedFields_WithPoNumberOffByDefault()
    {
        var viewModel = TestSupport_BatchEditViewModelFactory.Create(
            TestSupport_BatchEditViewModelFactory.Rows()
        );

        viewModel
            .Fields.Select(field => field.FieldKey)
            .Should()
            .BeEquivalentTo(Enumerable.Range(0, 9).Select(index => (Enum_ReceivingBatchFieldKey)index));

        viewModel
            .Fields.Single(field => field.FieldKey == Enum_ReceivingBatchFieldKey.PoNumber)
            .IsOverridden.Should()
            .BeFalse();
        viewModel.Fields.Should().OnlyContain(field => !field.IsOverridden);
    }

    [Fact]
    public async Task ApplyAsync_ShouldLeaveEveryRowsOwnValue_WhenTheFieldIsNotToggled()
    {
        var rows = TestSupport_BatchEditViewModelFactory.Rows();
        var viewModel = TestSupport_BatchEditViewModelFactory.Create(rows);
        var heatField = viewModel.Fields.Single(field =>
            field.FieldKey == Enum_ReceivingBatchFieldKey.HeatLot
        );
        heatField.IsOverridden = true;
        heatField.NewValueText = "25-9999";

        var result = await viewModel.ApplyAsync();

        result.HasChanges.Should().BeTrue();
        rows.Should().OnlyContain(row => row.HeatLotNumber == "25-9999");
        rows.Should().OnlyContain(row => row.PartID == "MMC000659");
    }

    [Fact]
    public void CurrentValueText_ShouldBeTheSharedValue_WhenEveryRowAgrees()
    {
        var viewModel = TestSupport_BatchEditViewModelFactory.Create(
            TestSupport_BatchEditViewModelFactory.Rows()
        );

        viewModel
            .Fields.Single(field => field.FieldKey == Enum_ReceivingBatchFieldKey.HeatLot)
            .CurrentValueText.Should()
            .Be("25-1043");
    }

    [Fact]
    public void CurrentValueText_ShouldBeTheMixedLiteral_WhenTheRowsDisagree()
    {
        var rows = TestSupport_BatchEditViewModelFactory.Rows();
        rows[1].HeatLotNumber = "25-2000";
        rows[2].HeatLotNumber = "25-3000";
        var viewModel = TestSupport_BatchEditViewModelFactory.Create(rows);

        viewModel
            .Fields.Single(field => field.FieldKey == Enum_ReceivingBatchFieldKey.HeatLot)
            .CurrentValueText.Should()
            .Contain("3", "the count of distinct values belongs in the mixed literal");
    }

    [Fact]
    public void CurrentValueText_ShouldBeTheBlankLiteral_WhenEveryRowIsBlank()
    {
        var rows = TestSupport_BatchEditViewModelFactory.Rows();
        rows.ForEach(row => row.UserSetVariable = string.Empty);
        var viewModel = TestSupport_BatchEditViewModelFactory.Create(rows);

        viewModel
            .Fields.Single(field => field.FieldKey == Enum_ReceivingBatchFieldKey.UserSetVariable)
            .CurrentValueText.Should()
            .Be("(blank)");
    }

    [Theory]
    [InlineData(Enum_ReceivingBatchOperation.Set, 1000, 1000)]
    [InlineData(Enum_ReceivingBatchOperation.Add, 50, 45550)]
    [InlineData(Enum_ReceivingBatchOperation.Subtract, 50, 45450)]
    [InlineData(Enum_ReceivingBatchOperation.ScaleBy, 2, 91000)]
    [InlineData(Enum_ReceivingBatchOperation.Distribute, 900, 45800)]
    public async Task ApplyAsync_ShouldApplyTheNamedOperation_ForEachOperation(
        Enum_ReceivingBatchOperation operation,
        decimal operand,
        decimal expected)
    {
        var rows = TestSupport_BatchEditViewModelFactory.Rows(weight: 45500m);
        var viewModel = TestSupport_BatchEditViewModelFactory.Create(rows);
        var weightField = viewModel.Fields.Single(field =>
            field.FieldKey == Enum_ReceivingBatchFieldKey.WeightQuantity
        );
        weightField.IsOverridden = true;
        weightField.Operation = operation;
        weightField.NewValueText = operand.ToString(System.Globalization.CultureInfo.CurrentCulture);

        await viewModel.ApplyAsync();

        rows[0].WeightQuantity.Should().Be(expected);
    }

    [Fact]
    public async Task ApplyAsync_ShouldBlockDistribute_WhenTheRemainderCannotBePlaced()
    {
        var rows = TestSupport_BatchEditViewModelFactory.Rows(count: 3, packagesPerLoad: 1);
        var viewModel = TestSupport_BatchEditViewModelFactory.Create(rows);
        var packagesField = viewModel.Fields.Single(field =>
            field.FieldKey == Enum_ReceivingBatchFieldKey.PackagesPerLoad
        );
        packagesField.IsOverridden = true;
        packagesField.Operation = Enum_ReceivingBatchOperation.Distribute;
        packagesField.NewValueText = "10";

        await viewModel.ValidateAsync();

        viewModel.Findings.Should().Contain(finding =>
            finding.Severity == Enum_ReceivingBatchSeverity.Block
            && finding.FieldKey == Enum_ReceivingBatchFieldKey.PackagesPerLoad
        );
        viewModel.CanApply.Should().BeFalse();
    }

    [Fact]
    public async Task ValidateAsync_ShouldBlockAndNameTheSkids_WhenTheChangeDrivesARowNegative()
    {
        var rows = TestSupport_BatchEditViewModelFactory.Rows(count: 2, weight: 100m);
        var viewModel = TestSupport_BatchEditViewModelFactory.Create(rows);
        var weightField = viewModel.Fields.Single(field =>
            field.FieldKey == Enum_ReceivingBatchFieldKey.WeightQuantity
        );
        weightField.IsOverridden = true;
        weightField.Operation = Enum_ReceivingBatchOperation.Subtract;
        weightField.NewValueText = "500";

        await viewModel.ValidateAsync();

        var blocks = viewModel
            .Findings.Where(finding =>
                finding.Severity == Enum_ReceivingBatchSeverity.Block
                && finding.FieldKey == Enum_ReceivingBatchFieldKey.WeightQuantity
            )
            .ToList();

        blocks.Should().HaveCount(2, "each affected skid is named in its own finding");
        blocks
            .SelectMany(finding => finding.AffectedLoadNumbers)
            .Should()
            .BeEquivalentTo(["1", "2"]);
        viewModel.CanApply.Should().BeFalse();
    }
}
