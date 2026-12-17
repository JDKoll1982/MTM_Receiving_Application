using System.Collections.Generic;

namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>
/// A validated start-to-stop rack label range, with the locations it expands to.
/// </summary>
/// <param name="StartLocation">The lower, canonical location after any swap.</param>
/// <param name="StopLocation">The upper, canonical location after any swap.</param>
/// <param name="WasSwapped">True when the operator entered the stop before the start.</param>
/// <param name="Locations">Every label location from Start to Stop, in print order.</param>
public sealed record Model_RackLabelRangePlan(
    string StartLocation,
    string StopLocation,
    bool WasSwapped,
    IReadOnlyList<string> Locations
);
