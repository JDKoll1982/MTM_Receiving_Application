using System;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Reprint;

namespace MTM_Receiving_Application.Module_Core.Services;

/// <summary>
/// Session-only holder for the batch a save just produced.
/// </summary>
/// <remarks>
/// Registered as a singleton, so <see cref="Current"/> is the session's most recent batch and an app
/// restart empties it. The lock is there because a save finishes on a background continuation while
/// the Reprint page may already be reading the handoff.
/// </remarks>
public sealed class Service_ReprintBatchHandoff : IService_ReprintBatchHandoff
{
    private readonly object _gate = new();
    private Model_ReprintBatchHandoff? _current;

    public Model_ReprintBatchHandoff? Current
    {
        get
        {
            lock (_gate)
            {
                return _current;
            }
        }
    }

    public event EventHandler? HandoffChanged;

    public void Set(Model_ReprintBatchHandoff handoff)
    {
        ArgumentNullException.ThrowIfNull(handoff);

        lock (_gate)
        {
            _current = handoff;
        }

        HandoffChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Clear()
    {
        lock (_gate)
        {
            _current = null;
        }

        HandoffChanged?.Invoke(this, EventArgs.Empty);
    }
}
