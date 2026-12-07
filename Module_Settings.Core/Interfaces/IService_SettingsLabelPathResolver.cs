using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Settings.Core.Models;

namespace MTM_Receiving_Application.Module_Settings.Core.Interfaces;

/// <summary>
/// Resolves the label file a workflow's Print action should open.
/// </summary>
public interface IService_SettingsLabelPathResolver
{
    /// <summary>
    /// Resolves, in order: the operator's path on their MainWindow footer button, the user-scoped
    /// setting the label-path page writes, then the system-scoped fallback. A store whose value is
    /// not an existing .lbl file falls through to the next one, so one stale entry cannot hide a
    /// path that does work.
    /// </summary>
    Task<string> ResolveAsync(Model_LabelPathSource source);
}
