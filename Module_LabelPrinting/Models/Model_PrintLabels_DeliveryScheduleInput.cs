using System;

namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>The inputs the Delivery Schedule modal collects, matching the full tool's filters.</summary>
public sealed record Model_PrintLabels_DeliveryScheduleInput(
    DateTimeOffset? FromDate,
    DateTimeOffset? ToDate,
    string PartSearch,
    string PoSearch,
    string SupplierSearch,
    string CarrierSearch,
    string QuickSearch,
    bool SearchAll,
    bool ScopeParts,
    bool ScopeCoils,
    bool ScopeFlat,
    bool ScopeOutside,
    bool ScopeUninventoried,
    bool ShowNearFilled,
    string NearFillPctText,
    bool ShowOpen,
    bool ShowClosed,
    bool ShowOnTime,
    bool ShowLate
);
