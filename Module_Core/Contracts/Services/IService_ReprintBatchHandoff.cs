using System;
using MTM_Receiving_Application.Module_Core.Models.Reprint;

namespace MTM_Receiving_Application.Module_Core.Contracts.Services;

/// <summary>
/// Holds the batch a save just produced, for the session only.
/// </summary>
/// <remarks>
/// The member names <c>Set</c>, <c>Current</c>, <c>HandoffChanged</c> and <c>Clear</c> are pinned by
/// the feature spec. Nothing here is persisted: the handoff is lost on restart and Reprint falls
/// back to date search, which needs no schema change.
/// </remarks>
public interface IService_ReprintBatchHandoff
{
    /// <summary>The most recent saved batch, or null when nothing has been saved this session.</summary>
    Model_ReprintBatchHandoff? Current { get; }

    /// <summary>Raised after <see cref="Set"/> and after <see cref="Clear"/>.</summary>
    event EventHandler? HandoffChanged;

    /// <summary>Replaces the current batch. A second save replaces the first.</summary>
    void Set(Model_ReprintBatchHandoff handoff);

    /// <summary>Empties the handoff.</summary>
    void Clear();
}
