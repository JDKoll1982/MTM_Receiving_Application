using FluentAssertions;
using MTM_Receiving_Application.Module_Shared.Models.Lookup;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.Models;

public class Model_SharedLookupValidationResultTests
{
    [Fact]
    public void CanonicalValue_ShouldReturnTheResolvedValue_WhenItHoldsSomething()
    {
        var result = new Model_SharedLookupValidationResult
        {
            ResolvedValue = "ABC-100",
            FormattedValue = "ABC-100-FORMATTED",
        };

        result.CanonicalValue.Should().Be("ABC-100");
    }

    [Fact]
    public void CanonicalValue_ShouldReturnTheFormattedValue_WhenTheResolvedValueIsBlank()
    {
        var result = new Model_SharedLookupValidationResult
        {
            ResolvedValue = "   ",
            FormattedValue = "ABC-100-FORMATTED",
        };

        result.CanonicalValue.Should().Be("ABC-100-FORMATTED");
    }

    [Fact]
    public void CanonicalValue_ShouldTrimSurroundingSpace_FromWhicheverValueItReturns()
    {
        var fromResolved = new Model_SharedLookupValidationResult
        {
            ResolvedValue = "  ABC-100  ",
            FormattedValue = "ignored",
        };
        var fromFormatted = new Model_SharedLookupValidationResult
        {
            ResolvedValue = string.Empty,
            FormattedValue = "\tABC-200 \r\n",
        };

        fromResolved.CanonicalValue.Should().Be("ABC-100");
        fromFormatted.CanonicalValue.Should().Be("ABC-200");
    }

    [Fact]
    public void CanonicalValue_ShouldBeEmpty_WhenNeitherValueHoldsAnything()
    {
        var result = new Model_SharedLookupValidationResult
        {
            ResolvedValue = string.Empty,
            FormattedValue = "   ",
        };

        result.CanonicalValue.Should().BeEmpty();
    }
}
