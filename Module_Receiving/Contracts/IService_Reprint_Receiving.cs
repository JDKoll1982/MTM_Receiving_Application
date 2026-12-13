using System.Collections.Generic;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Reprint;
using MTM_Receiving_Application.Module_Receiving.Models;

namespace MTM_Receiving_Application.Module_Receiving.Contracts;

/// <summary>
/// Dedicated reprint contract for Receiving, consumed by the Module_Reprint UI. Wraps the
/// receiving service's reprint history query and re-queue behavior.
/// </summary>
public interface IService_Reprint_Receiving
{
    Task<Model_Dao_Result<List<Model_ReprintHistoryRow>>> GetReprintHistoryAsync(
        Model_ReprintHistoryFilter filter
    );

    /// <summary>
    /// Re-queues the given receiving history ids back into the active label queue, returning a
    /// per-row outcome (queued / already queued / failed). Every queued row is given the marking
    /// recorded for its lot, so a receipt from before the marking feature reprints with its shape
    /// and color. A row whose part is not on the enabled list, or that already carries a marking,
    /// is left as it is, and the history row it came from is never changed.
    /// </summary>
    Task<Model_Dao_Result<Model_ReprintBatchResult>> ReprintAsync(IReadOnlyList<string> historyIds);

    /// <summary>
    /// Reads the active label queue, which is what the reprinted rows were re-queued into. It is the
    /// same data the label itself reads, so a reprinted tag can be printed from the application.
    /// </summary>
    Task<Model_Dao_Result<List<Model_ReceivingLoad>>> GetQueuedLabelsAsync();

    /// <summary>
    /// The part numbers that still receive a lot code, or an empty set when the list cannot be read. A
    /// reprinted tag for a part taken off the list prints without its lot code, as the original would now.
    /// </summary>
    Task<IReadOnlySet<string>> GetEnabledLotMarkingPartsAsync();

    /// <summary>
    /// The part numbers on the welded-coil list, or an empty set when the list cannot be read. A reprinted tag
    /// for a welded part prints the weld graphic, as the original would now.
    /// </summary>
    Task<IReadOnlySet<string>> GetWeldedCoilPartsAsync();
}
