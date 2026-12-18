using System;

namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>The inputs the Heat / Lot Management Report modal collects.</summary>
public sealed record Model_PrintLabels_HeatLotInput(
    string SearchText,
    string? PartId,
    DateTimeOffset? FromDate,
    DateTimeOffset? ToDate
);
