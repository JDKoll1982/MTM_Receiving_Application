using System;
using System.Collections.Generic;
using FluentAssertions;
using MTM_Receiving_Application.Module_Receiving.Helpers;
using MTM_Receiving_Application.Module_Receiving.Models;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.Helpers;

/// <summary>
/// Covers the acknowledgement that gates an out-of-tolerance batch, including the two things it must
/// never do: clear a Block finding, or survive a change to the batch it was given for.
/// </summary>
public sealed class Helper_ReceivingBatchAcknowledgementTests
{
    [Fact]
    public void AcknowledgeAll_ShouldClearEveryConfirmFinding_WithOneAcknowledgement()
    {
        var findings = new List<Model_ReceivingBatchFinding>
        {
            Confirm(Enum_ReceivingBatchFieldKey.PartId, "Part.Approximate"),
            Confirm(Enum_ReceivingBatchFieldKey.PartId, "Part.Restricted"),
            Confirm(Enum_ReceivingBatchFieldKey.WeightQuantity, "Reconciliation.OutsideTolerance"),
        };
        var acknowledgement = new Helper_ReceivingBatchAcknowledgement();

        acknowledgement.AcknowledgeAll(findings);

        acknowledgement.IsSatisfied(findings).Should().BeTrue();
        findings.Should().OnlyContain(finding => finding.IsAcknowledged);
    }

    [Fact]
    public void IsSatisfied_ShouldStayFalse_WhenOnlySomeConfirmFindingsAreAcknowledged()
    {
        var acknowledgedFinding = Confirm(
            Enum_ReceivingBatchFieldKey.PartId,
            "Part.Approximate"
        );
        var laterFinding = Confirm(
            Enum_ReceivingBatchFieldKey.WeightQuantity,
            "Reconciliation.OutsideTolerance"
        );
        var acknowledgement = new Helper_ReceivingBatchAcknowledgement();

        acknowledgement.AcknowledgeAll((Model_ReceivingBatchFinding[])[acknowledgedFinding]);

        acknowledgement.IsSatisfied((Model_ReceivingBatchFinding[])[acknowledgedFinding, laterFinding]).Should().BeFalse();
    }

    [Fact]
    public void AcknowledgeAll_ShouldLeaveABlockFindingBlocking_WhenTheBatchIsAcknowledged()
    {
        var block = new Model_ReceivingBatchFinding
        {
            Severity = Enum_ReceivingBatchSeverity.Block,
            FieldKey = Enum_ReceivingBatchFieldKey.PartId,
            MessageKey = "Part.NoExactMatch",
            Message = "Part MMC999999 has no exact match.",
            AffectedLoadNumbers = (string[])["1"],
        };
        var confirm = Confirm(Enum_ReceivingBatchFieldKey.PartId, "Part.Approximate");
        var acknowledgement = new Helper_ReceivingBatchAcknowledgement();

        acknowledgement.AcknowledgeAll((Model_ReceivingBatchFinding[])[block, confirm]);

        block.IsAcknowledged.Should().BeFalse();
        Helper_ReceivingBatchAcknowledgement.HasBlocking((Model_ReceivingBatchFinding[])[block, confirm]).Should().BeTrue();
        acknowledgement.IsSatisfied((Model_ReceivingBatchFinding[])[block, confirm]).Should().BeFalse();
    }

    [Fact]
    public void Invalidate_ShouldDiscardTheAcknowledgement_WhenTheBatchChanges()
    {
        var findings = new List<Model_ReceivingBatchFinding>
        {
            Confirm(Enum_ReceivingBatchFieldKey.WeightQuantity, "Reconciliation.OutsideTolerance"),
        };
        var acknowledgement = new Helper_ReceivingBatchAcknowledgement();
        acknowledgement.AcknowledgeAll(findings);

        acknowledgement.Invalidate();

        acknowledgement.IsEmpty.Should().BeTrue();
        acknowledgement.IsSatisfied(findings).Should().BeFalse();
    }

    [Fact]
    public void IsSatisfied_ShouldBeTrue_WhenThereIsNothingToAcknowledge()
    {
        new Helper_ReceivingBatchAcknowledgement().IsSatisfied((Model_ReceivingBatchFinding[])[]).Should().BeTrue();
    }

    private static Model_ReceivingBatchFinding Confirm(
        Enum_ReceivingBatchFieldKey fieldKey,
        string messageKey) =>
        new()
        {
            Severity = Enum_ReceivingBatchSeverity.Confirm,
            FieldKey = fieldKey,
            MessageKey = messageKey,
            Message = "Confirm this.",
            AffectedLoadNumbers = (string[])["1", "2"],
        };
}
