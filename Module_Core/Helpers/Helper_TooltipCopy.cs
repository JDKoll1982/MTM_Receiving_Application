using System;
using System.Collections.Generic;

namespace MTM_Receiving_Application.Module_Core.Helpers;

/// <summary>
/// Maps legacy default tooltip wording stored by earlier releases to its corrected copy.
/// </summary>
public static class Helper_TooltipCopy
{
    private static readonly IReadOnlyDictionary<string, string> s_legacyDefaults =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["make Guided my default"] = "Set Guided as my default.",
            ["make Manual my default"] = "Set Manual as my default.",
            ["make Edit my default"] = "Set Edit as my default.",
            ["make Image Search my default"] = "Set Image Search as my default.",
            ["make By Receiver my default"] = "Set By Receiver as my default.",
            ["Fill blank heat numbers from rows above"] =
                "Fill blank heat/lot numbers using the rows above.",
            ["Fill blank package counts from rows above"] =
                "Fill blank package counts using the rows above.",
        };

    /// <summary>
    /// Returns the corrected copy when a stored value is one of the legacy default tooltips.
    /// </summary>
    /// <param name="value">The value read from settings storage.</param>
    /// <returns>The corrected value, or the original value when no correction applies.</returns>
    public static string NormalizeLegacyDefault(string value)
    {
        return !string.IsNullOrEmpty(value) && s_legacyDefaults.TryGetValue(value, out var corrected)
            ? corrected
            : value;
    }
}
