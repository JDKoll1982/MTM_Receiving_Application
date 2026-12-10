using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Shared.ViewModels;

namespace MTM_Receiving_Application.Module_Shared.Contracts;

/// <summary>
/// Opens the one print window for a surface. The window is a shell: it shows the page the requester
/// needs and the setup the job will use, so no flyout ever has to borrow space from the page that
/// asked for the print.
/// </summary>
public interface IService_SharedPrintWindowLauncher
{
    /// <summary>
    /// Shows the print window for one surface's control, on the page that surface prints as.
    /// </summary>
    /// <param name="control">The surface's print control, which owns every action the window offers.</param>
    /// <returns>A task that completes when the window has been closed.</returns>
    Task ShowAsync(ViewModel_Shared_PrintControl control);
}
