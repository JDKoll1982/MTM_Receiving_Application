using System.Data;
using FluentAssertions;
using MySql.Data.MySqlClient;

namespace MTM_Receiving_Application.Tests.Integration.Database.StoredProcedureCoverage;

/// <summary>
/// Exercises the master label procedures as one lifecycle: write, read back, clear.
/// </summary>
/// <remarks>
/// The rows a master label writes are read by LabelView 2022 straight out of the table, so the
/// round trip matters as much as the write: the values that go in must be the values that come out.
/// </remarks>
[Collection(StoredProcedureCoverageCollection.Name)]
public sealed class MasterLabelStoredProcedureTests : StoredProcedureTestBase, IAsyncLifetime
{
    private const int TestEmployeeNumber = 987654;
    private const string TestModule = "Receiving";

    private string _poNumber = string.Empty;

    public MasterLabelStoredProcedureTests(StoredProcedureTestDatabase database)
        : base(database)
    {
    }

    public Task InitializeAsync()
    {
        _poNumber = UniqueToken("TEST-ML-")[..16];
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        if (Database.ConnectionString is null)
        {
            return;
        }

        await ExecuteSqlAsync(
            "DELETE FROM master_label_data WHERE created_by LIKE 'TEST-%';");
    }

    [SkippableFact]
    public async Task MasterLabelData_ShouldWriteReadBackAndClear_WhenTheDatabaseIsAvailable()
    {
        SkipWhenUnavailable();

        var written = await ExecuteProcedureWithOutputsAsync(
            "sp_MasterLabelData_Insert",
            Parameter("p_module", TestModule),
            Parameter("p_operator_employee_number", TestEmployeeNumber),
            Parameter("p_operator_name", "TEST-OPERATOR"),
            Parameter("p_work_date", DateTime.Today),
            Parameter("p_po_number", _poNumber),
            Parameter("p_part_id", "TEST-PART-01"),
            Parameter("p_location", "TEST-LOC-01"),
            Parameter("p_piece_quantity", 192.00m),
            Parameter("p_source_row_count", 4),
            Parameter("p_lot_numbers", "TEST-LOT-1|TEST-LOT-2|TEST-LOT-3|TEST-LOT-4"),
            Parameter("p_row_data", "TEST-LOAD-1|48|TEST-LOT-1|TEST-LOC-01"),
            Parameter("p_line_data", $"TEST-PART-01|192|{_poNumber}"),
            Parameter("p_label_index", 1),
            Parameter("p_created_by", "TEST-USER"),
            new MySqlParameter("p_new_id", MySqlDbType.Int32)
            {
                Direction = ParameterDirection.Output,
            },
            new MySqlParameter("p_status", MySqlDbType.Int32)
            {
                Direction = ParameterDirection.Output,
            },
            new MySqlParameter("p_error_message", MySqlDbType.VarChar, 1000)
            {
                Direction = ParameterDirection.Output,
            }
        );

        ToInt(written["p_status"]).Should().Be(0, ToText(written["p_error_message"]));
        ToInt(written["p_new_id"]).Should().BeGreaterThan(0);

        var listed = await QueryAsync(
            "sp_MasterLabelData_GetByOperator",
            Parameter("p_module", TestModule),
            Parameter("p_operator_employee_number", TestEmployeeNumber)
        );

        var row = listed
            .Rows.Cast<DataRow>()
            .Should()
            .ContainSingle(candidate => (string)candidate["po_number"] == _poNumber)
            .Subject;

        ToInt(row["source_row_count"]).Should().Be(4);
        ToText(row["lot_numbers"])
            .Should()
            .Be("TEST-LOT-1|TEST-LOT-2|TEST-LOT-3|TEST-LOT-4");
        ToText(row["line_data"]).Should().Be($"TEST-PART-01|192|{_poNumber}");
        ToInt(row["piece_quantity"]).Should().Be(192);

        var cleared = await ExecuteProcedureWithOutputsAsync(
            "sp_MasterLabelData_ClearByOperator",
            Parameter("p_module", TestModule),
            Parameter("p_employee_number", TestEmployeeNumber),
            Parameter("p_clear_all", 0),
            new MySqlParameter("p_rows_deleted", MySqlDbType.Int32)
            {
                Direction = ParameterDirection.Output,
            },
            new MySqlParameter("p_status", MySqlDbType.Int32)
            {
                Direction = ParameterDirection.Output,
            },
            new MySqlParameter("p_error_message", MySqlDbType.VarChar, 1000)
            {
                Direction = ParameterDirection.Output,
            }
        );

        ToInt(cleared["p_status"]).Should().Be(0, ToText(cleared["p_error_message"]));
        ToInt(cleared["p_rows_deleted"]).Should().BeGreaterThan(0);

        var remaining = await ExecuteScalarAsync(
            "SELECT COUNT(*) FROM master_label_data WHERE po_number = @po_number;",
            new MySqlParameter("@po_number", _poNumber)
        );
        ToInt(remaining).Should().Be(0);
    }

    [SkippableFact]
    public async Task MasterLabelDataInsert_ShouldRejectAnUnknownModule_WhenTheModuleIsOutsideTheContract()
    {
        SkipWhenUnavailable();

        var rejected = await ExecuteProcedureWithOutputsAsync(
            "sp_MasterLabelData_Insert",
            Parameter("p_module", "TEST-Unknown"),
            Parameter("p_operator_employee_number", TestEmployeeNumber),
            Parameter("p_operator_name", "TEST-OPERATOR"),
            Parameter("p_work_date", DateTime.Today),
            Parameter("p_po_number", _poNumber),
            Parameter("p_part_id", "TEST-PART-01"),
            Parameter("p_location", "TEST-LOC-01"),
            Parameter("p_piece_quantity", 48.00m),
            Parameter("p_source_row_count", 1),
            Parameter("p_lot_numbers", "TEST-LOT-1"),
            Parameter("p_row_data", "TEST-LOAD-1|48|TEST-LOT-1|TEST-LOC-01"),
            Parameter("p_line_data", $"TEST-PART-01|48|{_poNumber}"),
            Parameter("p_label_index", 1),
            Parameter("p_created_by", "TEST-USER"),
            new MySqlParameter("p_new_id", MySqlDbType.Int32)
            {
                Direction = ParameterDirection.Output,
            },
            new MySqlParameter("p_status", MySqlDbType.Int32)
            {
                Direction = ParameterDirection.Output,
            },
            new MySqlParameter("p_error_message", MySqlDbType.VarChar, 1000)
            {
                Direction = ParameterDirection.Output,
            }
        );

        ToInt(rejected["p_status"]).Should().Be(1);
        ToText(rejected["p_error_message"]).Should().Contain("Receiving, Dunnage, or Volvo");

        var written = await ExecuteScalarAsync(
            "SELECT COUNT(*) FROM master_label_data WHERE po_number = @po_number;",
            new MySqlParameter("@po_number", _poNumber)
        );
        ToInt(written).Should().Be(0, "a rejected call must not leave a row behind");
    }
}
