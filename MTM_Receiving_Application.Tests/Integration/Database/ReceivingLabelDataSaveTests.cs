using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using MySql.Data.MySqlClient;
using MTM_Receiving_Application.Module_Receiving.Data;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_ShipRec_Tools.Data;
using MTM_Receiving_Application.Tests.Integration.Database.StoredProcedures;

namespace MTM_Receiving_Application.Tests.Integration.Database;

/// <summary>
/// Proves the receipt save against the deployed label queue: a row counts as saved only when the
/// queue confirms it, a resolved lot marking stores in the same save as the receipt, and an
/// unresolved marking still saves the receipt and leaves the marking-only retry available.
/// </summary>
/// <remarks>
/// The schema under test is whatever the connection string in
/// <c>MTM_TEST_MYSQL_CONNECTION_STRING</c> (or <c>MTM_MYSQL_CONNECTION_STRING</c>) names, so point
/// it at <c>mtm_receiving_application_test</c>. Every row written here is prefixed <c>TEST-</c>, carries
/// an employee number unique to this run, and is deleted on disposal. When no connection string is
/// set, or the target schema is not a test schema, the test reports success without touching a database.
/// </remarks>
public sealed class ReceivingLabelDataSaveTests : StoredProcedureIntegrationTestBase, IAsyncLifetime
{
    private const string ResolvedShapeCode = "\u2B50";
    private const string ResolvedColorCode = "TEAL";
    private const int ShapeCodeColumnLimit = 32;
    private const int PartIdColumnLimit = 50;

    private readonly List<Guid> _createdLoadIds = [];

    private string? _connectionString;
    private int _employeeNumber;

    public Task InitializeAsync()
    {
        _connectionString = TryGetIntegrationConnectionString();

        // A run-unique employee number keeps the rows this test reads back its own.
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

        foreach (var loadId in _createdLoadIds)
        {
            await ExecuteSqlNonQueryAsync(
                connectionString,
                "DELETE FROM receiving_label_data WHERE load_id = @loadId;",
                new MySqlParameter("@loadId", loadId.ToString())
            );
        }
    }

    [Fact]
    public async Task SaveReceiptsAsync_ShouldFailTheSaveAndNeverCountTheRow_WhenTheQueueDoesNotInsertIt()
    {
        var connectionString = _connectionString;
        if (string.IsNullOrWhiteSpace(connectionString) || !IsTestSchema(connectionString))
        {
            return;
        }

        var suffix = CreateUniqueSuffix();
        var saveable = CreateLoad(suffix, $"TEST-PART-{suffix}-A", ResolvedShapeCode, ResolvedColorCode);

        // A part id longer than the part column is refused for a reason other than a duplicate, and
        // it sorts after the saveable row so that row is already inserted when the refusal lands.
        var rejected = CreateLoad(
            suffix,
            $"TEST-PART-{new string('Z', PartIdColumnLimit + 8)}",
            ResolvedShapeCode,
            ResolvedColorCode
        );
        _createdLoadIds.Add(saveable.LoadID);
        _createdLoadIds.Add(rejected.LoadID);

        var dao = new Dao_ReceivingLabelData(connectionString);
        var result = await dao.SaveReceiptsAsync(new List<Model_ReceivingLoad> { saveable, rejected });

        result.IsSuccess.Should().BeFalse();
        result.IsUncertain.Should().BeFalse("the transaction was rolled back, so nothing is unknown");
        result.InsertedLoadIds.Should().BeEmpty("no row was confirmed by the queue");
        result.ReplayedLoadIds.Should().BeEmpty();
        result.Failure.Should().NotBeNull();
        result.Failure!.OperatorMessage.Should().Contain("Reference ");

        var queued = await ReadQueuedLoadsAsync(dao, _createdLoadIds.ToArray());
        queued.Should().BeEmpty("the save failed as a whole, so neither row was stored");
    }

    [Fact]
    public async Task SaveReceiptsAsync_ShouldStoreShapeAndColourWithTheReceipt_WhenTheMarkingIsResolved()
    {
        var connectionString = _connectionString;
        if (string.IsNullOrWhiteSpace(connectionString) || !IsTestSchema(connectionString))
        {
            return;
        }

        var suffix = CreateUniqueSuffix();
        var load = CreateLoad(suffix, $"TEST-PART-{suffix}", ResolvedShapeCode, ResolvedColorCode);
        _createdLoadIds.Add(load.LoadID);

        var dao = new Dao_ReceivingLabelData(connectionString);
        var result = await dao.SaveReceiptsAsync(new List<Model_ReceivingLoad> { load });

        result.IsSuccess.Should().BeTrue();
        result.InsertedLoadIds.Should().BeEquivalentTo(new[] { load.LoadID });
        result.UnresolvedMarkingLoadIds.Should().BeEmpty();

        var queued = await ReadQueuedLoadsAsync(dao, load.LoadID);

        var stored = queued.Should().ContainSingle().Subject;
        stored.HeatShapeCode.Should().Be(ResolvedShapeCode);
        stored.HeatColorCode.Should().Be(ResolvedColorCode);
    }

    [Fact]
    public async Task SaveReceiptsAsync_ShouldRollTheReceiptBack_WhenTheResolvedMarkingCannotBeStored()
    {
        var connectionString = _connectionString;
        if (string.IsNullOrWhiteSpace(connectionString) || !IsTestSchema(connectionString))
        {
            return;
        }

        var suffix = CreateUniqueSuffix();
        var tooLongShapeCode = new string('X', ShapeCodeColumnLimit + 8);
        var load = CreateLoad(suffix, $"TEST-PART-{suffix}", tooLongShapeCode, ResolvedColorCode);
        _createdLoadIds.Add(load.LoadID);

        var dao = new Dao_ReceivingLabelData(connectionString);
        var result = await dao.SaveReceiptsAsync(new List<Model_ReceivingLoad> { load });

        result.IsSuccess.Should().BeFalse();
        result.InsertedLoadIds.Should().BeEmpty();
        result.Failure.Should().NotBeNull();

        var queued = await ReadQueuedLoadsAsync(dao, load.LoadID);
        queued.Should().BeEmpty("a marking that failed to store fails the whole receipt save");
    }

    [Fact]
    public async Task SaveReceiptsAsync_ShouldSaveTheReceiptAndSurfaceTheLoad_WhenTheMarkingWasNotResolved()
    {
        var connectionString = _connectionString;
        if (string.IsNullOrWhiteSpace(connectionString) || !IsTestSchema(connectionString))
        {
            return;
        }

        var suffix = CreateUniqueSuffix();
        var load = CreateLoad(suffix, $"TEST-PART-{suffix}", string.Empty, string.Empty);
        _createdLoadIds.Add(load.LoadID);

        var dao = new Dao_ReceivingLabelData(connectionString);
        var result = await dao.SaveReceiptsAsync(new List<Model_ReceivingLoad> { load });

        result.IsSuccess.Should().BeTrue("an unresolved marking never stops the receipt");
        result.InsertedLoadIds.Should().BeEquivalentTo(new[] { load.LoadID });
        result.UnresolvedMarkingLoadIds.Should().BeEquivalentTo(new[] { load.LoadID });
        result.HasUnresolvedMarkings.Should().BeTrue();

        var unmarked = (await ReadQueuedLoadsAsync(dao, load.LoadID)).Should().ContainSingle().Subject;
        unmarked.HeatShapeCode.Should().BeEmpty();
        unmarked.HeatColorCode.Should().BeEmpty();

        var lotMarkingDao = new Dao_Tool_LotMarking(connectionString);
        var markingRetry = await lotMarkingDao.SetQueueRowMarkingAsync(
            load.LoadID.ToString(),
            ResolvedShapeCode,
            ResolvedColorCode
        );

        markingRetry.IsSuccess.Should().BeTrue(markingRetry.ErrorMessage);

        var marked = (await ReadQueuedLoadsAsync(dao, load.LoadID)).Should().ContainSingle().Subject;
        marked.HeatShapeCode.Should().Be(ResolvedShapeCode);
        marked.HeatColorCode.Should().Be(ResolvedColorCode);

        var queueRowCount = ConvertToInt(
            await ExecuteSqlScalarAsync(
                connectionString,
                "SELECT COUNT(*) FROM receiving_label_data WHERE load_id = @loadId;",
                new MySqlParameter("@loadId", load.LoadID.ToString())
            )
        );
        queueRowCount.Should().Be(1, "the marking-only retry never re-submits the receipt");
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

    private static async Task<IReadOnlyList<Model_ReceivingLoad>> ReadQueuedLoadsAsync(
        Dao_ReceivingLabelData dao,
        params Guid[] loadIds
    )
    {
        var result = await dao.GetCurrentLabelDataAsync();

        result.IsSuccess.Should().BeTrue(result.ErrorMessage);

        var wanted = loadIds.ToHashSet();
        return (result.Data ?? []).Where(row => wanted.Contains(row.LoadID)).ToList();
    }

    private Model_ReceivingLoad CreateLoad(
        string suffix,
        string partId,
        string shapeCode,
        string colorCode
    )
    {
        return new Model_ReceivingLoad
        {
            LoadID = Guid.NewGuid(),
            LoadNumber = 1,
            PartID = partId,
            PartDescription = $"TEST- row for the receipt save tests ({suffix})",
            PoNumber = "TEST-PO",
            PoLineNumber = "1",
            PoVendor = "TEST-Vendor",
            PoStatus = "C",
            QtyOrdered = 100m,
            UnitOfMeasure = "EA",
            WeightQuantity = 100m,
            EmployeeNumber = _employeeNumber,
            UserId = $"TEST-{suffix}",
            HeatLotNumber = $"TEST-HEAT-{suffix}",
            ReceivedDate = DateTime.Now,
            InitialLocation = "TEST-LOC",
            PackagesPerLoad = 1,
            PackageTypeName = "Skid",
            HeatShapeCode = shapeCode,
            HeatColorCode = colorCode,
        };
    }
}

