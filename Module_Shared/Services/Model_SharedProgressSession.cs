using System;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_Shared.Services;

/// <summary>
/// One status window, open until the session that owns it is disposed.
/// </summary>
/// <remarks>
/// Reports are made through a <see cref="Progress{T}"/>, which the service creates on the thread that
/// asked for the window. Work that runs on a worker therefore reports safely: the callback is marshalled
/// back to the window's own thread before it touches the view model.
/// </remarks>
public sealed class Model_SharedProgressSession : ISharedProgressSession
{
    private readonly IProgress<Model_SharedProgressStatus> _progress;
    private readonly Window _window;
    private bool _disposed;

    /// <summary>Creates the session around one open window.</summary>
    /// <param name="progress">The reporter that marshals a report to the window's thread.</param>
    /// <param name="window">The window the session closes.</param>
    public Model_SharedProgressSession(
        IProgress<Model_SharedProgressStatus> progress,
        Window window
    )
    {
        _progress = progress ?? throw new ArgumentNullException(nameof(progress));
        _window = window ?? throw new ArgumentNullException(nameof(window));
    }

    /// <summary>Shows one report in the window.</summary>
    /// <param name="value">The report to show.</param>
    public void Report(Model_SharedProgressStatus value)
    {
        if (_disposed)
        {
            return;
        }

        _progress.Report(value);
    }

    /// <summary>Closes the window. Disposing twice is harmless.</summary>
    /// <returns>A completed task once the close has been queued.</returns>
    public ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return ValueTask.CompletedTask;
        }

        _disposed = true;

        if (_window.DispatcherQueue.HasThreadAccess)
        {
            _window.Close();
        }
        else
        {
            _window.DispatcherQueue.TryEnqueue(_window.Close);
        }

        return ValueTask.CompletedTask;
    }
}
