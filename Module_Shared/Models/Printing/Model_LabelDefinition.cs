using System.Collections.Generic;

namespace MTM_Receiving_Application.Module_Shared.Models.Printing;

/// <summary>
/// One entry in the label catalogue: which print type a label prints as, how far it has moved off
/// LABELVIEW, and which fixture proves the native layout.
/// </summary>
public sealed class Model_LabelDefinition
{
    /// <summary>Existing label key, for example <c>Receiving</c>.</summary>
    public string LabelKey { get; set; } = string.Empty;

    /// <summary>The template's own name, for example <c>Expo - Receiving Label App ver 1.1</c>.</summary>
    public string LabelName { get; set; } = string.Empty;

    /// <summary>The print type this label prints as; resolves its setup and shape.</summary>
    public string PrintTypeKey { get; set; } = string.Empty;

    /// <summary>Bumped when the native layout changes; recorded in the job log.</summary>
    public string TemplateRevision { get; set; } = string.Empty;

    /// <summary>True once the in-app layout exists and passes its checks.</summary>
    public bool IsNativeReady { get; set; }

    /// <summary>True while the LABELVIEW fallback is still offered for this label.</summary>
    public bool OffersLabelViewFallback { get; set; } = true;

    /// <summary>The fixture that proves the label, for example <c>LabelReceivingTemplateTests</c>.</summary>
    public string VerificationFixture { get; set; } = string.Empty;

    /// <summary>
    /// What this label's layout had to assume, one line each, so the owner can settle them on the tag and
    /// on paper. Empty for a label whose decode settled everything.
    /// </summary>
    public IReadOnlyList<string> Assumptions { get; set; } = (string[])[];
}
