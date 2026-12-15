using FluentAssertions;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_LabelPrinting.Services;
using MTM_Receiving_Application.Module_Shared.Settings;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.Services;

public sealed class Helper_BlankLabelCatalogTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Resolve_ShouldReturnReceiving_WhenTypeIsBlank(string? blankLabelType)
    {
        var definition = Helper_BlankLabelCatalog.Resolve(blankLabelType);

        definition.Kind.Should().Be(Enum_BlankLabelType.Receiving);
        definition.DisplayName.Should().Be("Receiving");
        definition.LabelKey.Should().Be(LabelCatalog.ReceivingKey);
        definition.IsCustom.Should().BeFalse();
    }

    [Theory]
    [InlineData("Receiving", Enum_BlankLabelType.Receiving, "Receiving", LabelCatalog.ReceivingKey)]
    [InlineData("mini receiving", Enum_BlankLabelType.ReceivingMini, "Mini Receiving", LabelCatalog.ReceivingMiniKey)]
    [InlineData("Master Receiving", Enum_BlankLabelType.Master, "Master Receiving", LabelCatalog.MasterKey)]
    [InlineData("DUNNAGE", Enum_BlankLabelType.Dunnage, "Dunnage", LabelCatalog.DunnageKey)]
    [InlineData("Mini Dunnage", Enum_BlankLabelType.DunnageMini, "Mini Dunnage", LabelCatalog.DunnageMiniKey)]
    [InlineData("Volvo", Enum_BlankLabelType.Volvo, "Volvo", LabelCatalog.VolvoKey)]
    public void Resolve_ShouldMapKnownTypes_ForEachAlias(
        string requested,
        Enum_BlankLabelType expectedKind,
        string expectedDisplayName,
        string expectedLabelKey
    )
    {
        var definition = Helper_BlankLabelCatalog.Resolve(requested);

        definition.Kind.Should().Be(expectedKind);
        definition.DisplayName.Should().Be(expectedDisplayName);
        definition.LabelKey.Should().Be(expectedLabelKey);
        definition.IsCustom.Should().BeFalse();
    }

    [Fact]
    public void Resolve_ShouldUseReceivingLayout_WhenTypeIsFreeHand()
    {
        var definition = Helper_BlankLabelCatalog.Resolve("  Loose Part  ");

        definition.Kind.Should().Be(Enum_BlankLabelType.Receiving);
        definition.DisplayName.Should().Be("Loose Part");
        definition.LabelKey.Should().Be(LabelCatalog.ReceivingKey);
        definition.IsCustom.Should().BeTrue();
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    [InlineData(50, 50)]
    [InlineData(51, 50)]
    [InlineData(999, 50)]
    public void ClampLabelCount_ShouldHoldWithinRange_ForEachCount(int requested, int expected)
    {
        Helper_BlankLabelCatalog.ClampLabelCount(requested).Should().Be(expected);
    }
}
