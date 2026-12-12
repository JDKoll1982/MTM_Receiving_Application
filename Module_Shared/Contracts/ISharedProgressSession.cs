using System;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_Shared.Contracts;

/// <summary>
/// One open status window: the reporter the work writes into, and the disposal that closes the window.
/// The work holds this, so it neither knows nor decides how the window is shown.
/// </summary>
public interface ISharedProgressSession : IProgress<Model_SharedProgressStatus>, IAsyncDisposable
{
}
