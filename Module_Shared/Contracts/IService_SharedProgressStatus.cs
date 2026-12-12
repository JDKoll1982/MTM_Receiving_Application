using System;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Services;

namespace MTM_Receiving_Application.Module_Shared.Contracts;

/// <summary>
/// Shows the shared status window for work long enough to need explaining, and hands back the reporter
/// for it. The session closes the window when it is disposed, which is what the caller does as soon as
/// the work it was waiting for is done.
/// </summary>
public interface IService_SharedProgressStatus
{
    /// <summary>
    /// Opens the status window and returns a session that reports into it.
    /// </summary>
    /// <param name="title">What the work is, in the operator's words.</param>
    /// <param name="ownerWindowHandle">The window to centre the status on, or zero to leave it to Windows.</param>
    /// <returns>The session; dispose it to close the window.</returns>
    Task<ISharedProgressSession> ShowAsync(string title, IntPtr ownerWindowHandle);
}
