using System;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Models.Systems;

namespace MTM_Receiving_Application.Module_Core.Contracts.Services;

/// <summary>
/// Tracks whether the running application version matches the required database version.
/// </summary>
public interface IService_SoftwareVersionMonitor
{
    /// <summary>Gets the latest version comparison.</summary>
    Model_AppVersion Current { get; }

    /// <summary>Raised when the latest version comparison changes.</summary>
    event EventHandler? StatusChanged;

    /// <summary>Reads the required database version and updates <see cref="Current"/>.</summary>
    Task RefreshAsync();

    void StartMonitoring();

    void StopMonitoring();
}
