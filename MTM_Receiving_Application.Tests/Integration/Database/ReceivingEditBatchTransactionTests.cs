using System;
using System.Collections.Generic;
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
/// Proves an Edit Mode save is all-or-nothing (FR-008): in each edit source a staged deletion
/// followed by a failing update commits neither, and a reload shows the deleted row still present
/// and the edited row unchanged.
/// </summary>
/// <remarks>
/// The schema under test is whatever the connection string in
/// <c>MTM_TEST_MYSQL_CONNECTION_STRING</c> (or <c>MTM_MYSQL_CONNECTION_STRING</c>) names, so point
/// it at <c>mtm_receiving_application_test</c>. Every row written here carries a <c>TEST-</c>
/// part id unique to this run and is deleted on disposal. When no connection string is set, or the
/// target schema is not a test schema, the test reports success without touching a database.
/// </remarks>
public sealed class ReceivingEditBatchTransactionTests
    : StoredProcedureIntegrationTestBase,
        IAsyncLifetime
{
    // The update procedure's p_InitialLocation is VARCHAR(50); a longer value fails the update.
    private static readonly string s_invalidLocation = new('X', 60);
    private static readonly DateTime s_transactionDate = new(2037, 5, 10);

    private string _connectionString = string.Empty;
    private string _partId = string.Empty;
    private string _originalLocation = string.Empty;
    private int _employeeNumber;

    public Task InitializeAsync()
    {
        _connectionString = TryGetIntegrationConnectionString() ?? string.Empty;
        var suffix = CreateUniqueSuffix();
        _partId = $"TEST-EBT-{suffix}";
        _originalLocation = $"TEST-LOC-{suffix[..8]}";
        _employeeNumber = Random.Shared.Next(900_000, 999_999);

        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        var connectionString = _connectionString;
        if (string.IsNullOrWhiteSpace(connectionString) || !IsTestSchema(connectionString))
        {
            return;
        }

        await ExecuteSqlNonQueryAsync(
            connectionString,
            "DELETE FROM receiving_history WHERE part_id = @partId;",
            new MySqlParameter("@partId", _partId)
        );
        await ExecuteSqlNonQueryAsync(
            connectionString,
            "DELETE FROM receiving_label_data WHERE part_id = @partId;",
            new MySqlParameter("@partId", _partId)
        );
    }

    [Fact]
    public async Task ApplyEditBatchAsync_ShouldLeaveTheDeletedAndEditedHistoryRowsUnchanged_WhenTheUpdateFails()
    {
        var connectionString = _connectionString;
        if (string.IsNullOrWhiteSpace(connectionString) || !IsTestSchema(connectionString))
        {
            return;
        }

        var (deletedRow, editedRow) = await SeedHistoryRowsAsync(connectionString);
        var dao = new Dao_ReceivingLoad(connectionString);

        var result = await dao.ApplyEditBatchAsync(
            Enum_DataSourceType.History,
            (Model_ReceivingLoad[])[editedRow],
            InitialLocationChanged(editedRow),
            (Model_ReceivingLoad[])[deletedRow]
        );

        result.IsSuccess.Should().BeFalse();
        result.Data.Should().NotBeNull();
        result.Data!.ConfirmedUpdateCount.Should().Be(0);
        result.Data.ConfirmedDeleteCount.Should().Be(0);

        var reloaded = await ReloadHistoryRowsAsync(dao);
        reloaded
            .Should()
            .Contain(
                row => row.HistoryRecordID == deletedRow.HistoryRecordID,
                "the staged deletion must roll back with the failed update"
            );
        var storedEdited = reloaded
            .Should()
            .ContainSingle(row => row.HistoryRecordID == editedRow.HistoryRecordID)
            .Subject;
        storedEdited.InitialLocation.Should().Be(_originalLocation);
    }

    [Fact]
    public async Task ApplyEditBatchAsync_ShouldLeaveTheDeletedAndEditedLabelQueueRowsUnchanged_WhenTheUpdateFails()
    {
        var connectionString = _connectionString;
        if (string.IsNullOrWhiteSpace(connectionString) || !IsTestSchema(connectionString))
        {
            return;
        }

        var (deletedRow, editedRow) = await SeedLabelQueueRowsAsync(connectionString);
        var dao = new Dao_ReceivingLoad(connectionString);

        var result = await dao.ApplyEditBatchAsync(
            Enum_DataSourceType.CurrentLabels,
            (Model_ReceivingLoad[])[editedRow],
            InitialLocationChanged(editedRow),
            (Model_ReceivingLoad[])[deletedRow]
        );

        result.IsSuccess.Should().BeFalse();
        result.Data.Should().NotBeNull();
        result.Data!.ConfirmedUpdateCount.Should().Be(0);
        result.Data.ConfirmedDeleteCount.Should().Be(0);

        var reloaded = await ReloadLabelQueueRowsAsync(connectionString);
        reloaded
            .Should()
            .Contain(
                row => row.LoadID == deletedRow.LoadID,
                "the staged deletion must roll back with the failed update"
            );
        var storedEdited = reloaded
            .Should()
            .ContainSingle(row => row.LoadID == editedRow.LoadID)
            .Subject;
        storedEdited.InitialLocation.Should().Be(_originalLocation);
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

    private static IReadOnlyDictionary<string, IReadOnlyList<string>> InitialLocationChanged(
        Model_ReceivingLoad row
    )
    {
        var key = Helper_Receiving_EditDiff.GetPersistedKey(row);
        return new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal)
        {
            [key] = (string[])["InitialLocation"],
        };
    }

    private async Task<(
        Model_ReceivingLoad DeletedRow,
        Model_ReceivingLoad EditedRow
    )> SeedHistoryRowsAsync(string connectionString)
    {
        var deletedLoadId = Guid.NewGuid();
        var editedLoadId = Guid.NewGuid();

        await InsertHistoryRowAsync(connectionString, deletedLoadId, 1, "DEL");
        await InsertHistoryRowAsync(connectionString, editedLoadId, 2, "EDIT");

        var deletedId = await ReadHistoryIdAsync(connectionString, deletedLoadId);
        var editedId = await ReadHistoryIdAsync(connectionString, editedLoadId);

        return (
            new Model_ReceivingLoad
            {
                HistoryRecordID = deletedId,
                LoadID = deletedLoadId,
                LoadNumber = 1,
                PartID = _partId,
                WeightQuantity = 100m,
                InitialLocation = _originalLocation,
            },
            new Model_ReceivingLoad
            {
                HistoryRecordID = editedId,
                LoadID = editedLoadId,
                LoadNumber = 2,
                PartID = _partId,
                WeightQuantity = 200m,
                InitialLocation = s_invalidLocation,
            }
        );
    }

    private async Task<(
        Model_ReceivingLoad DeletedRow,
        Model_ReceivingLoad EditedRow
    )> SeedLabelQueueRowsAsync(string connectionString)
    {
        var deletedLoadId = Guid.NewGuid();
        var editedLoadId = Guid.NewGuid();

        await InsertQueueRowAsync(connectionString, deletedLoadId, 1, "DEL");
        await InsertQueueRowAsync(connectionString, editedLoadId, 2, "EDIT");

        var deletedId = await ReadQueueIdAsync(connectionString, deletedLoadId);
        var editedId = await ReadQueueIdAsync(connectionString, editedLoadId);

        return (
            new Model_ReceivingLoad
            {
                LabelDataRecordID = deletedId,
                LoadID = deletedLoadId,
                LoadNumber = 1,
                PartID = _partId,
                WeightQuantity = 100m,
                InitialLocation = _originalLocation,
            },
            new Model_ReceivingLoad
            {
                LabelDataRecordID = editedId,
                LoadID = editedLoadId,
                LoadNumber = 2,
                PartID = _partId,
                WeightQuantity = 200m,
                InitialLocation = s_invalidLocation,
            }
        );
    }

    private async Task InsertHistoryRowAsync(
        string connectionString,
        Guid loadId,
        int loadNumber,
        string heatSuffix
    )
    {
        await ExecuteSqlNonQueryAsync(
            connectionString,
            @"INSERT INTO receiving_history
(
    load_guid,
    quantity,
    weight_quantity,
    part_id,
    employee_number,
    heat,
    received_date,
    transaction_date,
    initial_location,
    label_number,
    load_number
)
VALUES
(
    @loadGuid,
    1,
    @weightQuantity,
    @partId,
    @employeeNumber,
    @heat,
    @receivedDate,
    @transactionDate,
    @location,
    @labelNumber,
    @loadNumber
);",
            new MySqlParameter("@loadGuid", loadId.ToString()),
            new MySqlParameter("@weightQuantity", loadNumber * 100m),
            new MySqlParameter("@partId", _partId),
            new MySqlParameter("@employeeNumber", _employeeNumber),
            new MySqlParameter("@heat", $"{_partId}-{heatSuffix}"),
            new MySqlParameter("@receivedDate", s_transactionDate),
            new MySqlParameter("@transactionDate", s_transactionDate),
            new MySqlParameter("@location", _originalLocation),
            new MySqlParameter("@labelNumber", loadNumber),
            new MySqlParameter("@loadNumber", loadNumber)
        );
    }

    private async Task InsertQueueRowAsync(
        string connectionString,
        Guid loadId,
        int loadNumber,
        string heatSuffix
    )
    {
        await ExecuteSqlNonQueryAsync(
            connectionString,
            @"INSERT INTO receiving_label_data
(
    load_id,
    load_number,
    quantity,
    weight_quantity,
    part_id,
    part_description,
    employee_number,
    heat,
    received_date,
    transaction_date,
    initial_location,
    label_number
)
VALUES
(
    @loadId,
    @loadNumber,
    1,
    @weightQuantity,
    @partId,
    'TEST- edit batch transaction row',
    @employeeNumber,
    @heat,
    @receivedDate,
    @transactionDate,
    @location,
    @labelNumber
);",
            new MySqlParameter("@loadId", loadId.ToString()),
            new MySqlParameter("@loadNumber", loadNumber),
            new MySqlParameter("@weightQuantity", loadNumber * 100m),
            new MySqlParameter("@partId", _partId),
            new MySqlParameter("@employeeNumber", _employeeNumber),
            new MySqlParameter("@heat", $"{_partId}-{heatSuffix}"),
            new MySqlParameter("@receivedDate", s_transactionDate),
            new MySqlParameter("@transactionDate", s_transactionDate),
            new MySqlParameter("@location", _originalLocation),
            new MySqlParameter("@labelNumber", loadNumber)
        );
    }

    private static async Task<int> ReadHistoryIdAsync(string connectionString, Guid loadId)
    {
        return ConvertToInt(
            await ExecuteSqlScalarAsync(
                connectionString,
                "SELECT id FROM receiving_history WHERE load_guid = @loadGuid;",
                new MySqlParameter("@loadGuid", loadId.ToString())
            )
        );
    }

    private static async Task<int> ReadQueueIdAsync(string connectionString, Guid loadId)
    {
        return ConvertToInt(
            await ExecuteSqlScalarAsync(
                connectionString,
                "SELECT id FROM receiving_label_data WHERE load_id = @loadId;",
                new MySqlParameter("@loadId", loadId.ToString())
            )
        );
    }

    private async Task<IReadOnlyList<Model_ReceivingLoad>> ReloadHistoryRowsAsync(
        Dao_ReceivingLoad dao
    )
    {
        var result = await dao.GetAllAsync(s_transactionDate, s_transactionDate);
        result.IsSuccess.Should().BeTrue(result.ErrorMessage);
        return result.Data!.Where(row => row.PartID == _partId).ToList();
    }

    private async Task<IReadOnlyList<Model_ReceivingLoad>> ReloadLabelQueueRowsAsync(
        string connectionString
    )
    {
        var dao = new Dao_ReceivingLabelData(connectionString);
        var result = await dao.GetCurrentLabelDataAsync();
        result.IsSuccess.Should().BeTrue(result.ErrorMessage);
        return result.Data!.Where(row => row.PartID == _partId).ToList();
    }
}
