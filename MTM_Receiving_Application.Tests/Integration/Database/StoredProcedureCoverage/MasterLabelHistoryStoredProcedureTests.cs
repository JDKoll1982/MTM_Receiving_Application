using System.Data;
using System.Linq;
using FluentAssertions;

namespace MTM_Receiving_Application.Tests.Integration.Database.StoredProcedureCoverage;

/// <summary>
/// Guards the three per-module history reads the shared master label dialog uses.
/// </summary>
/// <remarks>
/// The dialog maps one column set regardless of module, so these procedures must keep returning
/// the same names. An empty date range is enough to prove the shape without depending on data.
/// </remarks>
[Collection(StoredProcedureCoverageCollection.Name)]
public sealed class MasterLabelHistoryStoredProcedureTests : StoredProcedureTestBase
{
    public MasterLabelHistoryStoredProcedureTests(StoredProcedureTestDatabase database)
        : base(database)
    {
    }

    [SkippableFact]
    public async Task MasterLabelHistoryProcedures_ShouldReturnTheDialogColumns_WhenTheRangeIsEmpty()
    {
        SkipWhenUnavailable();

        var procedures = new[]
        {
            "sp_Receiving_History_GetForMasterLabel",
            "sp_Dunnage_History_GetForMasterLabel",
            "sp_Volvo_GeneratedLabelHistory_GetForMasterLabel",
        };

        foreach (var procedure in procedures)
        {
            var table = await QueryAsync(
                procedure,
                Parameter("p_start_date", new DateTime(1900, 1, 1)),
                Parameter("p_end_date", new DateTime(1900, 1, 2)),
                Parameter("p_part_id", DBNull.Value)
            );

            var columns = table
                .Columns.Cast<System.Data.DataColumn>()
                .Select(column => column.ColumnName)
                .ToList();

            columns.Should().Contain("source_row_id", $"{procedure} feeds the dialog's row id");
            columns.Should().Contain("load_number", $"{procedure} feeds the dialog's heading");
            columns.Should().Contain("quantity", $"{procedure} feeds the dialog's amount");
            columns.Should().Contain("part_id", $"{procedure} feeds the dialog's part search");
            columns.Should().Contain("work_date", $"{procedure} feeds the dialog's date range");
            columns
                .Should()
                .Contain("employee_number", $"{procedure} feeds the dialog's operator filter");
        }
    }

    [SkippableFact]
    public async Task MasterLabelPartSuggestionProcedures_ShouldReturnThePartIdColumn_WhenTheRangeIsEmpty()
    {
        SkipWhenUnavailable();

        var procedures = new[]
        {
            "sp_Receiving_MasterLabelParts_GetRange",
            "sp_Dunnage_MasterLabelParts_GetRange",
            "sp_Volvo_MasterLabelParts_GetRange",
        };

        foreach (var procedure in procedures)
        {
            var table = await QueryAsync(
                procedure,
                Parameter("p_start_date", new DateTime(1900, 1, 1)),
                Parameter("p_end_date", new DateTime(1900, 1, 2))
            );

            var columns = table
                .Columns.Cast<System.Data.DataColumn>()
                .Select(column => column.ColumnName)
                .ToList();

            columns.Should().Contain("part_id", $"{procedure} feeds the dialog's part suggestions");
        }
    }
}
