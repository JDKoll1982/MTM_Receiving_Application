using System;
using System.Collections.Generic;
using System.Linq;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_Volvo.Models;

namespace MTM_Receiving_Application.Module_Volvo.Helpers;

/// <summary>
/// Reads a generated Volvo label row into the values its tag prints.
/// </summary>
/// <remarks>
/// The label's own query returns exactly these columns, so the mapping is one field for one field and no
/// value is composed here that the label itself does not compose. The tag prints which skid of how many
/// from the row, so there is no run counter to carry.
/// </remarks>
public static class Helper_VolvoLabelContent
{
    /// <summary>Builds the values one tag prints.</summary>
    /// <param name="row">The label row the tag describes.</param>
    /// <returns>The tag's values.</returns>
    /// <exception cref="ArgumentNullException">The row is missing.</exception>
    public static Model_VolvoLabelContent Build(Model_VolvoGeneratedLabelData row)
    {
        ArgumentNullException.ThrowIfNull(row);

        return new Model_VolvoLabelContent
        {
            PartNumber = row.PartNumber ?? string.Empty,
            Quantity = row.Quantity,
            SkidNumber = row.SkidNumber,
            TotalSkids = row.TotalSkids,
            PartDescription = row.PartDescription ?? string.Empty,
            EmployeeNumber = row.EmployeeNumber ?? 0,
            CreatedAt = row.CreatedAt == default ? null : row.CreatedAt,
        };
    }

    /// <summary>Builds one tag per queued row, in the order the queue holds them.</summary>
    /// <param name="rows">The label rows to describe.</param>
    /// <returns>One entry per row, in the order supplied.</returns>
    /// <exception cref="ArgumentNullException">The rows are missing.</exception>
    public static IReadOnlyList<Model_VolvoLabelContent> BuildAll(
        IReadOnlyList<Model_VolvoGeneratedLabelData> rows
    )
    {
        ArgumentNullException.ThrowIfNull(rows);

        return rows.Select(Build).ToList();
    }
}
