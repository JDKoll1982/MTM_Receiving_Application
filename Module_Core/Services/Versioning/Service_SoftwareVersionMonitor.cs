using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using MTM_Receiving_Application.Infrastructure.Configuration;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Data.Application;
using MTM_Receiving_Application.Module_Core.Models.Systems;

namespace MTM_Receiving_Application.Module_Core.Services.Versioning;

/// <summary>
/// Monitors the required application version and publishes the comparison for the title-bar pill.
/// </summary>
public class Service_SoftwareVersionMonitor : IService_SoftwareVersionMonitor
{
    private const string LogContext = "Core.SoftwareVersion";
    private static readonly TimeSpan s_monitoringInterval = TimeSpan.FromMinutes(5);

    private readonly Dao_SoftwareVersion _softwareVersionDao;
    private readonly IService_ApplicationShutdown _applicationShutdown;
    private readonly IService_Dispatcher _dispatcher;
    private readonly IService_LoggingUtility _logger;
    private readonly string _currentVersion;
    private readonly SemaphoreSlim _checkLock = new(1, 1);

    private IService_DispatcherTimer? _monitoringTimer;
    private Model_AppVersion _current;

    public Service_SoftwareVersionMonitor(
        Dao_SoftwareVersion softwareVersionDao,
        IService_Dispatcher dispatcher,
        IService_ApplicationShutdown applicationShutdown,
        IService_LoggingUtility logger,
        IOptions<ApplicationSettings> applicationSettings
    )
    {
        _softwareVersionDao =
            softwareVersionDao ?? throw new ArgumentNullException(nameof(softwareVersionDao));
        _dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));
        _applicationShutdown =
            applicationShutdown ?? throw new ArgumentNullException(nameof(applicationShutdown));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _currentVersion = NormalizeVersion(
            applicationSettings?.Value?.Version
                ?? throw new ArgumentNullException(nameof(applicationSettings))
        );
        _current = new Model_AppVersion(_currentVersion, null);
    }

    /// <inheritdoc />
    public Model_AppVersion Current => _current;

    /// <inheritdoc />
    public event EventHandler? StatusChanged;

    /// <inheritdoc />
    public async Task RefreshAsync()
    {
        if (_applicationShutdown.IsShutdownRequested)
        {
            return;
        }

        if (!await _checkLock.WaitAsync(0))
        {
            return;
        }

        try
        {
            if (string.IsNullOrWhiteSpace(_currentVersion))
            {
                _logger.LogError("Application.Version is missing or empty.", null, LogContext);
                Publish(new Model_AppVersion(_currentVersion, null));
                return;
            }

            var storedVersionResult = await _softwareVersionDao.GetCurrentAsync();
            if (!storedVersionResult.Success)
            {
                if (
                    string.Equals(
                        storedVersionResult.ErrorMessage,
                        "No record found",
                        StringComparison.OrdinalIgnoreCase
                    )
                )
                {
                    var bootstrapResult = await BootstrapVersionRecordAsync();
                    Publish(
                        new Model_AppVersion(
                            _currentVersion,
                            bootstrapResult ? _currentVersion : null
                        )
                    );
                    return;
                }

                _logger.LogError(
                    $"Software version check failed while reading MySQL version: {storedVersionResult.ErrorMessage}",
                    storedVersionResult.Exception,
                    LogContext
                );

                Publish(new Model_AppVersion(_currentVersion, null));
                return;
            }

            var requiredVersion = NormalizeVersion(
                storedVersionResult.Data?.RequiredVersion ?? string.Empty
            );
            var status = new Model_AppVersion(_currentVersion, requiredVersion);
            Publish(status);

            if (status.IsCurrent)
            {
                _logger.LogInfo(
                    $"Software version check passed. Running {_currentVersion}.",
                    LogContext
                );
            }
            else
            {
                _logger.LogWarning(
                    $"Application version mismatch detected. Running {_currentVersion}, required {requiredVersion}.",
                    LogContext
                );
            }
        }
        finally
        {
            _checkLock.Release();
        }
    }

    /// <inheritdoc />
    public void StartMonitoring()
    {
        if (_monitoringTimer != null || _applicationShutdown.IsShutdownRequested)
        {
            return;
        }

        _monitoringTimer = _dispatcher.CreateTimer();
        _monitoringTimer.Interval = s_monitoringInterval;
        _monitoringTimer.IsRepeating = true;
        _monitoringTimer.Tick += OnMonitoringTimerTick;
        _monitoringTimer.Start();

        _logger.LogInfo(
            $"Started software version monitoring every {s_monitoringInterval.TotalMinutes:0} minutes.",
            LogContext
        );
    }

    /// <inheritdoc />
    public void StopMonitoring()
    {
        if (_monitoringTimer == null)
        {
            return;
        }

        _monitoringTimer.Tick -= OnMonitoringTimerTick;
        _monitoringTimer.Stop();
        _monitoringTimer = null;
    }

    private async void OnMonitoringTimerTick(object? sender, object e)
    {
        await RefreshAsync();
    }

    private async Task<bool> BootstrapVersionRecordAsync()
    {
        var bootstrapResult = await _softwareVersionDao.UpsertAsync(
            _currentVersion,
            Environment.UserName
        );
        if (!bootstrapResult.Success)
        {
            _logger.LogError(
                $"Failed to seed software_version with {_currentVersion}: {bootstrapResult.ErrorMessage}",
                bootstrapResult.Exception,
                LogContext
            );
            return false;
        }

        _logger.LogInfo(
            $"Seeded software_version with current application version {_currentVersion}.",
            LogContext
        );
        return true;
    }

    private void Publish(Model_AppVersion status)
    {
        _current = status;
        StatusChanged?.Invoke(this, EventArgs.Empty);
    }

    private static string NormalizeVersion(string version)
    {
        return version.Trim();
    }
}
