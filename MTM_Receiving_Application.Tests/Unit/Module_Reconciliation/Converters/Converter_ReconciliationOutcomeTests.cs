using System;
using FluentAssertions;
using MTM_Receiving_Application.Module_Reconciliation.Converters;
using MTM_Receiving_Application.Module_Reconciliation.Models;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Reconciliation.Converters;

/// <summary>
/// The outcome text and row colour the spec pins (FR-032, FR-050); these two converters are the only
/// place the strings and colours exist.
/// </summary>
public sealed class Converter_ReconciliationOutcomeTests
{
    [Theory]
    [InlineData(Enum_ReconciliationOutcome.Unchanged, "Unchanged")]
    [InlineData(Enum_ReconciliationOutcome.Updated, "Updated")]
    [InlineData(Enum_ReconciliationOutcome.ExtraSurplus, "Extra Surplus")]
    [InlineData(Enum_ReconciliationOutcome.NotEnough, "Not Enough")]
    [InlineData(Enum_ReconciliationOutcome.NotFound, "NotFound")]
    [InlineData(Enum_ReconciliationOutcome.Skipped, "Skipped")]
    [InlineData(Enum_ReconciliationOutcome.Error, "Error")]
    [InlineData(Enum_ReconciliationOutcome.ManuallySet, "Manually Set")]
    public void OutcomeText_ShouldReturnThePinnedString_ForEveryOutcome(
        Enum_ReconciliationOutcome outcome,
        string expected
    )
    {
        var converter = new Converter_ReconciliationOutcomeText();

        converter.Convert(outcome, typeof(string), null!, string.Empty).Should().Be(expected);
    }

    [Fact]
    public void OutcomeText_ShouldReturnEmpty_WhenTheValueIsNotAnOutcome()
    {
        var converter = new Converter_ReconciliationOutcomeText();

        converter.Convert("Updated", typeof(string), null!, string.Empty).Should().Be(string.Empty);
    }

    [Fact]
    public void OutcomeText_ShouldRefuseToConvertBack_WhenTheViewWritesText()
    {
        var converter = new Converter_ReconciliationOutcomeText();

        var act = () => converter.ConvertBack("Updated", typeof(Enum_ReconciliationOutcome), null!, string.Empty);

        act.Should().Throw<NotSupportedException>();
    }

    [Fact]
    public void OutcomeBrush_ShouldRefuseToConvertBack_WhenTheViewWritesAColour()
    {
        var converter = new Converter_ReconciliationOutcomeBrush();

        var act = () =>
            converter.ConvertBack(
                null!,
                typeof(Enum_ReconciliationOutcome),
                null!,
                string.Empty
            );

        act.Should().Throw<NotSupportedException>();
    }
}
