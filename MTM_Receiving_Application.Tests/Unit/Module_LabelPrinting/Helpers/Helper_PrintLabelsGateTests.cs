using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_LabelPrinting.Helpers;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.Helpers;

public sealed class Helper_PrintLabelsGateTests
{
    private static Model_PrintLabelsGateInputs AllOpenInputs(
        IReadOnlyCollection<string>? unavailable = null
    ) => new(true, true, true, true, unavailable);

    [Theory]
    [InlineData("master-receiving-label")]
    [InlineData("master-non-inventoried-label")]
    [InlineData("master-volvo-label")]
    [InlineData("mini-part-labels")]
    [InlineData("volvo-label")]
    public void ResolveDisabledReason_ShouldDisableSignedInItems_WhenNobodySignedIn(
        string itemKey
    )
    {
        var inputs = new Model_PrintLabelsGateInputs(false, true, true, true);

        var reason = Helper_PrintLabelsGate.ResolveDisabledReason(itemKey, inputs);

        reason.Should().Be(Helper_PrintLabelsGate.SignedInRequiredReason);
    }

    [Fact]
    public void ResolveDisabledReason_ShouldEnableSignedInItems_WhenSignedIn()
    {
        var inputs = AllOpenInputs();

        var reason = Helper_PrintLabelsGate.ResolveDisabledReason(
            Helper_PrintLabelsCatalog.MasterVolvoLabelKey,
            inputs
        );

        reason.Should().BeNull();
    }

    [Fact]
    public void ResolveDisabledReason_ShouldDisableLotCodeCards_WhenNoRowNeedsACard()
    {
        var inputs = new Model_PrintLabelsGateInputs(true, true, true, false);

        var reason = Helper_PrintLabelsGate.ResolveDisabledReason(
            Helper_PrintLabelsCatalog.LotCodeCardsKey,
            inputs
        );

        reason.Should().Be(Helper_PrintLabelsGate.NoLotCodeCardsReason);
    }

    [Fact]
    public void ResolveDisabledReason_ShouldDisableSavedReceivingLabels_WhenQueueEmpty()
    {
        var inputs = new Model_PrintLabelsGateInputs(true, false, true, true);

        var reason = Helper_PrintLabelsGate.ResolveDisabledReason(
            Helper_PrintLabelsCatalog.PrintSavedLabelsReceivingKey,
            inputs
        );

        reason.Should().Be(Helper_PrintLabelsGate.NoReceivingSavedLabelsReason);
    }

    [Fact]
    public void ResolveDisabledReason_ShouldDisableSavedDunnageLabels_WhenQueueEmpty()
    {
        var inputs = new Model_PrintLabelsGateInputs(true, true, false, true);

        var reason = Helper_PrintLabelsGate.ResolveDisabledReason(
            Helper_PrintLabelsCatalog.PrintSavedLabelsDunnageKey,
            inputs
        );

        reason.Should().Be(Helper_PrintLabelsGate.NoDunnageSavedLabelsReason);
    }

    [Fact]
    public void ResolveDisabledReason_ShouldUseUnavailableReason_WhenServiceUnavailable()
    {
        var inputs = AllOpenInputs((string[])[Helper_PrintLabelsCatalog.RackLabelKey]);

        var reason = Helper_PrintLabelsGate.ResolveDisabledReason(
            Helper_PrintLabelsCatalog.RackLabelKey,
            inputs
        );

        reason.Should().Be(Helper_PrintLabelsGate.ServiceUnavailableReason);
    }

    [Theory]
    [InlineData("receiving-label")]
    [InlineData("rack-label")]
    [InlineData("end-of-day-report")]
    [InlineData("non-inventoried-book")]
    [InlineData("message-label")]
    public void ResolveDisabledReason_ShouldEnableAlwaysOnItems_WhenGateFactsAreFalse(
        string itemKey
    )
    {
        var inputs = new Model_PrintLabelsGateInputs(false, false, false, false);

        var reason = Helper_PrintLabelsGate.ResolveDisabledReason(itemKey, inputs);

        reason.Should().BeNull();
    }

    [Fact]
    public void Apply_ShouldSetIsEnabledAndTooltipReason_WhenApplied()
    {
        var panels = Helper_PrintLabelsCatalog.CreatePanels();
        var inputs = new Model_PrintLabelsGateInputs(false, false, false, false);

        Helper_PrintLabelsGate.Apply(panels, inputs);

        var savedDunnage = panels
            .SelectMany(panel => panel.Items)
            .Single(item => item.Key == Helper_PrintLabelsCatalog.PrintSavedLabelsDunnageKey);
        var rack = panels
            .SelectMany(panel => panel.Items)
            .Single(item => item.Key == Helper_PrintLabelsCatalog.RackLabelKey);

        savedDunnage.IsEnabled.Should().BeFalse();
        savedDunnage.DisabledReason.Should().Be(Helper_PrintLabelsGate.NoDunnageSavedLabelsReason);
        rack.IsEnabled.Should().BeTrue();
        rack.DisabledReason.Should().BeNull();
    }
}
