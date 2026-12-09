using System;
using System.Collections.Generic;
using MTM_Receiving_Application.Module_Core.Models.Reprint;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Helpers;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_Receiving.Services;

/// <summary>
/// Turns a saved batch into the report document the preview shows and the printer receives.
/// </summary>
/// <remarks>
/// The layout lives in <see cref="Helper_ReceivingBatchReportPrintDocument"/>, so edit mode and the
/// reprint hand-off cannot drift apart: both reach this one builder and get the same document.
/// </remarks>
public sealed class Service_ReceivingBatchReport : IService_ReceivingBatchReport
{
    /// <inheritdoc />
    public Model_PrintDocument Build(
        Model_ReprintBatchHandoff batch,
        IReadOnlyList<Model_ReceivingLoad> skids,
        decimal tolerance
    )
    {
        ArgumentNullException.ThrowIfNull(batch);
        ArgumentNullException.ThrowIfNull(skids);

        return Helper_ReceivingBatchReportPrintDocument.Create(batch, skids, tolerance);
    }
}