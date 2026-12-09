using System.Collections.Generic;
using MTM_Receiving_Application.Module_Core.Models.Reprint;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_Receiving.Contracts;

/// <summary>
/// Builds the printable record of one saved batch.
/// </summary>
public interface IService_ReceivingBatchReport
{
    /// <summary>
    /// Builds the report for <paramref name="batch"/> from the skids it changed.
    /// </summary>
    /// <param name="tolerance">
    /// The configured reconciliation tolerance, so the report states the same balance the screen did.
    /// </param>
    Model_PrintDocument Build(
        Model_ReprintBatchHandoff batch,
        IReadOnlyList<Model_ReceivingLoad> skids,
        decimal tolerance
    );
}
