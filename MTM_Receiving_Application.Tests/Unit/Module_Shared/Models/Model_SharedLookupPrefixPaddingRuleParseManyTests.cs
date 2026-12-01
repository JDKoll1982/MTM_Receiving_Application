using FluentAssertions;
using MTM_Receiving_Application.Module_Shared.Models.Lookup;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.Models;

public class Model_SharedLookupPrefixPaddingRuleParseManyTests
{
    [Fact]
    public void ParseMany_ShouldKeepOnlyUsableRules_WhenSomeConfiguredRulesCannotPad()
    {
        const string json = """
            [
              { "Prefix": "MMC", "MaxLength": 10, "PadChar": "0", "IsEnabled": true },
              { "Prefix": "OFF", "MaxLength": 10, "IsEnabled": false },
              { "Prefix": "   ", "MaxLength": 10, "IsEnabled": true },
              { "Prefix": "ZERO", "MaxLength": 0, "IsEnabled": true }
            ]
            """;

        var rules = Model_SharedLookupPrefixPaddingRule.ParseMany(json);

        rules.Should().ContainSingle();
        rules[0].Prefix.Should().Be("MMC");
        rules[0].MaxLength.Should().Be(10);
        rules[0].PadCharacter.Should().Be('0');
    }

    [Fact]
    public void ParseMany_ShouldMatchPropertyNamesIgnoringCase_WhenTheStoredJsonUsesOtherCasing()
    {
        const string json = """
            [ { "prefix": "mmc", "maxlength": 8, "padchar": "X", "isenabled": true } ]
            """;

        var rules = Model_SharedLookupPrefixPaddingRule.ParseMany(json);

        rules.Should().ContainSingle();
        rules[0].Prefix.Should().Be("MMC");
        rules[0].MaxLength.Should().Be(8);
        rules[0].PadCharacter.Should().Be('X');
    }

    [Fact]
    public void ParseMany_ShouldReadNumbersWrittenAsText_WhenTheStoredJsonQuotesThem()
    {
        const string json = """
            [ { "Prefix": "MMC", "MaxLength": "12" } ]
            """;

        var rules = Model_SharedLookupPrefixPaddingRule.ParseMany(json);

        rules.Should().ContainSingle();
        rules[0].MaxLength.Should().Be(12);
    }

    [Fact]
    public void ParseMany_ShouldApplyTheShippedDefaults_WhenAPropertyIsAbsent()
    {
        const string json = """
            [ { "Prefix": "MMC" } ]
            """;

        var rules = Model_SharedLookupPrefixPaddingRule.ParseMany(json);

        rules.Should().ContainSingle();
        rules[0].MaxLength.Should().Be(10);
        rules[0].PadCharacter.Should().Be('0');
    }

    [Fact]
    public void ParseMany_ShouldReturnNoRules_WhenTheJsonIsBlankOrNotAnArray()
    {
        Model_SharedLookupPrefixPaddingRule.ParseMany(null).Should().BeEmpty();
        Model_SharedLookupPrefixPaddingRule.ParseMany("   ").Should().BeEmpty();
        Model_SharedLookupPrefixPaddingRule.ParseMany("""{ "Prefix": "MMC" }""").Should().BeEmpty();
    }

    [Fact]
    public void ParseMany_ShouldReturnNoRules_WhenTheJsonIsMalformed()
    {
        Model_SharedLookupPrefixPaddingRule.ParseMany("[ { \"Prefix\": ").Should().BeEmpty();
    }

    [Fact]
    public void AppliesTo_ShouldMatchIgnoringCase_WhenTheStoredPrefixDiffersInCaseFromTheValue()
    {
        var rule = new Model_SharedLookupPrefixPaddingRule { Prefix = "MMC", MaxLength = 10 };

        rule.AppliesTo("mmc1000").Should().BeTrue();
    }
}
