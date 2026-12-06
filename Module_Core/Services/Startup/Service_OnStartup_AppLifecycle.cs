using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Helpers;
using MTM_Receiving_Application.Module_Core.Helpers.Database;
using MTM_Receiving_Application.Module_Core.Helpers.UI;
using MTM_Receiving_Application.Module_Core.Models.Systems;
using MTM_Receiving_Application.Module_Dunnage.Contracts;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Settings.Core.Data;
using MTM_Receiving_Application.Module_Settings.Core.Models;
using MTM_Receiving_Application.Module_Shared.ViewModels;
using MTM_Receiving_Application.Module_Shared.Views;
using MySql.Data.MySqlClient;

namespace MTM_Receiving_Application.Module_Core.Services.Startup;
public class Service_OnStartup_AppLifecycle : IService_OnStartup_AppLifecycle
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IService_Authentication _authService;
    private readonly IService_UserSessionManager _sessionManager;
    private readonly IService_UserLoginCoordinator _userLoginCoordinator;
    private readonly IService_SoftwareVersionMonitor _softwareVersionMonitor;
    private readonly IService_ApplicationShutdown _applicationShutdown;
    private readonly IService_ErrorHandler _errorHandler;
    private readonly IService_ReceivingLabelData _labelDataService;
    private readonly IService_DunnageImageStorage _dunnageImageStorage;
    private readonly Dao_SettingsCoreRoles _rolesDao;
    private readonly Dao_SettingsCoreUserRoles _userRolesDao;
    private View_Shared_SplashScreenWindow? _splashScreen;

    /// <summary>Times the whole startup, so the log says where a slow launch actually went.</summary>
    private readonly System.Diagnostics.Stopwatch _startupClock =
        System.Diagnostics.Stopwatch.StartNew();

    private long _lastMarkMilliseconds;

    private IService_LoggingUtility? _startupLogger;

    private IService_LoggingUtility? StartupLogger =>
        _startupLogger ??= _serviceProvider.GetService<IService_LoggingUtility>();

    /// <summary>
    /// Records how long the startup section that just finished took, in the log, against the clock the
    /// whole launch shares. Without this a slow start is only ever described as "a long pause", which
    /// cannot be fixed.
    /// </summary>
    private void MarkStartupSection(string name)
    {
        var now = _startupClock.ElapsedMilliseconds;
        var elapsed = now - _lastMarkMilliseconds;
        _lastMarkMilliseconds = now;

        StartupLogger?.LogInfo(
            $"Startup timing: {name} took {elapsed} ms (total {now} ms).",
            nameof(Service_OnStartup_AppLifecycle)
        );
    }

    public Service_OnStartup_AppLifecycle(
        IServiceProvider serviceProvider,
        IService_Authentication authService,
        IService_UserSessionManager sessionManager,
        IService_UserLoginCoordinator userLoginCoordinator,
        IService_SoftwareVersionMonitor softwareVersionMonitor,
        IService_ApplicationShutdown applicationShutdown,
        IService_ErrorHandler errorHandler,
        IService_ReceivingLabelData labelDataService,
        IService_DunnageImageStorage dunnageImageStorage,
        Dao_SettingsCoreRoles rolesDao,
        Dao_SettingsCoreUserRoles userRolesDao
    )
    {
        _serviceProvider = serviceProvider;
        _authService = authService;
        _sessionManager = sessionManager;
        _userLoginCoordinator = userLoginCoordinator;
        _softwareVersionMonitor = softwareVersionMonitor;
        _applicationShutdown = applicationShutdown;
        _errorHandler = errorHandler;
        _labelDataService = labelDataService;
        _dunnageImageStorage = dunnageImageStorage;
        _rolesDao = rolesDao;
        _userRolesDao = userRolesDao;
    }

    public async Task StartAsync()
    {
        try
        {
            // 1. Show splash screen immediately (0-15%)
            _splashScreen =
                _serviceProvider.GetRequiredService<View_Shared_SplashScreenWindow>();
            _splashScreen.Activate();
            UpdateSplash(5, "Starting application...");
            await Task.Delay(100);
            if (ShouldAbortStartup())
            {
                return;
            }

            // 2. Create Main Window (hidden initially)
            UpdateSplash(15, "Loading main window...");
            UpdateSplashStep(30, "Building the application shell...");
            var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
            App.MainWindow = mainWindow;
            UpdateSplashStep(100, "Application shell ready.");
            MarkStartupSection("Main window shell");

            // 2a. Prove the database chosen at configuration time actually answers. Configuration
            // already asked the shop server and then the spare; this is the point where a launch
            // with no reachable database stops and says so, instead of continuing until the first
            // data call throws "Unable to connect to any of the specified MySQL hosts".
            UpdateSplash(18, "Checking the database...");
            if (!await ConfirmDatabaseReachableAsync())
            {
                return;
            }

            MarkStartupSection("Database check");

            // Give UI thread time to initialize
            await Task.Delay(100);
            if (ShouldAbortStartup())
            {
                return;
            }

            // 3. Initialize Services (20%)
            UpdateSplash(20, "Initializing services...");
            await Task.Delay(300);
            if (ShouldAbortStartup())
            {
                return;
            }

            // 3a. Refresh Dunnage image cache (network -> local)
            UpdateSplash(24, "Preparing Dunnage image assets...");
            UpdateSplashStep(10, "Reading the Dunnage image folder...");
            await _dunnageImageStorage.RefreshConfiguredRootFolderAsync();
            SetSplashIndeterminate("Syncing Dunnage images from network...");
            UpdateSplashStep(50, "Copying new Dunnage images to this PC...");
            await _dunnageImageStorage.SyncLocalCacheAsync();
            UpdateSplashStep(100, "Dunnage images ready.");
            UpdateSplash(28, "Dunnage image assets ready.");
            MarkStartupSection("Dunnage image cache");
            if (ShouldAbortStartup())
            {
                return;
            }

            // 3. Check if Windows user exists (30%)
            UpdateSplash(30, "Checking user account...");
            var windowsUser = Environment.UserName;
            var userCheckResult = await _authService.AuthenticateByWindowsUsernameAsync(
                windowsUser
            );

            Model_User? authenticatedUser = null;
            string authMethod = "";

            // If user doesn't exist, create account first (before workstation detection)
            if (!userCheckResult.Success)
            {
                SetSplashIndeterminate(
                    "User account not found. Waiting for account creation..."
                );

                // Show New User Setup Dialog as child of splash screen
                var newUserViewModel =
                    _serviceProvider.GetRequiredService<ViewModel_Shared_NewUserSetup>();
                newUserViewModel.WindowsUsername = windowsUser;
                newUserViewModel.CreatedBy = windowsUser; // Self-creation (physical presence is authorization)

                var newUserDialog = new View_Shared_NewUserSetupDialog(newUserViewModel);

                // Set splash screen as parent
                if (_splashScreen?.Content is Microsoft.UI.Xaml.UIElement rootElement)
                {
                    _splashScreen.SetWindowSize(950, 900);
                    _splashScreen.CenterOnScreen();
                    newUserDialog.XamlRoot = rootElement.XamlRoot;
                }

                // Show dialog and wait for result
                var dialogResult = await newUserDialog.ShowAsync();

                // Check result
                if (newUserViewModel.NewEmployeeNumber > 0 && !newUserViewModel.IsCancelled)
                {
                    // Account created successfully - assign default role for backwards compatibility
                    await AssignDefaultRoleIfMissingAsync(newUserViewModel.NewEmployeeNumber);

                    // Re-authenticate to get full user data
                    UpdateSplash(40, "Employee account created...");
                    userCheckResult = await _authService.AuthenticateByWindowsUsernameAsync(
                        windowsUser
                    );

                    if (userCheckResult.Success)
                    {
                        authenticatedUser = userCheckResult.User;
                        UpdateSplash(45, $"Account created for {authenticatedUser?.FullName}");
                    }
                    else
                    {
                        // Resilience: if the DB lookup doesn't immediately return the user (e.g. mismatch or timing),
                        // continue startup with the known data instead of shutting down.
                        authenticatedUser = new Model_User
                        {
                            EmployeeNumber = newUserViewModel.NewEmployeeNumber,
                            WindowsUsername = windowsUser,
                            FullName = newUserViewModel.FullName,
                            Department = newUserViewModel.Department,
                            Shift = newUserViewModel.Shift,
                            Pin = newUserViewModel.Pin,
                            IsActive = true,
                            VisualUsername = newUserViewModel.VisualUsername,
                            VisualPassword = newUserViewModel.VisualPassword,
                        };

                        ApplySafeUserDefaults(authenticatedUser);

                        await _errorHandler.HandleErrorAsync(
                            $"User account was created but could not be reloaded by username '{windowsUser}'. Continuing with in-memory user for this session.",
                            Models.Enums.Enum_ErrorSeverity.Warning,
                            showDialog: false
                        );

                        UpdateSplash(45, $"Account created for {authenticatedUser.FullName}");
                    }
                }
                else if (newUserViewModel.IsCancelled)
                {
                    // User cancelled account creation - close app properly
                    await _errorHandler.HandleErrorAsync(
                        "User account creation cancelled. Application closing.",
                        Models.Enums.Enum_ErrorSeverity.Info,
                        showDialog: false
                    );

                    RequestShutdown("new_user_setup_cancelled");
                    return;
                }
            }
            else
            {
                // User exists - use existing user account
                authenticatedUser = userCheckResult.User;
            }

            // Assign default role if user doesn't have any (backwards compatibility)
            if (authenticatedUser != null)
            {
                await AssignDefaultRoleIfMissingAsync(authenticatedUser.EmployeeNumber);
            }

            // Ensure first-run never proceeds with missing defaults.
            // Database schema may be mid-migration; apply safe app-level defaults.
            ApplySafeUserDefaults(authenticatedUser);

            // 4. Detect Workstation (50%)
            UpdateSplash(50, "Detecting workstation configuration...");
            MarkStartupSection("User account check");
            UpdateSplashStep(50, "Reading this computer's name and role...");
            var workstationConfig = await _authService.DetectWorkstationTypeAsync();
            UpdateSplashStep(100, $"{workstationConfig.WorkstationType} on {workstationConfig.ComputerName}.");

            // Debug logging
            System.Diagnostics.Debug.WriteLine(
                $"Workstation: {workstationConfig.ComputerName}"
            );
            System.Diagnostics.Debug.WriteLine($"Type: {workstationConfig.WorkstationType}");
            System.Diagnostics.Debug.WriteLine(
                $"Is Shared: {workstationConfig.IsSharedTerminal}"
            );
            System.Diagnostics.Debug.WriteLine(
                $"Is Personal: {workstationConfig.IsPersonalWorkstation}"
            );

            // 5. Determine authentication method based on workstation type (55-80%)
            if (workstationConfig.IsPersonalWorkstation)
            {
                // Personal workstation - use Windows auto-login
                UpdateSplash(55, "Personal workstation - Windows authentication");
                authMethod = "windows_auto";
                UpdateSplash(80, $"Welcome, {authenticatedUser?.FullName}");
            }
            else if (workstationConfig.IsSharedTerminal)
            {
                // Shared terminal - require PIN authentication
                // Clear any pre-authenticated user (from Windows auth) to ensure PIN is required
                authenticatedUser = null;

                SetSplashIndeterminate("Shared terminal detected. Waiting for PIN login...");

                // Show PIN login dialog as child of splash screen
                var loginViewModel =
                    _serviceProvider.GetRequiredService<ViewModel_Shared_SharedTerminalLogin>();
                var loginDialog = new View_Shared_SharedTerminalLoginDialog(loginViewModel);

                // Set splash screen as parent
                if (_splashScreen?.Content is Microsoft.UI.Xaml.UIElement rootElement)
                {
                    loginDialog.XamlRoot = rootElement.XamlRoot;
                }

                // Show dialog and wait for result
                var dialogResult = await loginDialog.ShowAsync();

                // Check result
                if (
                    loginViewModel.AuthenticatedUser != null
                    && !loginViewModel.IsCancelled
                    && !loginViewModel.IsLockedOut
                )
                {
                    // Authentication successful - override with PIN-authenticated user
                    authenticatedUser = loginViewModel.AuthenticatedUser;
                    authMethod = "pin_login";
                    UpdateSplash(80, $"Welcome, {authenticatedUser.FullName}");
                }
                else if (loginViewModel.IsLockedOut)
                {
                    // Maximum attempts exceeded - log and close app
                    await _errorHandler.HandleErrorAsync(
                        "Maximum login attempts exceeded. Application closing for security.",
                        Models.Enums.Enum_ErrorSeverity.Warning,
                        showDialog: false
                    );

                    RequestShutdown("shared_terminal_locked_out");
                    return;
                }
                else if (loginViewModel.IsCancelled)
                {
                    // User cancelled login - close app
                    await _errorHandler.HandleErrorAsync(
                        "User cancelled login. Application closing.",
                        Models.Enums.Enum_ErrorSeverity.Info,
                        showDialog: false
                    );

                    RequestShutdown("shared_terminal_login_cancelled");
                    return;
                }
                else
                {
                    // Fallback for unexpected dialog closure (e.g. Esc key if not handled)
                    await _errorHandler.HandleErrorAsync(
                        "Login dialog closed unexpectedly. Application closing.",
                        Models.Enums.Enum_ErrorSeverity.Info,
                        showDialog: false
                    );

                    RequestShutdown("shared_terminal_login_unexpected_close");
                    return;
                }
            }

            // 6. Create Session (90%)
            if (authenticatedUser != null)
            {
                MarkStartupSection("Workstation detection");
                UpdateSplash(90, "Creating user session...");
                UpdateSplashStep(0, "Checking your permissions...");

                var sessionProgress = new Progress<Model_SettingsSeedProgress>(report =>
                {
                    UpdateSplashStep(
                        report.PercentComplete,
                        report.Total <= 0
                            ? "Preparing your settings..."
                            : $"Preparing your settings ({report.Completed} of {report.Total})..."
                    );
                });

                var sessionResult =
                    await _userLoginCoordinator.InitializeAuthenticatedSessionAsync(
                        authenticatedUser,
                        workstationConfig,
                        authMethod,
                        sessionProgress
                    );

                ClearSplashStep();
                MarkStartupSection("User session and settings cache");

                if (!sessionResult.Success)
                {
                    await _errorHandler.HandleErrorAsync(
                        sessionResult.ErrorMessage
                            ?? "Unable to initialize the authenticated session.",
                        Models.Enums.Enum_ErrorSeverity.Error,
                        sessionResult.Exception,
                        showDialog: false
                    );

                    RequestShutdown("startup_session_initialization_failed");
                    return;
                }

                // Update MainWindow user display
                if (App.MainWindow is MainWindow mainWin)
                {
                    mainWin.DispatcherQueue.TryEnqueue(() =>
                    {
                        mainWin.UpdateUserDisplay();
                    });
                }

                UpdateSplash(95, "Initializing core settings...");

                UpdateSplash(97, "Verifying application version...");
                await _softwareVersionMonitor.ValidateOnStartupAsync(
                    (_splashScreen?.Content as Microsoft.UI.Xaml.UIElement)?.XamlRoot
                );
                MarkStartupSection("Version check");
                if (ShouldAbortStartup())
                {
                    RequestShutdown(
                        _applicationShutdown.Reason ?? "software_version_mismatch",
                        _applicationShutdown.ExitCode
                    );
                    return;
                }
            }
            else
            {
                // No authenticated user - should not reach here unless cancelled
                await _errorHandler.HandleErrorAsync(
                    "Authentication failed. Application closing.",
                    Models.Enums.Enum_ErrorSeverity.Warning,
                    showDialog: false
                );
                RequestShutdown("startup_authentication_failed");
                return;
            }

            // 7. Finalize (100%) - Show main window, hide splash
            UpdateSplash(100, "Ready!");
            await Task.Delay(500);

            // Show main window and hide splash screen. Activate() first so the window is
            // shown and the first Activated event (which drives the startup navigation)
            // fires; maximize immediately after so the window is never painted at the
            // small restore size. Maximizing before Activate() would show the window
            // early and skip that first activation event.
            App.MainWindow?.Activate();
            App.MainWindow?.Maximize();
            if (_splashScreen != null)
            {
                _splashScreen.IsProgrammaticClose = true;
                _splashScreen.Close();
            }
            _splashScreen = null;
            MarkStartupSection("Main window shown");

            // CSV reset dialog removed - only appears when user explicitly clicks Reset CSV button
        }
        catch (Exception ex)
        {
            await _errorHandler.HandleErrorAsync(
                "Startup failed",
                Models.Enums.Enum_ErrorSeverity.Critical,
                ex
            );
            _sessionManager.StopTimeoutMonitoring();
            await _sessionManager.EndSessionAsync("startup_failure");
            if (_splashScreen != null)
            {
                _splashScreen.IsProgrammaticClose = true;
                _splashScreen.Close();
            }
            _splashScreen = null;
            RequestShutdown("startup_exception", 1);
        }
    }

    private bool ShouldAbortStartup()
    {
        return _applicationShutdown.IsShutdownRequested;
    }

    /// <summary>
    /// How long the startup database check may spend proving the chosen server answers. Short
    /// enough that a dead server is reported quickly, long enough for a slow shop network.
    /// </summary>
    private const int DatabaseCheckTimeoutSeconds = 6;

    /// <summary>
    /// Confirms the database server startup chose actually answers, and refuses to let the
    /// application continue when none of them did.
    /// </summary>
    /// <returns>True when the application may continue starting.</returns>
    /// <remarks>
    /// Configuration already produced the ordered attempt log (the configured server, then the
    /// spare). This opens one real connection against the chosen server, because a reachable port
    /// is not the same thing as a usable database, and writes the outcome to the log either way.
    /// </remarks>
    private async Task<bool> ConfirmDatabaseReachableAsync()
    {
        var configuration = _serviceProvider.GetService<IConfiguration>();
        var selectedServer = configuration?[
            Helper_Database_ServerFallback.SelectedServerConfigurationKey
        ];
        var summary =
            configuration?[Helper_Database_ServerFallback.SummaryConfigurationKey]
            ?? "No database server was checked.";
        var connectionString = configuration?.GetConnectionString("MySql");

        if (string.IsNullOrWhiteSpace(selectedServer))
        {
            await ReportDatabaseFailureAsync(
                "No database server could be reached."
                    + Environment.NewLine
                    + Environment.NewLine
                    + summary
                    + Environment.NewLine
                    + Environment.NewLine
                    + "Check that this PC is on the shop network, or that MySQL is running on "
                    + "this PC. The application cannot start without the database.",
                null
            );
            return false;
        }

        try
        {
            var builder = new MySqlConnectionStringBuilder(connectionString)
            {
                ConnectionTimeout = DatabaseCheckTimeoutSeconds,
                DefaultCommandTimeout = DatabaseCheckTimeoutSeconds,
            };

            await using var connection = new MySqlConnection(builder.ConnectionString);
            await connection.OpenAsync();

            var usedFallback = string.Equals(
                configuration?[Helper_Database_ServerFallback.UsedFallbackConfigurationKey],
                bool.TrueString,
                StringComparison.OrdinalIgnoreCase
            );

            if (usedFallback)
            {
                Serilog.Log.Warning(
                    "The configured MySQL server did not answer, so the application is using "
                        + "{Server}. {Summary}",
                    selectedServer,
                    summary
                );
            }
            else
            {
                Serilog.Log.Information(
                    "MySQL server {Server} answered. {Summary}",
                    selectedServer,
                    summary
                );
            }

            return true;
        }
        catch (Exception exception)
        {
            await ReportDatabaseFailureAsync(
                $"The database server {selectedServer} did not accept a connection."
                    + Environment.NewLine
                    + Environment.NewLine
                    + summary
                    + Environment.NewLine
                    + Environment.NewLine
                    + "The application cannot start without the database.",
                exception
            );
            return false;
        }
    }

    /// <summary>
    /// Records a startup database failure where it cannot be missed: the log, the debug output, and
    /// a dialog on the splash screen when one can be shown.
    /// </summary>
    /// <param name="message">What to show the operator.</param>
    /// <param name="exception">The underlying failure, when there is one.</param>
    private async Task ReportDatabaseFailureAsync(string message, Exception? exception)
    {
        await _errorHandler.HandleErrorAsync(
            message,
            Models.Enums.Enum_ErrorSeverity.Critical,
            exception,
            showDialog: false
        );

        // The static logger is already configured by the time startup runs, so the failure is
        // guaranteed to reach logs/app-*.txt even when the error handler cannot pass it on.
        Serilog.Log.Error(exception, "Startup database check failed: {Message}", message);
        System.Diagnostics.Debug.WriteLine($"[DB] {message}");

        var xamlRoot = (_splashScreen?.Content as Microsoft.UI.Xaml.UIElement)?.XamlRoot;
        if (xamlRoot is not null)
        {
            try
            {
                var dialog = new Microsoft.UI.Xaml.Controls.ContentDialog
                {
                    Title = "Database not reachable",
                    Content = message,
                    CloseButtonText = "Close",
                    DefaultButton = Microsoft.UI.Xaml.Controls.ContentDialogButton.Close,
                    XamlRoot = xamlRoot,
                };

                Helper_UI_ContentDialogTheme.ApplyTheme(dialog, xamlRoot);
                await dialog.ShowAsync();
            }
            catch (Exception dialogException)
            {
                // The log entry above is the durable record; a dialog that cannot open must not
                // turn a clear failure into an unclear one.
                System.Diagnostics.Debug.WriteLine(
                    $"[DB] The failure dialog could not be shown: {dialogException.Message}"
                );
            }
        }

        _sessionManager.StopTimeoutMonitoring();
        RequestShutdown("database_unreachable", 1);
    }

    private void RequestShutdown(string reason, int exitCode = 0)
    {
        _applicationShutdown.RequestShutdown(reason, exitCode);

        if (_splashScreen != null)
        {
            _splashScreen.IsProgrammaticClose = true;
            _splashScreen.Close();
            _splashScreen = null;
        }

        App.MainWindow?.Close();
    }

    private void UpdateSplash(double percentage, string message)
    {
        // A new section means the previous section's step bar is finished with.
        _splashScreen?.ViewModel.ClearStepProgress();
        _splashScreen?.ViewModel.UpdateProgress(percentage, message);
    }

    private void UpdateSplashStep(double percentage, string message)
    {
        _splashScreen?.ViewModel.UpdateStepProgress(percentage, message);
    }

    private void ClearSplashStep()
    {
        _splashScreen?.ViewModel.ClearStepProgress();
    }

    private void SetSplashIndeterminate(string message)
    {
        _splashScreen?.ViewModel.SetIndeterminate(message);
    }

    private static void ApplySafeUserDefaults(Model_User? user)
    {
        if (user == null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(user.DefaultReceivingMode) is false)
        {
            user.DefaultReceivingMode = user.DefaultReceivingMode.Trim().ToLowerInvariant();
        }

        if (string.IsNullOrWhiteSpace(user.DefaultDunnageMode) is false)
        {
            user.DefaultDunnageMode = user.DefaultDunnageMode.Trim().ToLowerInvariant();
        }
    }

    /// <summary>
    /// Assigns the default "User" role to a user if they don't have any roles assigned.
    /// This provides backwards compatibility for users created before the role system was implemented.
    /// </summary>
    /// <param name="employeeNumber">The employee number of the user</param>
    private async Task AssignDefaultRoleIfMissingAsync(int employeeNumber)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine(
                $"[RoleAssignment] Starting role assignment check for employee: {employeeNumber}"
            );

            // Check if user already has roles assigned
            var userRolesResult = await _userRolesDao.GetByUserAsync(employeeNumber);
            System.Diagnostics.Debug.WriteLine(
                $"[RoleAssignment] GetByUserAsync result: Success={userRolesResult.Success}, Count={userRolesResult.Data?.Count ?? 0}"
            );

            if (userRolesResult.Success && userRolesResult.Data?.Count > 0)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"[RoleAssignment] User already has {userRolesResult.Data.Count} role(s), skipping assignment"
                );
                return;
            }

            // Get the "User" role
            System.Diagnostics.Debug.WriteLine($"[RoleAssignment] Looking up 'User' role");
            var roleResult = await _rolesDao.GetByNameAsync("User");
            System.Diagnostics.Debug.WriteLine(
                $"[RoleAssignment] GetByNameAsync result: Success={roleResult.Success}, RoleId={roleResult.Data?.Id ?? 0}, RoleName={roleResult.Data?.RoleName ?? "null"}"
            );

            if (!roleResult.Success || roleResult.Data == null)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"[RoleAssignment] 'User' role not found: {roleResult.ErrorMessage}"
                );
                return;
            }

            // Assign the role to the user
            System.Diagnostics.Debug.WriteLine(
                $"[RoleAssignment] Assigning role {roleResult.Data.Id} ({roleResult.Data.RoleName}) to employee {employeeNumber}"
            );
            var assignResult = await _userRolesDao.AssignRoleAsync(
                employeeNumber,
                roleResult.Data.Id
            );
            System.Diagnostics.Debug.WriteLine(
                $"[RoleAssignment] AssignRoleAsync result: Success={assignResult.Success}, ErrorMessage={assignResult.ErrorMessage ?? "null"}"
            );

            if (assignResult.Success)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"[RoleAssignment] ✓ Successfully assigned '{roleResult.Data.RoleName}' role to employee {employeeNumber}"
                );
            }
            else
            {
                System.Diagnostics.Debug.WriteLine(
                    $"[RoleAssignment] ✗ Failed to assign role: {assignResult.ErrorMessage}"
                );
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(
                $"[RoleAssignment] Exception during role assignment: {ex.Message}"
            );
            System.Diagnostics.Debug.WriteLine($"[RoleAssignment] StackTrace: {ex.StackTrace}");
            // Log but don't fail startup if role assignment fails
            // This is a non-critical operation
        }
    }
}
