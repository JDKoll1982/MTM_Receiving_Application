using System;

namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>The inputs the End of Day Report modal collects.</summary>
/// <param name="StartDate">First day to include.</param>
/// <param name="EndDate">Last day to include.</param>
/// <param name="IncludeReceiving">True to include the Receiving area.</param>
/// <param name="IncludeDunnage">True to include the Non-Inventoried Labels area.</param>
/// <param name="IncludeVolvo">True to include the Volvo area.</param>
public sealed record Model_PrintLabels_EndOfDayReportInput(
    DateTimeOffset? StartDate,
    DateTimeOffset? EndDate,
    bool IncludeReceiving,
    bool IncludeDunnage,
    bool IncludeVolvo
);
