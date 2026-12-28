using System;
using CommunityToolkit.Mvvm.ComponentModel;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Systems;

namespace MTM_Receiving_Application.Module_Shared.ViewModels;

/// <summary>
/// Publishes the application/database version comparison for the title-bar version pill.
/// </summary>
public partial class ViewModel_Shared_VersionStatus : ObservableObject
{
    private readonly IService_SoftwareVersionMonitor _softwareVersionMonitor;
    private readonly IService_Dispatcher _dispatcher;

    private Model_AppVersion? _current;

    public ViewModel_Shared_VersionStatus(
        IService_SoftwareVersionMonitor softwareVersionMonitor,
        IService_Dispatcher dispatcher
    )
    {
        _softwareVersionMonitor =
            softwareVersionMonitor
            ?? throw new ArgumentNullException(nameof(softwareVersionMonitor));
        _dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));
    }

    /// <summary>Gets the application version as the title-bar pill shows it.</summary>
    public string VersionText => _current?.DisplayText ?? "v?";

    /// <summary>Gets a value indicating whether the database reports the same version.</summary>
    public bool IsVersionCurrent => _current?.IsCurrent == true;

    /// <summary>Gets a value indicating whether the version pill must warn.</summary>
    public bool IsVersionMismatch => _current?.IsCurrent != true;

    /// <summary>Gets the version pair in words, for the pill's tooltip.</summary>
    public string VersionDetail =>
        _current is null
            ? "The version was not read."
            : $"Application version {_current.ApplicationVersion}; database version {_current.DatabaseVersion ?? "not reported"}.";

    /// <summary>Gets the screen-reader name for the title-bar pill.</summary>
    public string VersionAccessibleName =>
        IsVersionCurrent
            ? "Version matches the database"
            : "Version does not match the database";

    /// <summary>Follows the monitor from its current comparison and every change after that.</summary>
    public void Attach()
    {
        _softwareVersionMonitor.StatusChanged += OnStatusChanged;
        Apply(_softwareVersionMonitor.Current);
    }

    /// <summary>Stops following the monitor so a closed window keeps no subscription.</summary>
    public void Detach()
    {
        _softwareVersionMonitor.StatusChanged -= OnStatusChanged;
    }

    private void OnStatusChanged(object? sender, EventArgs e)
    {
        var current = _softwareVersionMonitor.Current;
        _dispatcher.TryEnqueue(() => Apply(current));
    }

    private void Apply(Model_AppVersion version)
    {
        _current = version;
        OnPropertyChanged(nameof(VersionText));
        OnPropertyChanged(nameof(IsVersionCurrent));
        OnPropertyChanged(nameof(IsVersionMismatch));
        OnPropertyChanged(nameof(VersionDetail));
        OnPropertyChanged(nameof(VersionAccessibleName));
    }
}
