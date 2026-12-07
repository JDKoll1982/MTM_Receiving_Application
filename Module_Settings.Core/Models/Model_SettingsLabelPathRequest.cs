namespace MTM_Receiving_Application.Module_Settings.Core.Models;

/// <summary>
/// Resolved identity for a label path lookup, scoped to the calling module and the footer
/// button being resolved.
/// </summary>
public class Model_SettingsLabelPathRequest
{
    public string Module { get; set; } = string.Empty;
    public string FooterButtonId { get; set; } = string.Empty;
    public string UserCategory { get; set; } = string.Empty;
    public string UserKey { get; set; } = string.Empty;
    public string SystemKey { get; set; } = string.Empty;
}
