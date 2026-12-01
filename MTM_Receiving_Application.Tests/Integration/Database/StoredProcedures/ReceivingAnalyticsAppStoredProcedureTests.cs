using System.Data;
using FluentAssertions;
using MySql.Data.MySqlClient;

namespace MTM_Receiving_Application.Tests.Integration.Database.StoredProcedures;

/// <summary>
/// Exercises the five <c>sp_Reporting_ReceivingAnalyticsApp_*</c> procedures against the test
/// database: the range boundary, a row that carries both date columns, a row that carries only
/// <c>transaction_date</c>, a blank supplier, the missing-load count, the on-time split, and the
/// per-item-type load ranking behind the Record Days panel.
/// </summary>
/// <remarks>
/// Every row is seeded inside a window no real receiving history can occupy (March 2099) and is
/// deleted again on disposal, so each count asserted here is this run's own. The schema is whatever
/// <c>MTM_TEST_MYSQL_CONNECTION_STRING</c> (or <c>MTM_MYSQL_CONNECTION_STRING</c>) names, and a
/// target that is not a test schema is left untouched.
/// </remarks>
public sealed class ReceivingAnalyticsAppStoredProcedureTests
    : StoredProcedureIntegrationTestBase,
        IAsyncLifetime
{
    private static readonly DateTime s_windowStart = new(2099, 3, 10);
    private static readonly DateTime s_windowEnd = new(2099, 3, 20);

    private string? _connectionString;
    private string _partIdPrefix = string.Empty;
    private int _seedSequence;

    public Task InitializeAsync()
    {
        _connectionString = TryGetIntegrationConnectionString();
        _partIdPrefix = $"ITEST-{CreateUniqueSuffix()[..12]}";
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        var connectionString = TestConnection();
        if (connectionString is null)
        {
            return;
        }

        await ExecuteSqlNonQueryAsync(
            connectionString,
            "DELETE FROM receiving_history WHERE part_id LIKE @prefix;",
            new MySqlParameter("@prefix", $"{_partIdPrefix}-%")
        );
    }

    [Fact]
    public async Task GetActivityByDay_ShouldIncludeTheStartDay_AndExcludeTheEndDay()
    {
        var connectionString = TestConnection();
        if (connectionString is null)
        {
            return;
        }

        await SeedAsync(connectionString, "ITEST-BOUNDARY-START", s_windowStart, s_windowStart, "ITEST VENDOR", "LB", 1, null);
        await SeedAsync(connectionString, "ITEST-BOUNDARY-END", s_windowEnd, s_windowEnd, "ITEST VENDOR", "LB", 1, null);

        var table = await ExecuteStoredProcedureQueryAsync(
            connectionString,
            "sp_Reporting_ReceivingAnalyticsApp_GetActivityByDay",
            new MySqlParameter("p_start_date", s_windowStart),
            new MySqlParameter("p_end_date", s_windowEnd)
        );

        var buckets = BucketDates(table);
        buckets.Should().Contain(s_windowStart.Date);
        buckets.Should().NotContain(s_windowEnd.Date);
    }

    [Fact]
    public async Task GetActivityByDay_ShouldCountARowCarryingBothDateColumns_Once()
    {
        var connectionString = TestConnection();
        if (connectionString is null)
        {
            return;
        }

        var received = s_windowStart.AddDays(2);
        var transacted = s_windowStart.AddDays(5);
        await SeedAsync(connectionString, "ITEST-BOTH-DATES", received, transacted, "ITEST VENDOR", "LB", 7, null);

        var table = await ExecuteStoredProcedureQueryAsync(
            connectionString,
            "sp_Reporting_ReceivingAnalyticsApp_GetActivityByDay",
            new MySqlParameter("p_start_date", s_windowStart),
            new MySqlParameter("p_end_date", s_windowEnd)
        );

        // A row that carries both columns belongs to one day, not two: the received date wins and
        // the transaction date adds no second bucket.
        var rows = RowsForPartType(table, "ITEST-BOTH-DATES");
        var row = rows.Should().ContainSingle().Subject;
        Convert.ToDateTime(row["bucket_date"]).Date.Should().Be(received.Date);
        ConvertToInt(row["label_count"]).Should().Be(1);
        ConvertToInt(row["receipt_count"]).Should().Be(1);
    }

    [Fact]
    public async Task GetActivityByDay_ShouldCountARowWithOnlyTheTransactionDate_Once()
    {
        var connectionString = TestConnection();
        if (connectionString is null)
        {
            return;
        }

        var transacted = s_windowStart.AddDays(3);
        await SeedAsync(connectionString, "ITEST-TRANSACTION-ONLY", null, transacted, "ITEST VENDOR", "LB", 1, null);

        var table = await ExecuteStoredProcedureQueryAsync(
            connectionString,
            "sp_Reporting_ReceivingAnalyticsApp_GetActivityByDay",
            new MySqlParameter("p_start_date", s_windowStart),
            new MySqlParameter("p_end_date", s_windowEnd)
        );

        var rows = RowsForPartType(table, "ITEST-TRANSACTION-ONLY");
        var row = rows.Should().ContainSingle().Subject;
        Convert.ToDateTime(row["bucket_date"]).Date.Should().Be(transacted.Date);
        ConvertToInt(row["label_count"]).Should().Be(1);
    }

    [Fact]
    public async Task GetSupplierTotals__ShouldGroupABlankSupplier_AsUnknown()
    {
        var connectionString = TestConnection();
        if (connectionString is null)
        {
            return;
        }

        // Both spellings of "no supplier" land in the same group, so a reader sees one Unknown
        // rather than a blank row beside a null row.
        await SeedAsync(connectionString, "ITEST-BLANK-VENDOR", s_windowStart, s_windowStart, string.Empty, "LB", 1, null);
        await SeedAsync(connectionString, "ITEST-NULL-VENDOR", s_windowStart, s_windowStart, null, "LB", 1, null);

        var table = await ExecuteStoredProcedureQueryAsync(
            connectionString,
            "sp_Reporting_ReceivingAnalyticsApp_GetSupplierTotals",
            new MySqlParameter("p_start_date", s_windowStart),
            new MySqlParameter("p_end_date", s_windowEnd)
        );

        var unknown = table
            .Rows.Cast<DataRow>()
            .Where(row =>
                Convert.ToString(row["vendor_name"]) == "Unknown"
                && Convert.ToString(row["unit_of_measure"]) == "LB"
            )
            .ToList();

        var row = unknown.Should().ContainSingle().Subject;
        ConvertToInt(row["label_count"]).Should().Be(2);
    }

    [Fact]
    public async Task GetMissingLoadNumberCount__ShouldMatchTheSeededRow_WhenTheSeedRowIsPresent()
    {
        var connectionString = TestConnection();
        if (connectionString is null)
        {
            return;
        }

        await SeedAsync(connectionString, "ITEST-NO-LOAD", s_windowStart, s_windowStart, "ITEST VENDOR", "LB", null, null);
        await SeedAsync(connectionString, "ITEST-WITH-LOAD", s_windowStart, s_windowStart, "ITEST VENDOR", "LB", 42, null);

        var table = await ExecuteStoredProcedureQueryAsync(
            connectionString,
            "sp_Reporting_ReceivingAnalyticsApp_GetMissingLoadNumberCount",
            new MySqlParameter("p_start_date", s_windowStart),
            new MySqlParameter("p_end_date", s_windowEnd)
        );

        var row = table.Rows.Cast<DataRow>().Should().ContainSingle().Subject;
        ConvertToInt(row["missing_load_number_count"]).Should().Be(1);
    }

    [Fact]
    public async Task GetOnTimeByDay__ShouldClassifyOneSeededReceipt_InEachStatus()
    {
        var connectionString = TestConnection();
        if (connectionString is null)
        {
            return;
        }

        var received = s_windowStart.AddDays(2);
        await SeedAsync(connectionString, "ITEST-EARLY", received, received, "ITEST VENDOR", "LB", 1, received.AddDays(2));
        await SeedAsync(connectionString, "ITEST-ONTIME", received, received, "ITEST VENDOR", "LB", 1, received);
        await SeedAsync(connectionString, "ITEST-LATE", received, received, "ITEST VENDOR", "LB", 1, received.AddDays(-1));
        await SeedAsync(connectionString, "ITEST-NODUE", received, received, "ITEST VENDOR", "LB", 1, null);

        var table = await ExecuteStoredProcedureQueryAsync(
            connectionString,
            "sp_Reporting_ReceivingAnalyticsApp_GetOnTimeByDay",
            new MySqlParameter("p_start_date", s_windowStart),
            new MySqlParameter("p_end_date", s_windowEnd)
        );

        var byStatus = table
            .Rows.Cast<DataRow>()
            .Where(row => Convert.ToDateTime(row["bucket_date"]).Date == received.Date)
            .ToDictionary(
                row => Convert.ToString(row["status"]) ?? string.Empty,
                row => ConvertToInt(row["receipt_count"]),
                StringComparer.Ordinal
            );

        byStatus["Early"].Should().Be(1);
        byStatus["OnTime"].Should().Be(1);
        byStatus["Late"].Should().Be(1);
        byStatus["NoDueDate"].Should().Be(1);
    }

    [Fact]
    public async Task GetTopDaysByItemType__ShouldCountLoadsPerItemTypeAndDay_WhenLoadsSpanSeveralDays()
    {
        var connectionString = TestConnection();
        if (connectionString is null)
        {
            return;
        }

        // 2099-03-10 is a Tuesday and 2099-03-12 a Thursday, so both days survive the
        // weekend filter the procedure applies.
        var busiest = s_windowStart;
        var quieter = s_windowStart.AddDays(2);

        await SeedAsync(connectionString, "Coil", busiest, busiest, "ITEST VENDOR", "LB", 1, null, $"{_partIdPrefix}-MMC-1");
        await SeedAsync(connectionString, "Coil", busiest, busiest, "ITEST VENDOR", "LB", 2, null, $"{_partIdPrefix}-MMC-2");
        await SeedAsync(connectionString, "Coil", quieter, quieter, "ITEST VENDOR", "LB", 3, null, $"{_partIdPrefix}-MMC-3");
        await SeedAsync(connectionString, "Standard", busiest, busiest, "ITEST VENDOR", "LB", 1, null, $"{_partIdPrefix}-PLAIN-1");

        var table = await ExecuteStoredProcedureQueryAsync(
            connectionString,
            "sp_Reporting_ReceivingAnalyticsApp_GetTopDaysByItemType",
            new MySqlParameter("p_start_date", s_windowStart),
            new MySqlParameter("p_end_date", s_windowEnd),
            new MySqlParameter("p_top_count", 10)
        );

        var coilRows = table
            .Rows.Cast<DataRow>()
            .Where(row => Convert.ToString(row["item_type"]) == "Coil")
            .ToDictionary(row => Convert.ToDateTime(row["day_date"]).Date, row => row);

        ConvertToInt(coilRows[busiest.Date]["load_count"]).Should().Be(2);
        ConvertToInt(coilRows[busiest.Date]["label_count"]).Should().Be(2);
        ConvertToInt(coilRows[quieter.Date]["load_count"]).Should().Be(1);

        var standardRow = table
            .Rows.Cast<DataRow>()
            .Where(row => Convert.ToString(row["item_type"]) == "Standard")
            .Should()
            .ContainSingle()
            .Subject;

        Convert.ToDateTime(standardRow["day_date"]).Date.Should().Be(busiest.Date);
        ConvertToInt(standardRow["load_count"]).Should().Be(1);
    }

    private string? TestConnection()
    {
        var connectionString = _connectionString;
        return string.IsNullOrWhiteSpace(connectionString) || !IsTestSchema(connectionString)
            ? null
            : connectionString;
    }

    private async Task SeedAsync(
        string connectionString,
        string partType,
        DateTime? receivedDate,
        DateTime transactionDate,
        string? vendorName,
        string unit,
        int? loadNumber,
        DateTime? poDueDate,
        string? partId = null
    )
    {
        _seedSequence++;

        await ExecuteSqlNonQueryAsync(
            connectionString,
            @"
INSERT INTO receiving_history
(
    load_guid,
    quantity,
    part_id,
    part_type,
    transaction_date,
    received_date,
    vendor_name,
    unit_of_measure,
    load_number,
    po_due_date,
    employee_number,
    label_number
)
VALUES
(
    @loadGuid,
    1,
    @partId,
    @partType,
    @transactionDate,
    @receivedDate,
    @vendorName,
    @unit,
    @loadNumber,
    @poDueDate,
    9001,
    1
);",
            new MySqlParameter("@loadGuid", Guid.NewGuid().ToString()),
            new MySqlParameter("@partId", partId ?? $"{_partIdPrefix}-{_seedSequence}"),
            new MySqlParameter("@partType", partType),
            new MySqlParameter("@transactionDate", transactionDate.Date),
            new MySqlParameter("@receivedDate", (object?)receivedDate ?? DBNull.Value),
            new MySqlParameter("@vendorName", (object?)vendorName ?? DBNull.Value),
            new MySqlParameter("@unit", unit),
            new MySqlParameter("@loadNumber", (object?)loadNumber ?? DBNull.Value),
            new MySqlParameter("@poDueDate", (object?)poDueDate ?? DBNull.Value)
        );
    }

    private static List<DateTime> BucketDates(DataTable table) =>
        table
            .Rows.Cast<DataRow>()
            .Select(row => Convert.ToDateTime(row["bucket_date"]).Date)
            .Distinct()
            .ToList();

    private static List<DataRow> RowsForPartType(DataTable table, string partType) =>
        table
            .Rows.Cast<DataRow>()
            .Where(row => Convert.ToString(row["part_type"]) == partType)
            .ToList();

    private static bool IsTestSchema(string connectionString)
    {
        var database = new MySqlConnectionStringBuilder(connectionString).Database;
        return database.Contains("test", StringComparison.OrdinalIgnoreCase);
    }
}
