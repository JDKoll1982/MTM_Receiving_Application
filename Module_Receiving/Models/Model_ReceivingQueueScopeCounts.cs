namespace MTM_Receiving_Application.Module_Receiving.Models;

/// <summary>
/// The three scopes a label queue can be printed under, held as one shape so a surface cannot report a
/// count that belongs to a different scope.
/// </summary>
/// <remarks>
/// The three are deliberately never added together. A queue holding forty tags across three scopes says
/// nothing about how many tags a print action will send, and a total would invite exactly that reading
/// (FR-067, FR-068). Each scope has its own name and its own count, and a surface shows the scopes it can
/// vouch for rather than a figure it guessed.
/// </remarks>
/// <param name="ThisReceipt">The labels the last save queued for the receipt on screen.</param>
/// <param name="SelectedBatch">The labels the reprint page queued for the batch it just reprinted.</param>
/// <param name="SharedQueue">Every operator's pending tags, which no print action may ever send in full.</param>
public sealed record Model_ReceivingQueueScopeCounts(
    int ThisReceipt,
    int SelectedBatch,
    int SharedQueue
)
{
    /// <summary>The finish page's scope.</summary>
    public const string ThisReceiptName = "This receipt";

    /// <summary>The reprint page's scope.</summary>
    public const string SelectedBatchName = "Selected reprint batch";

    /// <summary>The queue itself, which is read and counted but never printed whole.</summary>
    public const string SharedQueueName = "Shared receiving queue";

    /// <summary>Nothing queued anywhere.</summary>
    public static Model_ReceivingQueueScopeCounts Empty { get; } = new(0, 0, 0);

    /// <summary>The receipt's own labels, named and counted.</summary>
    public string ThisReceiptText => Text(ThisReceiptName, ThisReceipt);

    /// <summary>The batch the reprint page queued, named and counted.</summary>
    public string SelectedBatchText => Text(SelectedBatchName, SelectedBatch);

    /// <summary>The shared queue, named and counted.</summary>
    public string SharedQueueText => Text(SharedQueueName, SharedQueue);

    /// <summary>True when this save queued anything, so the receipt's line is worth showing.</summary>
    public bool HasThisReceipt => ThisReceipt > 0;

    /// <summary>True when anything is waiting in the shared queue.</summary>
    public bool HasSharedQueue => SharedQueue > 0;

    private static string Text(string name, int count) => $"{name} ({count})";
}
