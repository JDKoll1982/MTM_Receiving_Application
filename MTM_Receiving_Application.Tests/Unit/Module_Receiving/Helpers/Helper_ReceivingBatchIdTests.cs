using System;
using FluentAssertions;
using MTM_Receiving_Application.Module_Receiving.Helpers;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.Helpers;

/// <summary>
/// Covers the batch identity, which is the only thing that tells two batches saved on the same day
/// apart once both are in the reprint history.
/// </summary>
public sealed class Helper_ReceivingBatchIdTests
{
    private static readonly DateTime s_dayOne = new(2099, 10, 2, 9, 0, 0, DateTimeKind.Local);

    // The counter is process-wide by design, so each test that cares about the sequence uses a day
    // of its own rather than assuming where the counter started.
    private static readonly DateTime s_patternDay = new(2099, 10, 4, 9, 0, 0, DateTimeKind.Local);

    [Fact]
    public void Next_ShouldFollowThePinnedPattern_ForTheFirstBatchOfADay()
    {
        var id = Helper_ReceivingBatchId.Next(s_patternDay);

        id.Should().MatchRegex("^B-20991004-\\d{3}$");
    }

    [Fact]
    public void Next_ShouldNeverRepeat_WhenCalledTwiceOnTheSameDay()
    {
        var first = Helper_ReceivingBatchId.Next(s_dayOne);
        var second = Helper_ReceivingBatchId.Next(s_dayOne);

        second.Should().NotBe(first);
    }

    [Fact]
    public void Next_ShouldRestartTheSequence_WhenTheDateChanges()
    {
        Helper_ReceivingBatchId.Next(s_dayOne);
        Helper_ReceivingBatchId.Next(s_dayOne);

        var nextDay = Helper_ReceivingBatchId.Next(s_dayOne.AddDays(1));

        nextDay.Should().Be("B-20991003-001");
    }

    [Theory]
    [InlineData(1, "B-20991002-001")]
    [InlineData(42, "B-20991002-042")]
    [InlineData(999, "B-20991002-999")]
    public void Format_ShouldPadTheSequenceToThreeDigits_ForEachGivenSequence(
        int sequence,
        string expected)
    {
        Helper_ReceivingBatchId
            .Format(new DateOnly(2099, 10, 2), sequence)
            .Should()
            .Be(expected);
    }

    [Fact]
    public void Format_ShouldRefuseASequenceBelowOne_WhenCalledWithZero()
    {
        var format = () => Helper_ReceivingBatchId.Format(new DateOnly(2099, 10, 2), 0);

        format.Should().Throw<ArgumentOutOfRangeException>();
    }
}
