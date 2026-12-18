using System.Collections.Generic;

namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>
/// The facts the Print Labels page reads before enabling its buttons.
/// </summary>
/// <param name="IsSignedIn">True when a signed-in operator has a positive employee number.</param>
/// <param name="HasReceivingQueueRows">True when the receiving active label queue holds rows.</param>
/// <param name="HasDunnageQueueRows">True when the dunnage active label queue holds rows.</param>
/// <param name="HasLotCodeCardRows">True when a saved receiving row needs a lot code card.</param>
/// <param name="UnavailableItemKeys">Item keys whose required service or factory is unavailable.</param>
public sealed record Model_PrintLabelsGateInputs(
    bool IsSignedIn,
    bool HasReceivingQueueRows,
    bool HasDunnageQueueRows,
    bool HasLotCodeCardRows,
    IReadOnlyCollection<string>? UnavailableItemKeys = null
);
