using System;

namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>The inputs the Receiving Analytics modal collects.</summary>
public sealed record Model_PrintLabels_ReceivingAnalyticsInput(
    DateTimeOffset? FromDate,
    DateTimeOffset? ToDate,
    bool IsIncoming,
    string Period,
    bool ScopeParts,
    bool ScopeCoils,
    bool ScopeFlat,
    bool ScopeOutside,
    bool ScopeUninventoried
);
