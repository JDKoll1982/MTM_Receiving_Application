using FluentAssertions;
using MTM_Receiving_Application.Module_Core.Data.InforVisual.Cache;

namespace MTM_Receiving_Application.Tests.Unit.Module_Core.Data.InforVisual;

public sealed class Helper_InforVisualRowDataTests
{
    [Fact]
    public async Task CreateReader_ShouldExposeMaterializedRows_WithNullsAsDbNull()
    {
        var rows = (IReadOnlyDictionary<string, object?>[])
        [
            new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                ["PoNumber"] = "PO-1",
                ["PoLine"] = 2,
                ["DueDate"] = null,
            },
        ];

        await using var reader = Helper_InforVisualRowData.CreateReader(rows);

        (await reader.ReadAsync()).Should().BeTrue();
        reader["PoNumber"].Should().Be("PO-1");
        reader["PoLine"].Should().Be(2);
        reader.IsDBNull(reader.GetOrdinal("DueDate")).Should().BeTrue();
        (await reader.ReadAsync()).Should().BeFalse();
    }

    [Fact]
    public async Task IsUnreachable_ShouldTreatTimeoutAndUncancelledQueriesAsUnreachable_AndOtherFaultsAsFailures()
    {
        Service_InforVisualErrorClassifier.IsUnreachable(new TimeoutException(), callerCancelled: false).Should().BeTrue();
        Service_InforVisualErrorClassifier
            .IsUnreachable(new OperationCanceledException(), callerCancelled: false)
            .Should()
            .BeTrue();
        Service_InforVisualErrorClassifier
            .IsUnreachable(new OperationCanceledException(), callerCancelled: true)
            .Should()
            .BeFalse();
        Service_InforVisualErrorClassifier.IsUnreachable(new InvalidOperationException(), callerCancelled: false)
            .Should()
            .BeFalse();

        await Task.CompletedTask;
    }
}
