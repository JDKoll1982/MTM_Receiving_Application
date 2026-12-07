using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using MySql.Data.MySqlClient;
using MTM_Receiving_Application.Module_Core.Models.Reprint;
using MTM_Receiving_Application.Module_Receiving.Data;
using MTM_Receiving_Application.Tests.Integration.Database.StoredProcedureCoverage;
using Xunit;

namespace MTM_Receiving_Application.Tests.Integration.Database;

/// <summary>
/// Drives <see cref="Dao_ReceivingLoad.GetReprintHistoryAsync"/> through the deployed scratch schema:
/// the four columns the reprint query gained (location, the history write time, the queue owner and
/// the queue time), the new <c>location</c> search branch, and the fact that <c>already_queued</c>
/// still follows <c>is_reprint = 1</c>.
/// </summary>
/// <remarks>
/// Every row carries a <c>TEST-</c> prefix and is deleted on disposal. The test skips when no MySQL
/// server is reachable, as the stored procedure coverage tests do.
/// </remarks>
[Collection(StoredProcedureCoverageCollection.Name)]
public sealed class Dao_ReceivingLoadReprintTests : StoredProcedureTestBase, IAsyncLifetime
{
    // created_at is a TIMESTAMP, so the sentinel has to stay inside its 2038-01-19 ceiling.
    private static readonly DateTime s_transactionDate = new(2037, 6, 15);
    private static readonly DateTime s_writtenAt = new(2037, 6, 15, 8, 45, 0);
    private static readonly DateTime s_queuedAt = new(2037, 6, 16, 10, 15, 0);

    private string _partId = string.Empty;
    private string _location = string.Empty;
    private string _heat = string.Empty;
    private string _loadId = string.Empty;
    private string _queuedUser = string.Empty;

    public Dao_ReceivingLoadReprintTests(StoredProcedureTestDatabase database)
        : base(database)
    {
    }

    public Task InitializeAsync()
    {
        var token = UniqueToken("TEST-RPT-");
        _partId = token + "-PART";
        _location = token + "-LOC";
        _heat = token + "-HEAT";
        _queuedUser = token + "-USER";
        _loadId = Guid.NewGuid().ToString();
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        if (Database.ConnectionString is null)
        {
            return;
        }

        await ExecuteSqlAsync(
            "DELETE FROM receiving_label_data WHERE part_id = @partId;",
            new MySqlParameter("@partId", _partId));
        await ExecuteSqlAsync(
            "DELETE FROM receiving_history WHERE part_id = @partId;",
            new MySqlParameter("@partId", _partId));
    }

    [SkippableFact]
    public async Task GetReprintHistoryAsync_ShouldMapLocationHeatQueuedByAndQueuedAt_WhenTheRowIsQueuedForReprint()
    {
        SkipWhenUnavailable();
        await SeedHistoryAsync();
        await SeedQueueRowAsync(isReprint: 1);

        var rows = await LoadAsync("part", _partId);

        var row = rows.Should().ContainSingle().Subject;
        row.Location.Should().Be(_location);
        row.HeatLot.Should().Be(_heat);
        row.CreatedAt.Should().Be(s_writtenAt);
        row.QueuedBy.Should().Be(_queuedUser);
        row.QueuedAt.Should().Be(s_queuedAt);
        row.AlreadyQueued.Should().BeTrue();
    }

    [SkippableFact]
    public async Task GetReprintHistoryAsync_ShouldReturnTheSeededRow_WhenSearchingByLocation()
    {
        SkipWhenUnavailable();
        await SeedHistoryAsync();

        var rows = await LoadAsync("location", _location);

        rows.Should().ContainSingle().Which.Part.Should().Be(_partId);
    }

    [SkippableFact]
    public async Task GetReprintHistoryAsync_ShouldLeaveAlreadyQueuedFalse_WhenTheQueueRowIsNotAReprint()
    {
        SkipWhenUnavailable();
        await SeedHistoryAsync();
        await SeedQueueRowAsync(isReprint: 0);

        var rows = await LoadAsync("part", _partId);

        var row = rows.Should().ContainSingle().Subject;
        row.AlreadyQueued.Should().BeFalse();
        row.QueuedBy.Should().BeEmpty();
        row.QueuedAt.Should().BeNull();
    }

    private async Task<IReadOnlyList<Model_ReprintHistoryRow>> LoadAsync(
        string searchBy,
        string searchText)
    {
        var dao = new Dao_ReceivingLoad(ConnectionString);
        var result = await dao.GetReprintHistoryAsync(
            new Model_ReprintHistoryFilter
            {
                StartDate = s_transactionDate,
                EndDate = s_transactionDate,
                SearchBy = searchBy,
                SearchText = searchText,
            }
        );

        result.IsSuccess.Should().BeTrue(result.ErrorMessage);
        return result.Data ?? [];
    }

    private Task SeedHistoryAsync() =>
        ExecuteSqlAsync(
            "INSERT INTO receiving_history "
                + "(load_id, quantity, part_id, employee_number, heat, transaction_date, "
                + "initial_location, label_number, created_at) "
                + "VALUES (@loadId, 1, @partId, 9001, @heat, @transactionDate, @location, 1, @createdAt);",
            new MySqlParameter("@loadId", _loadId),
            new MySqlParameter("@partId", _partId),
            new MySqlParameter("@heat", _heat),
            new MySqlParameter("@transactionDate", s_transactionDate),
            new MySqlParameter("@location", _location),
            new MySqlParameter("@createdAt", s_writtenAt));

    private Task SeedQueueRowAsync(int isReprint) =>
        ExecuteSqlAsync(
            "INSERT INTO receiving_label_data "
                + "(part_id, quantity, transaction_date, employee_number, user_id, is_reprint, "
                + "load_id, created_at) "
                + "VALUES (@partId, 1, @transactionDate, 9001, @userId, @isReprint, @loadId, @createdAt);",
            new MySqlParameter("@partId", _partId),
            new MySqlParameter("@transactionDate", s_transactionDate),
            new MySqlParameter("@userId", _queuedUser),
            new MySqlParameter("@isReprint", isReprint),
            new MySqlParameter("@loadId", _loadId),
            new MySqlParameter("@createdAt", s_queuedAt));
}
