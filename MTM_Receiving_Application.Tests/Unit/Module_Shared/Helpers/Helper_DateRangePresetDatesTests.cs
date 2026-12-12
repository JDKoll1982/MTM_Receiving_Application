using System;
using System.Globalization;
using FluentAssertions;
using MTM_Receiving_Application.Module_Shared.Helpers;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.Helpers;

/// <summary>
/// The five quick picks in the shared date-range flyout. They decide what a page then queries, so each one
/// is checked at the day it would surprise: a week that starts on a Sunday, a quarter that starts before the
/// month it is picked in, and a pick whose name nothing matches.
/// </summary>
public sealed class Helper_DateRangePresetDatesTests
{
    [Fact]
    public void Resolve_ShouldPutTheSameDayAtBothEnds_WhenThePickIsToday()
    {
        var (start, end) = Helper_DateRangePresetDates.Resolve(
            Helper_DateRangePresetDates.Today,
            new DateTime(2026, 12, 11)
        );

        start.Should().Be(new DateTime(2026, 12, 11));
        end.Should().Be(new DateTime(2026, 12, 11));
    }

    [Fact]
    public void Resolve_ShouldPutTheDayBeforeAtBothEnds_WhenThePickIsYesterday()
    {
        var (start, end) = Helper_DateRangePresetDates.Resolve(
            Helper_DateRangePresetDates.Yesterday,
            new DateTime(2026, 12, 11)
        );

        start.Should().Be(new DateTime(2026, 12, 10));
        end.Should().Be(new DateTime(2026, 12, 10));
    }

    [Theory]
    [InlineData(2026, 12, 9, "2026-12-06", "2026-12-12")]
    [InlineData(2026, 12, 13, "2026-12-13", "2026-12-19")]
    public void Resolve_ShouldSpanSundayThroughSaturday_WhenThePickIsWeek(
        int year,
        int month,
        int day,
        string expectedStart,
        string expectedEnd
    )
    {
        var (start, end) = Helper_DateRangePresetDates.Resolve(
            Helper_DateRangePresetDates.Week,
            new DateTime(year, month, day)
        );

        start.Should().Be(DateTime.Parse(expectedStart, CultureInfo.InvariantCulture));
        end.Should().Be(DateTime.Parse(expectedEnd, CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData(2026, 2, 15, "2026-01-01", "2026-03-31")]
    [InlineData(2026, 12, 11, "2026-10-01", "2026-12-31")]
    public void Resolve_ShouldSpanTheWholeQuarter_WhenThePickIsQuarter(
        int year,
        int month,
        int day,
        string expectedStart,
        string expectedEnd
    )
    {
        var (start, end) = Helper_DateRangePresetDates.Resolve(
            Helper_DateRangePresetDates.Quarter,
            new DateTime(year, month, day)
        );

        start.Should().Be(DateTime.Parse(expectedStart, CultureInfo.InvariantCulture));
        end.Should().Be(DateTime.Parse(expectedEnd, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Resolve_ShouldSpanTheLastTwelveMonths_WhenThePickIsAll()
    {
        var (start, end) = Helper_DateRangePresetDates.Resolve(
            Helper_DateRangePresetDates.All,
            new DateTime(2026, 12, 11)
        );

        start.Should().Be(new DateTime(2025, 12, 11));
        end.Should().Be(new DateTime(2026, 12, 11));
    }

    [Fact]
    public void Resolve_ShouldSpanTheLastTwelveMonths_WhenThePickIsUnknown()
    {
        var (start, end) = Helper_DateRangePresetDates.Resolve("LastFortnight", new DateTime(2026, 12, 11));

        start.Should().Be(new DateTime(2025, 12, 11));
        end.Should().Be(new DateTime(2026, 12, 11));
    }

    [Fact]
    public void Resolve_ShouldDropTheTimeOfDay_WhenTheDayIsNotMidnight()
    {
        var (start, end) = Helper_DateRangePresetDates.Resolve(
            Helper_DateRangePresetDates.Today,
            new DateTime(2026, 12, 11, 17, 39, 44)
        );

        start.Should().Be(new DateTime(2026, 12, 11));
        end.Should().Be(new DateTime(2026, 12, 11));
    }

    [Fact]
    public void Keys_ShouldBeTheFivePicksTheFlyoutShows_WhenTheyAreReadInOrder()
    {
        Helper_DateRangePresetDates.Keys.Should().Equal("Today", "Yesterday", "Week", "Quarter", "All");
    }
}
