using FluentAssertions;
using MTM_Receiving_Application.Module_Core.Models.Systems;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.ViewModels;

public sealed class ViewModel_Shared_VersionStatusTests
{
    [Fact]
    public void DisplayText_ShouldTrimTheTrailingZero_WhenTheApplicationVersionHasFourParts()
    {
        new Model_AppVersion("7.0.0.0", "7.0.0").DisplayText.Should().Be("v7.0.0");
    }

    [Fact]
    public void IsCurrent_ShouldIgnoreTrailingZeroComponents_WhenComparingVersions()
    {
        new Model_AppVersion("7.0.0.0", "7.0").IsCurrent.Should().BeTrue();
        new Model_AppVersion("7.0.0", "6.1.0").IsCurrent.Should().BeFalse();
    }

    [Fact]
    public void IsCurrent_ShouldBeFalse_WhenTheDatabaseVersionWasNotRead()
    {
        new Model_AppVersion("7.0.0", null).IsCurrent.Should().BeFalse();
    }
}
