using FluentAssertions;
using MTM_Receiving_Application.Module_Core.Helpers;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Core.Helpers;

public sealed class Helper_SearchTokensTests
{
    [Fact]
    public void Split_ShouldReturnTrimmedTerms_WhenSeparatorIsPresent()
    {
        Helper_SearchTokens
            .Split(" 12/01/2026 | Dalco || MMC0000228 ", '|')
            .Should()
            .Equal("12/01/2026", "Dalco", "MMC0000228");
    }

    [Fact]
    public void MatchesAll_ShouldRequireEveryTerm_WhenSeveralTermsAreTyped()
    {
        Helper_SearchTokens
            .MatchesAll("date|Dalco|part", '|', term => term is "date" or "Dalco" or "part")
            .Should()
            .BeTrue();
        Helper_SearchTokens
            .MatchesAll("date|Dalco|part", '|', term => term is "date" or "part")
            .Should()
            .BeFalse("a term with no matching field must reject the row");
    }

    [Fact]
    public void NormalizeDelimiter_ShouldFallbackToPipe_WhenTheValueIsNotAnAllowedSeparator()
    {
        Helper_SearchTokens.NormalizeDelimiter("A").Should().Be(Helper_SearchTokens.DefaultDelimiter);
        Helper_SearchTokens.NormalizeDelimiter("§").Should().Be('§');
        Helper_SearchTokens.IsAllowedDelimiter('1').Should().BeFalse();
    }
}
