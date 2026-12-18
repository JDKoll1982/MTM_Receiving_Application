using System;

namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>The inputs the Stock &amp; Supply Transaction Sheet modal collects.</summary>
public sealed record Model_PrintLabels_TransactionSheetInput(
    string RangeStart,
    string RangeStop,
    DateTimeOffset? ReceiptStart,
    DateTimeOffset? ReceiptEnd
);
