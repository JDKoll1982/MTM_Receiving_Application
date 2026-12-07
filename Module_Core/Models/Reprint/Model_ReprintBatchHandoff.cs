using System;
using System.Collections.Generic;
using MTM_Receiving_Application.Module_Core.Models.Enums;

namespace MTM_Receiving_Application.Module_Core.Models.Reprint;

/// <summary>
/// The record of one saved batch, handed from Receiving Edit Mode to Reprint Labels. It lives in
/// the session only, so it is gone after a restart and Reprint falls back to date search.
/// </summary>
/// <remarks>
/// The member names are pinned by the feature spec and are not renamed or recased. Two members sit
/// beside that list because the workflow cannot be completed without them: the affected skids' load
/// identifiers, and the source mode the save ran in.
/// </remarks>
public class Model_ReprintBatchHandoff
{
    /// <summary>Batch identity in the pinned form <c>B-YYYYMMDD-NNN</c>.</summary>
    public string BatchId { get; set; } = string.Empty;

    /// <summary>Which surface produced the batch.</summary>
    public string SourceModule { get; set; } = string.Empty;

    /// <summary>The part the skids carried before the batch.</summary>
    public string SourcePartId { get; set; } = string.Empty;

    /// <summary>The part the batch moved them to.</summary>
    public string TargetPartId { get; set; } = string.Empty;

    /// <summary>
    /// History row identifiers the batch expects to find in Reprint. Empty is legitimate: a batch
    /// saved minutes ago may have no history row yet, which is what triggers the recency fallback.
    /// </summary>
    public List<string> AffectedHistoryIds { get; set; } = new();

    /// <summary>Distinct locations in the batch, for the banner and the report.</summary>
    public List<string> AffectedLocations { get; set; } = new();

    /// <summary>
    /// The affected skids' load identifiers. Their count is the skid count on the banner and the
    /// number in the <c>Print Batch (3)</c> label.
    /// </summary>
    public List<string> AffectedLoadIds { get; set; } = new();

    /// <summary>The reconciled selection total.</summary>
    public decimal SelectedTotal { get; set; }

    /// <summary>Null when the operator never entered an expected total.</summary>
    public decimal? ExpectedTotal { get; set; }

    /// <summary>Null whenever <see cref="ExpectedTotal"/> is null.</summary>
    public decimal? Variance { get; set; }

    /// <summary>
    /// The reconciliation tolerance in force when the batch was saved, so Reprint and the report
    /// judge the same difference the same way the selection bar did.
    /// </summary>
    public decimal Tolerance { get; set; }

    /// <summary>When the save succeeded.</summary>
    public DateTime CreatedUtc { get; set; }

    /// <summary>The operator who saved the batch.</summary>
    public int CreatedByUserId { get; set; }

    /// <summary>
    /// The operator's name, shown on the Reprint banner and the batch report. Empty when the session
    /// carried no name, in which case the caller falls back to <see cref="CreatedByUserId"/>.
    /// </summary>
    public string CreatedByDisplayName { get; set; } = string.Empty;

    /// <summary>The source mode the save ran in, recorded because the report names it.</summary>
    public Enum_DataSourceType SourceMode { get; set; }

    /// <summary>How many skids the batch carried.</summary>
    public int SkidCount => AffectedLoadIds.Count;

    /// <summary>
    /// True when an expected total was entered and the batch does not balance within the tolerance
    /// that was in force when it was saved. A difference the selection bar called "within tolerance"
    /// is not reported here as out of balance.
    /// </summary>
    public bool DoesNotBalance =>
        ExpectedTotal.HasValue
        && Variance.HasValue
        && Math.Abs(Variance.Value) > Tolerance;

    /// <summary>True when the batch was never checked against paperwork.</summary>
    public bool WasNotChecked => !ExpectedTotal.HasValue;
}
