using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.UI.Xaml;
using MTM_Receiving_Application.Infrastructure.DependencyInjection;
using MTM_Receiving_Application.Infrastructure.Logging;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Helpers.Database;
using MTM_Receiving_Application.Module_Core.Models.Systems;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Services;
using MySql.Data.MySqlClient;
using Serilog;

namespace MTM_Receiving_Application;

/// <summary>
/// Provides application-specific behavior with dependency injection support.
/// Uses modular extension methods for clean composition root organization.
/// </summary>
public partial class App : Application
{
    private readonly IHost _host;
    private readonly object _shutdownSync = new();
    private readonly TaskCompletionSource<bool> _shutdownCompleted = new(
        TaskCreationOptions.RunContinuationsAsynchronously
    );
    private readonly Microsoft.UI.Dispatching.DispatcherQueue? _uiDispatcher;
    private bool _shutdownStarted;

    /// <summary>
    /// Upper bound for graceful shutdown cleanup. If session-end / host-stop / pool
    /// clearing does not finish in this window, the app stops waiting, ends the XAML
    /// message loop and makes sure the process terminates.
    /// </summary>
    private static readonly TimeSpan s_shutdownTimeout = TimeSpan.FromSeconds(8);

    /// <summary>
    /// Upper bound for the session-end database log during shutdown, leaving room inside
    /// <see cref="s_shutdownTimeout"/> for host stop and pool clearing.
    /// </summary>
    private static readonly TimeSpan s_sessionEndTimeout = TimeSpan.FromSeconds(2);

    /// <summary>
    /// Grace period given to Application.Exit() before the process is terminated directly.
    /// </summary>
    private static readonly TimeSpan s_exitGracePeriod = TimeSpan.FromSeconds(1);

    /// <summary>
    /// Gets the main window for the application.
    /// </summary>
    public static Window? MainWindow { get; internal set; }

    /// <summary>
    /// Initializes the singleton application object and sets up dependency injection.
    /// Configures logging, services, and module registrations using extension methods.
    /// </summary>
    public App()
    {
        _uiDispatcher = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread();
        InitializeComponent();
        DispatcherShutdownMode = DispatcherShutdownMode.OnExplicitShutdown;

        // Subscribed before the host is built so even a failure during startup is recorded.
        UnhandledException += OnUnhandledException;

        // LiveCharts2 SkiaSharp renderer setup (used by the Delivery Schedule tool
        // both for the on-screen CartesianChart and for headless chart-image export).
        LiveCharts.Configure(settings => settings.AddSkiaSharp());

        _host = Host.CreateDefaultBuilder()
            .ConfigureAppConfiguration(
                (context, config) =>
                {
                    // Machine-local runtime override (e.g., the Database Config page's target
                    // database selection). Loaded after the default appsettings.json sources so
                    // any key it defines (ConnectionStrings:MySql) wins. Optional: when absent
                    // the app behaves exactly as before.
                    config.AddJsonFile(
                        Path.Combine(AppContext.BaseDirectory, "appsettings.local.json"),
                        optional: true,
                        reloadOnChange: false
                    );
                }
            )
            // Same server rule the deployment tool uses: keep the configured MySQL server when it
            // answers, otherwise fall back to the spare (127.0.0.1 by default), so a PC that cannot
            // see the shop server still starts instead of burning the connect timeout on every call.
            //
            // The connection string is read from the same files the host is about to load, because
            // HostBuilderContext.Configuration holds only 'contentRoot' while these callbacks run.
            // Reading it from there returned null on every launch, which meant this fallback never
            // fired and a PC off the shop network kept aiming at the unreachable server. The chosen
            // values are added to the real chain below, which is what the rest of the app reads.
            .ConfigureAppConfiguration(
                (context, config) =>
                {
                    var contentRoot =
                        context.Configuration["contentRoot"] ?? Directory.GetCurrentDirectory();

                    var bootstrap = new ConfigurationBuilder()
                        .SetBasePath(contentRoot)
                        .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
                        .AddJsonFile(
                            $"appsettings.{context.HostingEnvironment.EnvironmentName}.json",
                            optional: true,
                            reloadOnChange: false
                        )
                        .AddJsonFile(
                            Path.Combine(AppContext.BaseDirectory, "appsettings.local.json"),
                            optional: true,
                            reloadOnChange: false
                        )
                        .AddEnvironmentVariables()
                        .Build();

                    var resolution = Helper_Database_ServerFallback.Resolve(
                        bootstrap.GetConnectionString("MySql"),
                        bootstrap[Helper_Database_ServerFallback.FallbackServerConfigurationKey]
                    );

                    var outcome = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
                    {
                        [Helper_Database_ServerFallback.SelectedServerConfigurationKey] =
                            resolution.SelectedServer ?? string.Empty,
                        [Helper_Database_ServerFallback.SummaryConfigurationKey] = resolution.Describe(),
                        [Helper_Database_ServerFallback.UsedFallbackConfigurationKey] =
                            resolution.UsedFallback ? bool.TrueString : bool.FalseString,
                    };

                    if (resolution.UsedFallback && resolution.ConnectionString is not null)
                    {
                        outcome["ConnectionStrings:MySql"] = resolution.ConnectionString;
                    }

                    config.AddInMemoryCollection(outcome);

                    System.Diagnostics.Debug.WriteLine($"[DB] {resolution.Describe()}");
                }
            )
            .UseSerilog(
                (context, configuration) =>
                    SerilogConfiguration.Configure(configuration, context.Configuration)
            )
            .ConfigureServices(
                (context, services) =>
                {
                    // ===== CORE INFRASTRUCTURE =====
                    // Error handling, logging, notifications, authentication, UI services
                    services.AddCoreServices(context.Configuration);

                    // ===== CQRS INFRASTRUCTURE (MediatR + FluentValidation) =====
                    // Command/Query handlers with pipeline behaviors: Logging → Validation → Audit
                    services.AddCqrsInfrastructure();

                    // ===== FEATURE MODULES =====
                    // Receiving, Dunnage, Volvo, Reporting, Settings, Shared
                    // Each module registers its DAOs, services, ViewModels, and Views
                    services.AddModuleServices(context.Configuration);
                }
            )
            .Build();
    }

    /// <summary>
    /// Records unhandled exceptions to Serilog and the debug output before the process dies.
    /// Without this, XAML failures such as an unresolvable resource key never reach the hosted
    /// logging pipeline, so a crash that stops the app leaves no trace in logs/app-*.txt.
    /// The exception is left unhandled so startup and shutdown behaviour is unchanged.
    /// </summary>
    /// <param name="sender">The application raising the event.</param>
    /// <param name="e">The unhandled exception and its message.</param>
    private static void OnUnhandledException(
        object sender,
        Microsoft.UI.Xaml.UnhandledExceptionEventArgs e
    )
    {
        try
        {
            var message = e.Exception?.ToString() ?? e.Message;
            Serilog.Log.Fatal(
                e.Exception,
                "Unhandled exception reached the application dispatcher."
            );
            System.Diagnostics.Debug.WriteLine($"[UnhandledException] {message}");
        }
        catch
        {
            // Logging must never mask or replace the original failure.
        }
    }

    /// <summary>
    /// Invoked when the application is launched.
    /// Starts the application startup service and subscribes to session events.
    /// </summary>
    /// <param name="args">The launch activation arguments.</param>
    protected override async void OnLaunched(LaunchActivatedEventArgs args)
    {
        await _host.StartAsync();

        // XAML-instantiated behaviours cannot take DI, so the shared tooltip service is published here
        // before the startup service builds the main window and its title bar.
        SharedServiceLocator.TooltipService = _host.Services.GetService<IService_SharedTooltip>();

        // Start the independent Infor Visual reachability probe so cached reads and recovery have a verdict.
        _host.Services
            .GetService<MTM_Receiving_Application.Module_Core.Data.InforVisual.Cache.Service_InforVisualProbeHost>()
            ?.Start();

        var shutdownService = _host.Services.GetRequiredService<IService_ApplicationShutdown>();
        var sessionManager = _host.Services.GetRequiredService<IService_UserSessionManager>();
        sessionManager.SessionTimedOut += OnSessionTimedOut;

        var startupService = _host.Services.GetRequiredService<IService_OnStartup_AppLifecycle>();
        await startupService.StartAsync();

        var themeManager = _host.Services.GetRequiredService<IService_ThemeManager>();
        await themeManager.ApplySavedThemeAsync();

        var searchTokenService = _host.Services.GetRequiredService<IService_SearchTokenService>();
        await searchTokenService.InitializeAsync();

        if (shutdownService.IsShutdownRequested)
        {
            await EnsureShutdownAsync(
                shutdownService.Reason ?? "startup_shutdown",
                shutdownService.ExitCode
            );
            return;
        }

        var softwareVersionMonitor =
            _host.Services.GetRequiredService<IService_SoftwareVersionMonitor>();
        softwareVersionMonitor.StartMonitoring();

        if (MainWindow != null)
        {
            MainWindow.Closed += OnMainWindowClosed;
        }
    }

    /// <summary>
    /// Handles session timeout events by closing the application.
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void OnSessionTimedOut(object? sender, Model_SessionTimedOutEventArgs e)
    {
        _ = RequestShutdownAsync("session_timeout");
    }

    /// <summary>
    /// Handles main window closed event by ending the user session.
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="args"></param>
    private void OnMainWindowClosed(object sender, WindowEventArgs args)
    {
        var shutdownService = _host.Services.GetRequiredService<IService_ApplicationShutdown>();
        var reason = shutdownService.Reason ?? "manual_close";
        _ = EnsureShutdownAsync(reason, shutdownService.ExitCode);
    }

    private Task EnsureShutdownAsync(string reason, int exitCode = 0)
    {
        lock (_shutdownSync)
        {
            if (_shutdownStarted)
            {
                return _shutdownCompleted.Task;
            }

            _shutdownStarted = true;
        }

        // Armed before any UI work: a stuck UI thread or message loop must not be able to keep the
        // process alive past the shutdown budget, whether or not the continuation below ever runs.
        ScheduleProcessTermination(
            exitCode,
            s_shutdownTimeout + s_exitGracePeriod,
            "The application process was still alive after its shutdown deadline; terminating it."
        );

        // Started after the guard is set: ShutdownCoreAsync synchronously closes the main
        // window, whose Closed handler re-enters EnsureShutdownAsync on this same thread.
        // Without the guard, the re-entrant call started a second shutdown and left its
        // UI-context continuations to fail once the first shutdown called Exit(). Closing the
        // window and calling Application.Exit() must happen on the thread that owns XAML, so a
        // request made from a background caller is marshalled onto the UI dispatcher.
        if (_uiDispatcher is { } dispatcher && !dispatcher.HasThreadAccess)
        {
            if (
                !dispatcher.TryEnqueue(() =>
                {
                    _ = ShutdownCoreAsync(reason, exitCode);
                })
            )
            {
                _ = ShutdownCoreAsync(reason, exitCode);
            }
        }
        else
        {
            _ = ShutdownCoreAsync(reason, exitCode);
        }

        return _shutdownCompleted.Task;
    }

    private async Task ShutdownCoreAsync(string reason, int exitCode)
    {
        try
        {
            var shutdownService =
                _host.Services.GetRequiredService<IService_ApplicationShutdown>();
            shutdownService.RequestShutdown(reason, exitCode);

            // Every close-point converges on this method, so close the main window here
            // (a no-op when it is already closed or closing).
            try
            {
                MainWindow?.Close();
            }
            catch
            {
                // Window is already closed or closing.
            }

            // Bound the graceful cleanup: a slow or hung step must never keep the process
            // alive after the last window closes.
            var cleanup = RunShutdownCleanupAsync(reason);
            var completed = await Task.WhenAny(cleanup, Task.Delay(s_shutdownTimeout));
            if (completed != cleanup)
            {
                Log.Warning(
                    $"App shutdown cleanup did not finish within {s_shutdownTimeout.TotalSeconds:0} seconds; forcing exit."
                );
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error during application shutdown");
        }
        finally
        {
            Environment.ExitCode = exitCode;
            _shutdownCompleted.TrySetResult(true);

            // Armed first so nothing in the Exit request can keep the fallback from running.
            // Application.Exit() can return without ending the process once no window is left for it
            // to close, or when it closes a window set mid-iteration. This thread-pool timer does not
            // depend on the message loop, so the process ends even then.
            ScheduleProcessTermination(
                exitCode,
                s_exitGracePeriod,
                "The process did not end after Application.Exit(); terminating it."
            );

            RequestWinUiExit();
        }
    }

    private void RequestWinUiExit()
    {
        void ExitOnUiThread()
        {
            try
            {
                Exit();
            }
            catch (Exception ex)
            {
                try
                {
                    Log.Warning(ex, "Application.Exit failed during shutdown");
                }
                catch
                {
                    // The host may already be disposed; the process exit fallback is still armed.
                }
            }
        }

        try
        {
            if (_uiDispatcher is not { } dispatcher || dispatcher.HasThreadAccess)
            {
                ExitOnUiThread();
                return;
            }

            if (!dispatcher.TryEnqueue(ExitOnUiThread))
            {
                Log.Warning(
                    "The UI dispatcher was unavailable to request Application.Exit during shutdown"
                );
            }
        }
        catch (Exception ex)
        {
            try
            {
                Log.Warning(ex, "Requesting Application.Exit failed during shutdown");
            }
            catch
            {
                // The host may already be disposed; the process exit fallback is still armed.
            }
        }
    }

    private static void ScheduleProcessTermination(int exitCode, TimeSpan delay, string message)
    {
        _ = Task.Run(async () =>
        {
            await Task.Delay(delay).ConfigureAwait(false);

            try
            {
                Log.Warning(message);
            }
            catch
            {
                // Logging must not prevent the process from ending.
            }

            Environment.Exit(exitCode);
        });
    }

    private async Task RunShutdownCleanupAsync(string reason)
    {
        try
        {
            _host.Services.GetService<IService_SoftwareVersionMonitor>()?.StopMonitoring();

            var sessionManager = _host.Services.GetRequiredService<IService_UserSessionManager>();
            sessionManager.SessionTimedOut -= OnSessionTimedOut;

            if (MainWindow != null)
            {
                MainWindow.Closed -= OnMainWindowClosed;
            }

            // The session-end log is a best-effort audit write. Bound it so an unreachable MySQL
            // server cannot consume the whole shutdown budget before the pools are cleared and the
            // host is stopped.
            var sessionEnd = sessionManager.EndSessionAsync(reason);
            var completed = await Task.WhenAny(sessionEnd, Task.Delay(s_sessionEndTimeout));
            if (completed == sessionEnd)
            {
                await sessionEnd;
            }
            else
            {
                Log.Warning(
                    $"Session end logging did not finish within {s_sessionEndTimeout.TotalSeconds:0} seconds; continuing shutdown."
                );
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error ending session during shutdown");
        }

        try
        {
            MySqlConnection.ClearAllPools();
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Failed to clear MySQL pools during shutdown");
        }

        try
        {
            SqlConnection.ClearAllPools();
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Failed to clear SQL pools during shutdown");
        }

        try
        {
            using var timeoutCts = new System.Threading.CancellationTokenSource(
                TimeSpan.FromSeconds(5)
            );
            await _host.StopAsync(timeoutCts.Token);
        }
        catch (OperationCanceledException ex)
        {
            Log.Warning(ex, "Host shutdown timed out");
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error stopping host during shutdown");
        }

        try
        {
            if (_host is IAsyncDisposable asyncDisposableHost)
            {
                await asyncDisposableHost.DisposeAsync();
            }
            else
            {
                _host.Dispose();
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error disposing host during shutdown");
        }
    }

    /// <summary>
    /// [DEPRECATED] Service Locator anti-pattern - use constructor injection instead.
    /// This method exists temporarily for backward compatibility with legacy code.
    /// TODO: Refactor all App.GetService() calls to use constructor injection.
    /// </summary>
    /// <typeparam name="T">The service type to retrieve.</typeparam>
    /// <returns>The requested service instance.</returns>
    /// <exception cref="InvalidOperationException">Thrown if the service is not registered.</exception>
    [Obsolete(
        "Service Locator is an anti-pattern. Use constructor injection instead. See: https://blog.ploeh.dk/2010/02/03/ServiceLocatorisanAnti-Pattern/"
    )]
    public static T GetService<T>()
        where T : class
    {
        if (Current is not App app)
        {
            throw new InvalidOperationException("Application instance not available");
        }

        return app._host.Services.GetService<T>()
            ?? throw new InvalidOperationException($"Service {typeof(T).Name} not found");
    }

    internal static Task RequestShutdownAsync(string reason, int exitCode = 0)
    {
        if (Current is not App app)
        {
            throw new InvalidOperationException("Application instance not available");
        }

        return app.EnsureShutdownAsync(reason, exitCode);
    }
}
