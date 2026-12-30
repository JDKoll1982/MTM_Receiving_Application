using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using MySql.Data.MySqlClient;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Receiving.Data;
using MTM_Receiving_Application.Module_Receiving.Helpers;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Tests.Integration.Database.StoredProcedures;
using Xunit;

namespace MTM_Receiving_Application.Tests.Integration.Database;

/// <summary>
/// Drives the history read and the edit batch against the schema named by the test connection string:
/// a history row reads back its recorded weight, quantity, receipt date, transaction date and part type,
/// and an edit writes only the field the operator changed (FR-001, FR-002, FR-003).
/// </summary>
/// <remarks>
/// The schema under test is whatever the connection string in
/// <c>MTM_TEST_MYSQL_CONNECTION_STRING</c> (or <c>MTM_MYSQL_CONNECTION_STRING</c>) names, so point
/// it at <c>mtm_receiving_application_test</c>. Every row written here is prefixed <c>TEST-</c> and
/// is deleted on disposal. When no connection string is set, or the target schema is not a test
/// schema, the test reports success without touching a database.
/// </remarks>
public sealed class ReceivingHistoryEditSaveTests : StoredProcedureIntegrationTestBase, IAsyncLifetime
{
    private static readonly DateTime s_transactionDate = new(2026, 3, 10);
    private static readonly DateTime s_receivedDate = new(2026, 3, 9, 11, 22, 33);
    private static readonly DateTime s_createdAt = new(2026, 3, 11, 9, 0, 0);

    private readonly List<int> _createdHistoryIds = [];

    private string? _connectionString;
    private int _employeeNumber;

    public Task InitializeAsync()
    {
        _connectionString = TryGetIntegrationConnectionString();
        _employeeNumber = Random.Shared.Next(900_000, 999_999);
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        var connectionString = _connectionString;
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return;
        }

        foreach (var historyId in _createdHistoryIds)
        {
            await ExecuteSqlNonQueryAsync(
                connectionString,
                "DELETE FROM receiving_history WHERE id = @historyId;",
                new MySqlParameter("@historyId", historyId)
            );
        }
    }

    [Fact]
    public async Task GetAllAsync_ShouldReturnTheRecordedValues_WhenTheHistoryRowHasDistinctWeightQuantityDatesAndPartType()
    {
        var connectionString = _connectionString;
        if (string.IsNullOrWhiteSpace(connectionString) || !IsTestSchema(connectionString))
        {
            return;
        }

        var suffix = CreateUniqueSuffix();
        var historyId = await SeedHistoryRowAsync(
            connectionString,
            $"TEST-{suffix}",
            weightQuantity: 12.75m,
            quantity: 13,
            partType: "Coil",
            initialLocation: "V-F0-07",
            heat: $"TEST-HEAT-{suffix}"
        );

        var storedRow = await ReadHistoryReadRowAsync(connectionString, historyId);
        Convert.ToInt32(storedRow["quantity"]).Should().Be(13);
        Convert.ToDateTime(storedRow["received_date"]).Should().Be(s_receivedDate);
        Convert.ToDateTime(storedRow["transaction_date"]).Should().Be(s_transactionDate);
        (storedRow["part_type"] as string).Should().Be("Coil");

        var load = await ReloadAsync(connectionString, historyId);
        load.WeightQuantity
            .Should()
            .Be(13m, "Edit Mode reads the quantity column instead of weight_quantity");
        load.WeightQuantity.Should().NotBe(12.75m);
        load.ReceivedDate
            .Should()
            .Be(s_receivedDate, "the read must not substitute the creation time for the receipt date");
        load.PartType.Should().Be("Coil");
    }

    [Fact]
    public async Task ApplyEditBatchAsync_ShouldChangeOnlyTheLocation_WhenOnlyTheLocationOfAHistoryRowIsEdited()
    {
        var connectionString = _connectionString;
        if (string.IsNullOrWhiteSpace(connectionString) || !IsTestSchema(connectionString))
        {
            return;
        }

        var suffix = CreateUniqueSuffix();
        var historyId = await SeedHistoryRowAsync(
            connectionString,
            $"TEST-{suffix}",
            weightQuantity: 12.75m,
            quantity: 13,
            partType: "Sheet",
            initialLocation: "V-OLD-01",
            heat: $"TEST-HEAT-{suffix}"
        );

        var loaded = await ReloadAsync(connectionString, historyId);
        var snapshot = Model_ReceivingEditSnapshot.Capture(loaded);
        loaded.InitialLocation = "V-NEW-02";

        var pendingEdits = Helper_Receiving_EditDiff.BuildPendingEditSet(
            (Model_ReceivingLoad[])[loaded],
            new Dictionary<string, Model_ReceivingEditSnapshot>(StringComparer.Ordinal)
            {
                [snapshot.Key] = snapshot,
            }
        );

        pendingEdits.HasFailure.Should().BeFalse();
        pendingEdits.ChangedRows.Should().ContainSingle().Which.Should().BeSameAs(loaded);
        pendingEdits
            .ChangedFieldsByKey[snapshot.Key]
            .Should()
            .Equal(nameof(Model_ReceivingLoad.InitialLocation));

        var dao = new Dao_ReceivingLoad(connectionString);
        var saveResult = await dao.ApplyEditBatchAsync(
            Enum_DataSourceType.History,
            pendingEdits.ChangedRows,
            pendingEdits.ChangedFieldsByKey,
            pendingEdits.DeletedRows
        );

        saveResult.IsSuccess.Should().BeTrue(saveResult.ErrorMessage);
        saveResult.Data.Should().NotBeNull();
        saveResult.Data!.ConfirmedUpdateCount.Should().Be(1);
        saveResult.Data.ConfirmedDeleteCount.Should().Be(0);

        var reloaded = await ReloadAsync(connectionString, historyId);
        reloaded.InitialLocation.Should().Be("V-NEW-02");
        reloaded.WeightQuantity.Should().Be(13m);
        reloaded.ReceivedDate.Should().Be(s_receivedDate);
        reloaded.PartType.Should().Be("Sheet");

        var storedRow = await ReadHistoryReadRowAsync(connectionString, historyId);
        Convert.ToInt32(storedRow["quantity"]).Should().Be(13);
        Convert.ToDateTime(storedRow["received_date"]).Should().Be(s_receivedDate);
        Convert.ToDateTime(storedRow["transaction_date"])
            .Should()
            .Be(s_transactionDate, "the record must stay under its original transaction date");
        (storedRow["part_type"] as string).Should().Be("Sheet");

        var today = DateTime.Today;
        if (today != s_transactionDate)
        {
            var todayRead = await dao.GetAllAsync(today, today);
            todayRead.IsSuccess.Should().BeTrue(todayRead.ErrorMessage);
            (todayRead.Data ?? [])
                .Should()
                .NotContain(load => load.HistoryRecordID == historyId);
        }
    }

    [Fact]
    public async Task ApplyEditBatchAsync_ShouldKeepTheStoredPartTypeEmpty_WhenTheHistoryRecordPartTypeIsEmptyAndAnotherFieldIsSaved()
    {
        var connectionString = _connectionString;
        if (string.IsNullOrWhiteSpace(connectionString) || !IsTestSchema(connectionString))
        {
            return;
        }

        var suffix = CreateUniqueSuffix();
        var historyId = await SeedHistoryRowAsync(
            connectionString,
            $"TEST-{suffix}",
            weightQuantity: 5.25m,
            quantity: 6,
            partType: string.Empty,
            initialLocation: "V-OLD-01",
            heat: $"TEST-HEAT-{suffix}"
        );

        var loaded = await ReloadAsync(connectionString, historyId);
        loaded.PartType.Should().BeEmpty("a stored empty part type is read as stored");

        var snapshot = Model_ReceivingEditSnapshot.Capture(loaded);
        loaded.InitialLocation = "V-NEW-03";

        var pendingEdits = Helper_Receiving_EditDiff.BuildPendingEditSet(
            (Model_ReceivingLoad[])[loaded],
            new Dictionary<string, Model_ReceivingEditSnapshot>(StringComparer.Ordinal)
            {
                [snapshot.Key] = snapshot,
            }
        );

        pendingEdits
            .ChangedFieldsByKey[snapshot.Key]
            .Should()
            .Equal(nameof(Model_ReceivingLoad.InitialLocation));

        var dao = new Dao_ReceivingLoad(connectionString);
        var saveResult = await dao.ApplyEditBatchAsync(
            Enum_DataSourceType.History,
            pendingEdits.ChangedRows,
            pendingEdits.ChangedFieldsByKey,
            pendingEdits.DeletedRows
        );

        saveResult.IsSuccess.Should().BeTrue(saveResult.ErrorMessage);
        saveResult.Data.Should().NotBeNull();
        saveResult.Data!.ConfirmedUpdateCount.Should().Be(1);

        var reloaded = await ReloadAsync(connectionString, historyId);
        reloaded.InitialLocation.Should().Be("V-NEW-03");
        reloaded.PartType
            .Should()
            .BeEmpty("an empty part type stays empty unless the operator edits part type");

        var storedRow = await ReadHistoryReadRowAsync(connectionString, historyId);
        (storedRow["part_type"] as string ?? string.Empty)
            .Should()
            .BeEmpty("the saved column must stay empty in storage");
    }

    [Fact]
    public async Task ApplyEditBatchAsync_ShouldUpdateTheQuantityColumn_WhenTheHistoryRowQuantityIsEdited()
    {
        var connectionString = _connectionString;
        if (string.IsNullOrWhiteSpace(connectionString) || !IsTestSchema(connectionString))
        {
            return;
        }

        var suffix = CreateUniqueSuffix();
        var historyId = await SeedHistoryRowAsync(
            connectionString,
            $"TEST-{suffix}",
            weightQuantity: 12.75m,
            quantity: 13,
            partType: "Coil",
            initialLocation: "V-OLD-01",
            heat: $"TEST-HEAT-{suffix}"
        );

        var loaded = await ReloadAsync(connectionString, historyId);
        loaded.WeightQuantity.Should().Be(13m);
        var snapshot = Model_ReceivingEditSnapshot.Capture(loaded);
        loaded.WeightQuantity = 21m;

        var pendingEdits = Helper_Receiving_EditDiff.BuildPendingEditSet(
            (Model_ReceivingLoad[])[loaded],
            new Dictionary<string, Model_ReceivingEditSnapshot>(StringComparer.Ordinal)
            {
                [snapshot.Key] = snapshot,
            }
        );

        pendingEdits.HasFailure.Should().BeFalse();
        pendingEdits
            .ChangedFieldsByKey[snapshot.Key]
            .Should()
            .Equal(nameof(Model_ReceivingLoad.WeightQuantity));

        var dao = new Dao_ReceivingLoad(connectionString);
        var saveResult = await dao.ApplyEditBatchAsync(
            Enum_DataSourceType.History,
            pendingEdits.ChangedRows,
            pendingEdits.ChangedFieldsByKey,
            pendingEdits.DeletedRows
        );

        saveResult.IsSuccess.Should().BeTrue(saveResult.ErrorMessage);

        var reloaded = await ReloadAsync(connectionString, historyId);
        reloaded.WeightQuantity.Should().Be(21m);
        var storedRow = await ReadHistoryReadRowAsync(connectionString, historyId);
        Convert.ToInt32(storedRow["quantity"]).Should().Be(21);
    }

    private static bool IsTestSchema(string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return false;
        }

        var database = new MySqlConnectionStringBuilder(connectionString).Database;
        return database.Contains("test", StringComparison.OrdinalIgnoreCase);
    }

    private async Task<int> SeedHistoryRowAsync(
        string connectionString,
        string partId,
        decimal weightQuantity,
        int quantity,
        string partType,
        string initialLocation,
        string heat
    )
    {
        await ExecuteSqlNonQueryAsync(
            connectionString,
            @"
INSERT INTO receiving_history
(
    load_guid,
    quantity,
    weight_quantity,
    part_id,
    part_type,
    employee_number,
    heat,
    received_date,
    transaction_date,
    initial_location,
    load_number,
    label_number,
    created_at
)
VALUES
(
    NULL,
    @quantity,
    @weightQuantity,
    @partId,
    @partType,
    @employeeNumber,
    @heat,
    @receivedDate,
    @transactionDate,
    @initialLocation,
    1,
    1,
    @createdAt
);",
            new MySqlParameter("@quantity", quantity),
            new MySqlParameter("@weightQuantity", weightQuantity),
            new MySqlParameter("@partId", partId),
            new MySqlParameter("@partType", partType),
            new MySqlParameter("@employeeNumber", _employeeNumber),
            new MySqlParameter("@heat", heat),
            new MySqlParameter("@receivedDate", s_receivedDate),
            new MySqlParameter("@transactionDate", s_transactionDate),
            new MySqlParameter("@initialLocation", initialLocation),
            new MySqlParameter("@createdAt", s_createdAt)
        );

        var historyId = ConvertToInt(
            await ExecuteSqlScalarAsync(
                connectionString,
                "SELECT id FROM receiving_history WHERE part_id = @partId ORDER BY id DESC LIMIT 1;",
                new MySqlParameter("@partId", partId)
            )
        );

        historyId.Should().BeGreaterThan(0);
        _createdHistoryIds.Add(historyId);
        return historyId;
    }

    private async Task<DataRow> ReadHistoryReadRowAsync(string connectionString, int historyId)
    {
        var table = await ExecuteStoredProcedureQueryAsync(
            connectionString,
            "sp_Receiving_Load_GetAll",
            new MySqlParameter("p_StartDate", s_transactionDate),
            new MySqlParameter("p_EndDate", s_transactionDate)
        );

        var row = table
            .Rows.Cast<DataRow>()
            .SingleOrDefault(candidate => ConvertToInt(candidate["id"]) == historyId);

        row.Should().NotBeNull($"the history read must return record {historyId}");
        return row!;
    }

    private static async Task<Model_ReceivingLoad> ReloadAsync(
        string connectionString,
        int historyId
    )
    {
        var dao = new Dao_ReceivingLoad(connectionString);
        var result = await dao.GetAllAsync(s_transactionDate, s_transactionDate);

        result.IsSuccess.Should().BeTrue(result.ErrorMessage);
        var row = (result.Data ?? []).SingleOrDefault(load => load.HistoryRecordID == historyId);
        row.Should().NotBeNull($"the history read must return record {historyId} for its date range");
        return row!;
    }
}
