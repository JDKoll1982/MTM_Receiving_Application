using System;
using System.Collections.Generic;

namespace MTM_Receiving_Application.Module_Receiving.Models;

/// <summary>
/// One before-and-after value for one field on one skid. Preview and apply are built from the same
/// evaluation, so what the operator reads is what gets applied.
/// </summary>
public sealed class Model_ReceivingBatchFieldChange
{
    public required Enum_ReceivingBatchFieldKey FieldKey { get; init; }

    public string FieldHeader { get; init; } = string.Empty;

    /// <summary>The value on the row before the batch.</summary>
    public string BeforeText { get; init; } = string.Empty;

    /// <summary>The value the batch would put there.</summary>
    public string AfterText { get; init; } = string.Empty;

    /// <summary>False when the batch leaves this row's value alone, as when the part is unchanged.</summary>
    public bool Changes => !string.Equals(BeforeText, AfterText, StringComparison.Ordinal);
}

/// <summary>
/// One line of the preview: the skid, its own location, and the before and after value for each
/// overridden field.
/// </summary>
public sealed class Model_ReceivingBatchRowPreview
{
    /// <summary>Identifies the skid to the operator.</summary>
    public int LoadNumber { get; init; }

    /// <summary>The skid's own location, which an untoggled location field leaves alone.</summary>
    public string Location { get; init; } = string.Empty;

    public IReadOnlyList<Model_ReceivingBatchFieldChange> Changes { get; init; } = (Model_ReceivingBatchFieldChange[])[];
}

/// <summary>
/// What Apply produced: the rows it touched and, per skid, the before and after values.
/// </summary>
public sealed class Model_ReceivingBatchEditResult
{
    public IReadOnlyList<Model_ReceivingLoad> AppliedRows { get; init; } = (Model_ReceivingLoad[])[];

    /// <summary>
    /// Every before and after value per skid and field.
    /// </summary>
    public IReadOnlyList<Model_ReceivingBatchRowPreview> BeforeAndAfter { get; init; } = (Model_ReceivingBatchRowPreview[])[];

    /// <summary>The batch identity the apply was logged under, carried to the save.</summary>
    public string BatchId { get; init; } = string.Empty;

    /// <summary>The part the batch moved the skids to, when a part change was applied.</summary>
    public string? TargetPartId { get; init; }

    public bool HasChanges => AppliedRows.Count > 0;

    public static Model_ReceivingBatchEditResult Empty { get; } = new();
}
