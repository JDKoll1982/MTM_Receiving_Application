using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;

namespace MTM_Receiving_Application.Module_Receiving.Models;

/// <summary>
/// One validation finding for a batch. Every finding names the skids it affects, because a bare
/// count tells the operator nothing about which rows to look at.
/// </summary>
public partial class Model_ReceivingBatchFinding : ObservableObject
{
    public required Enum_ReceivingBatchSeverity Severity { get; init; }

    public required Enum_ReceivingBatchFieldKey FieldKey { get; init; }

    /// <summary>The settings key the operator text is read from.</summary>
    public string MessageKey { get; init; } = string.Empty;

    /// <summary>The formatted sentence, naming the rows.</summary>
    public string Message { get; init; } = string.Empty;

    /// <summary>The affected rows, named rather than counted.</summary>
    public IReadOnlyList<string> AffectedLoadNumbers { get; init; } = (string[])[];

    /// <summary>The affected rows as one operator-facing line, from settings. Empty when none apply.</summary>
    public string AffectedSkidsText { get; init; } = string.Empty;

    /// <summary>Set when the operator acknowledges this finding.</summary>
    [ObservableProperty]
    public partial bool IsAcknowledged { get; set; }

    /// <summary>Exactly one Block finding disables Apply.</summary>
    public bool IsBlocking => Severity == Enum_ReceivingBatchSeverity.Block;

    /// <summary>A Confirm finding keeps Apply enabled but gates it behind one acknowledgement.</summary>
    public bool RequiresAcknowledgement => Severity == Enum_ReceivingBatchSeverity.Confirm;
}
