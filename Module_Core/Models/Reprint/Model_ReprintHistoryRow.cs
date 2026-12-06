using System;

namespace MTM_Receiving_Application.Module_Core.Models.Reprint;

/// <summary>
/// A single history row surfaced on a Reprint Labels sub-page. Kept intentionally compact
/// (date, part, quantity, reference) and module-agnostic so the Reprint page renders the
/// same grid shape for Receiving, Dunnage, and Volvo.
/// </summary>
public class Model_ReprintHistoryRow
{
    /// <summary>
    /// Canonical history identifier used to reprint this row. For Receiving and Volvo this is
    /// the numeric history row id; for Dunnage it is the history <c>load_uuid</c>.
    /// </summary>
    public string HistoryId { get; set; } = string.Empty;

    /// <summary>
    /// The load the history row was written from, from <c>receiving_history.load_id</c>. A saved
    /// batch hands Reprint its load identifiers, so this is what lets the page tick the batch's own
    /// rows instead of guessing from a date.
    /// </summary>
    public string LoadId { get; set; } = string.Empty;

    public DateTime RecordDate { get; set; }

    public string Part { get; set; } = string.Empty;

    public decimal Quantity { get; set; }

    /// <summary>
    /// Module-specific reference shown in the grid (PO number, shipment number, label number, ...).
    /// </summary>
    public string Reference { get; set; } = string.Empty;

    /// <summary>
    /// The lot's marking shape emoji, copied verbatim from the history record. Empty for a row
    /// recorded before the marking feature existed, or for a lot that carries no heat number.
    /// </summary>
    public string HeatShapeCode { get; set; } = string.Empty;

    /// <summary>
    /// The lot's marking color code. Always set and cleared together with the shape.
    /// </summary>
    public string HeatColorCode { get; set; } = string.Empty;

    /// <summary>
    /// The location the skid was received into, from <c>receiving_history.initial_location</c>.
    /// Empty until the reprint query returns it.
    /// </summary>
    public string Location { get; set; } = string.Empty;

    /// <summary>
    /// The heat or lot number, from <c>receiving_history.heat</c>. The reprint query already returns
    /// this column, so the grid can show it without a stored procedure change.
    /// </summary>
    public string HeatLot { get; set; } = string.Empty;

    /// <summary>
    /// Who queued this row the last time it was reprinted. Empty when the row is not queued, and
    /// while the reprint query does not return the queue record's owner.
    /// </summary>
    public string QueuedBy { get; set; } = string.Empty;

    /// <summary>
    /// When this row was last queued for reprint. Null when the row is not queued, and while the
    /// reprint query does not return the queue record's time.
    /// </summary>
    public DateTime? QueuedAt { get; set; }

    /// <summary>
    /// When the history record was written, from <c>receiving_history.created_at</c>. The 24-hour
    /// and 7-day recency filters compare this, never the transaction date, so a batch saved moments
    /// ago is found by when it was written rather than by the date it was received against.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// True when an <c>is_reprint = 1</c> row already exists in the active label queue for this
    /// history record. Such rows render red and cannot be selected for reprint.
    /// </summary>
    public bool AlreadyQueued { get; set; }
}
