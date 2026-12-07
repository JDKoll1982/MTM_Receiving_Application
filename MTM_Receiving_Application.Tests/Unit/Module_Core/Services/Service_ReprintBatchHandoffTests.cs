using System;
using System.Threading;
using FluentAssertions;
using MTM_Receiving_Application.Module_Core.Models.Reprint;
using MTM_Receiving_Application.Module_Core.Services;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Core.Services;

/// <summary>
/// Covers the session-only batch handoff: one batch at a time, replaced by the next save, emptied
/// by Clear, and never persisted.
/// </summary>
public sealed class Service_ReprintBatchHandoffTests
{
    [Fact]
    public void Current_ShouldBeEmpty_BeforeAnythingIsSaved()
    {
        new Service_ReprintBatchHandoff().Current.Should().BeNull();
    }

    [Fact]
    public void Set_ShouldRaiseHandoffChanged_WhenABatchIsRecorded()
    {
        var service = new Service_ReprintBatchHandoff();
        var raised = 0;
        service.HandoffChanged += (_, _) => Interlocked.Increment(ref raised);

        service.Set(new Model_ReprintBatchHandoff { BatchId = "B-20261002-001" });

        raised.Should().Be(1);
        service.Current!.BatchId.Should().Be("B-20261002-001");
    }

    [Fact]
    public void Set_ShouldReplaceTheFirstBatch_WhenASecondSaveArrives()
    {
        var service = new Service_ReprintBatchHandoff();

        service.Set(new Model_ReprintBatchHandoff { BatchId = "B-20261002-001" });
        service.Set(new Model_ReprintBatchHandoff { BatchId = "B-20261002-002" });

        service.Current!.BatchId.Should().Be("B-20261002-002");
    }

    [Fact]
    public void Clear_ShouldEmptyTheHandoff_WhenInvoked()
    {
        var service = new Service_ReprintBatchHandoff();
        service.Set(new Model_ReprintBatchHandoff { BatchId = "B-20261002-001" });
        var raised = 0;
        service.HandoffChanged += (_, _) => Interlocked.Increment(ref raised);

        service.Clear();

        service.Current.Should().BeNull();
        raised.Should().Be(1);
    }

    [Fact]
    public void Set_ShouldRefuseNull_WhenCalledWithoutABatch()
    {
        var service = new Service_ReprintBatchHandoff();

        var set = () => service.Set(null!);

        set.Should().Throw<ArgumentNullException>();
    }
}
