using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace MTM_Receiving_Application.Module_Receiving.Models;

/// <summary>
/// One saved non-PO reference as the dialog shows it: the entry itself plus the state of its own
/// inline delete prompt, so each row can name its delete button, disable it while the delete is in
/// flight and show its own retry when the delete fails (FR-035).
/// </summary>
public partial class Model_ReceivingNonPOEntryRow : ObservableObject
{
    public Model_ReceivingNonPOEntryRow(Model_ReceivingNonPOEntry entry)
    {
        Entry = entry ?? throw new ArgumentNullException(nameof(entry));
    }

    /// <summary>The stored reference this row stands for.</summary>
    public Model_ReceivingNonPOEntry Entry { get; }

    /// <summary>The stored reference's key.</summary>
    public int Id => Entry.Id;

    /// <summary>The stored reference's value.</summary>
    public string Value => Entry.Value;

    /// <summary>The accessible name of this row's delete button, naming its reference (FR-035).</summary>
    public string DeleteAccessibleName => $"Remove saved reference {Value}";

    /// <summary>The accessible name of this row's inline Cancel button, the safe choice (FR-035).</summary>
    public string CancelAccessibleName => $"Keep saved reference {Value}";

    /// <summary>True while the inline "remove this reference?" prompt is open on this row.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDeleteButtonEnabled))]
    public partial bool IsDeletePromptOpen { get; set; }

    /// <summary>
    /// True while this row's delete is in flight: the button is disabled and a second press is
    /// ignored, so a double click can never send two deletes (FR-035).
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDeleteButtonEnabled))]
    [NotifyPropertyChangedFor(nameof(IsDeleteRetryVisible))]
    public partial bool IsDeletePending { get; set; }

    /// <summary>True when the last delete failed and this row is offering its visible retry.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDeleteRetryVisible))]
    public partial bool IsDeleteFailed { get; set; }

    /// <summary>The safe failure message shown beside the retry.</summary>
    [ObservableProperty]
    public partial string DeleteFailureText { get; set; } = string.Empty;

    /// <summary>True when this row's delete button can be pressed.</summary>
    public bool IsDeleteButtonEnabled => !IsDeletePending && !IsDeletePromptOpen;

    /// <summary>True when this row shows its visible retry.</summary>
    public bool IsDeleteRetryVisible => IsDeleteFailed && !IsDeletePending;
}
