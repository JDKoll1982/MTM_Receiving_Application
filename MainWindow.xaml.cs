using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Material.Icons;
using Material.Icons.WinUI3;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI;
using Microsoft.UI.Input;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Contracts.ViewModels;
using MTM_Receiving_Application.Module_Core.Dialogs;
using MTM_Receiving_Application.Module_Core.Helpers.UI;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;
using MTM_Receiving_Application.Module_Dunnage.Contracts;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Scanner.Contracts;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;
using MTM_Receiving_Application.Module_Settings.Core.Models;
using MTM_Receiving_Application.Module_Settings.Core.Services;
using MTM_Receiving_Application.Module_Settings.Core.Views;
using MTM_Receiving_Application.Module_Shared.Services;
using MTM_Receiving_Application.Module_Shared.ViewModels;
using MTM_WinUI3_Library.Workflow_Screenshots.Core.Models;
using MTM_WinUI3_Library.Workflow_Screenshots.Services;
using Windows.Graphics;
using StepBarItem = DevWinUI.StepBarItem;

namespace MTM_Receiving_Application;
/// <summary>
/// An empty window that can be used on its own or navigated to within a Frame.
/// </summary>
public sealed partial class MainWindow : Window, ISettingsNavigationHost
{
    public ViewModel_Shared_MainWindow ViewModel { get; }

    /// <summary>
    /// Gets the projection the shared shell action bar binds to.
    /// </summary>
    public ViewModel_Shared_ShellActionBar ShellActionBar { get; }

    /// <summary>
    /// Gets the shell's cached-data notice view model.
    /// </summary>
    public ViewModel_Shared_InforVisualCacheNotice CacheNoticeViewModel { get; }

    /// <summary>
    /// Gets the shell's version status view model.
    /// </summary>
    public ViewModel_Shared_VersionStatus VersionStatusViewModel { get; }

    private readonly IService_UserSessionManager _sessionManager;
    private readonly IService_LoggingUtility _logger;
    private readonly IServiceProvider _serviceProvider;
    private readonly IService_LabelViewLauncher _labelViewLauncher;
    private readonly IService_SettingsUserLabelButtons _labelButtonSettings;
    private readonly IService_ErrorHandler _errorHandler;
    private readonly Module_Shared.Contracts.IService_SharedPrintSetupReadiness _printSetupReadiness;
    private readonly IService_HeaderBackNavigation _headerBackNavigation;
    private readonly IService_WorkflowScreenshotService? _workflowScreenshotService;
    private const int LabelButtonsPerRow = 4;
    private readonly List<Model_MainWindowLabelButton> _allLabelButtons = new();
    private readonly List<Model_MainWindowLabelButton> _configuredLabelButtons = new();
    private readonly List<object> _applicationMenuItems = new();
    private readonly List<object> _applicationFooterItems = new();
    private readonly List<object> _settingsMenuItems = new();
    private bool _hasNavigatedOnStartup = false;
    private bool _hasCheckedPrinterSetup;
    private bool _isWindowActive = true;
    private bool _isUpdatingNavSelection;
    private bool _isSettingsMode;
    private bool _isScannerAccessAllowed;
    private bool _isScannerHotkeyRegistered;
    private bool _hasAttemptedScannerHotkeyRegistration;
    private bool _hasRefreshedScannerAccess;
    private int _labelButtonsPageIndex;
    private int _labelButtonRowCount = 1;
    private System.ComponentModel.INotifyPropertyChanged? _currentWorkflowViewModel;
    private System.ComponentModel.PropertyChangedEventHandler? _currentPropertyChangedHandler;
    private IViewModel_HeaderStepBarProvider? _currentStepBarProvider;
    private System.ComponentModel.PropertyChangedEventHandler? _currentStepBarPropertyChangedHandler;

    // Bumped whenever the step bar is cleared or re-bound. UpdateHeaderStepBar hops to the
    // dispatcher, so a queued update from the page we just left could otherwise re-show its
    // steps on the new page (the Receiving walk leaking onto Scanner).
    private int _headerStepBarGeneration;
    private string? _settingsReturnRouteTag;
    private Type? _currentSettingsPageType;

    /// <summary>
    /// Gets the full-window overlay host that modal surfaces, such as the image lightbox,
    /// mount themselves into so they cover the whole window.
    /// </summary>
    public ContentControl ModalOverlayHost => ModalOverlayHostControl;

    /// <summary>
    /// Gets the main content frame for navigation
    /// </summary>
    public Frame GetContentFrame() => ContentFrame;

    public void SetContentPage(Page page, string? fallbackTitle = null)
    {
        ArgumentNullException.ThrowIfNull(page);

        ContentFrame.Content = page;
        SyncPageHeader(page, fallbackTitle ?? GetFallbackTitle(page.GetType()));
    }

    public MainWindow(
        ViewModel_Shared_MainWindow viewModel,
        ViewModel_Shared_ShellActionBar shellActionBar,
        IService_UserSessionManager sessionManager,
        IService_LoggingUtility logger,
        IServiceProvider serviceProvider,
        IService_LabelViewLauncher labelViewLauncher,
        IService_SettingsUserLabelButtons labelButtonSettings,
        IService_HeaderBackNavigation headerBackNavigation,
        IService_ErrorHandler errorHandler,
        Module_Shared.Contracts.IService_SharedPrintSetupReadiness printSetupReadiness,
        ViewModel_Shared_InforVisualCacheNotice cacheNoticeViewModel,
        ViewModel_Shared_VersionStatus versionStatusViewModel,
        IService_WorkflowScreenshotService? workflowScreenshotService = null
    )
    {
        InitializeComponent();
        ViewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        ShellActionBar =
            shellActionBar ?? throw new ArgumentNullException(nameof(shellActionBar));
        CacheNoticeViewModel =
            cacheNoticeViewModel ?? throw new ArgumentNullException(nameof(cacheNoticeViewModel));
        CacheNoticeViewModel.Attach();
        VersionStatusViewModel =
            versionStatusViewModel
            ?? throw new ArgumentNullException(nameof(versionStatusViewModel));
        VersionStatusViewModel.Attach();
        Closed += (_, _) =>
        {
            CacheNoticeViewModel.Detach();
            VersionStatusViewModel.Detach();
        };
        _sessionManager = sessionManager ?? throw new ArgumentNullException(nameof(sessionManager));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        _labelViewLauncher = labelViewLauncher ?? throw new ArgumentNullException(nameof(labelViewLauncher));
        _labelButtonSettings = labelButtonSettings ?? throw new ArgumentNullException(nameof(labelButtonSettings));
        _headerBackNavigation = headerBackNavigation ?? throw new ArgumentNullException(nameof(headerBackNavigation));
        _errorHandler = errorHandler ?? throw new ArgumentNullException(nameof(errorHandler));
        _printSetupReadiness =
            printSetupReadiness ?? throw new ArgumentNullException(nameof(printSetupReadiness));
        _workflowScreenshotService = workflowScreenshotService;
        Infrastructure.Logging.ScreenshotActivitySink.Attach(_workflowScreenshotService);

        if (_workflowScreenshotService is not null)
        {
            WorkflowScreenshotButton.Service = _workflowScreenshotService;
            _workflowScreenshotService.Attach(this);
        }

        if (ViewModel.NotificationService is not null)
        {
            ViewModel.NotificationService.PropertyChanged += NotificationService_PropertyChanged;
        }

        _headerBackNavigation.PropertyChanged += HeaderBackNavigation_PropertyChanged;

        if (NavView is not null)
        {
            _applicationMenuItems.AddRange(NavView.MenuItems.Cast<object>());
            _applicationFooterItems.AddRange(NavView.FooterMenuItems.Cast<object>());
            InitializeNavigationButtons();
        }

        _settingsMenuItems.AddRange(CreateSettingsNavigationItems());
        PopulateTitleBarSearchResults(string.Empty);

        // Configure Frame to use DI for view activation
        if (ContentFrame is not null)
        {
            ContentFrame.NavigationFailed += ContentFrame_NavigationFailed;
        }

        try
        {
            // Set initial window size (1450x900 to accommodate wide data grids and toolbars)
            AppWindow.Resize(this.GetScaledWindowSize(1450, 900));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                $"Unable to resize main window during startup: {ex.Message}",
                nameof(MainWindow)
            );
        }

        try
        {
            // Center window on screen
            CenterWindow();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                $"Unable to center main window during startup: {ex.Message}",
                nameof(MainWindow)
            );
        }

        // NOTE: do not maximize here. Maximizing a WinUI window that has not been
        // activated yet makes the OS show it immediately, which paints the window with
        // the default theme before the saved theme is applied and consumes the first
        // Activated event that drives the startup navigation. The window is maximized
        // by the startup lifecycle right after Activate() instead.

        try
        {
            // Apply the shared window icon before custom title bar setup so later title bar
            // initialization cannot replace the icon the taskbar reads for this window.
            this.ApplySharedIcon(_logger);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                $"Unable to apply shared window icon during startup: {ex.Message}",
                nameof(MainWindow)
            );
        }

        try
        {
            // Configure custom title bar
            ConfigureTitleBar();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                $"Unable to configure title bar during startup: {ex.Message}",
                nameof(MainWindow)
            );
        }

        // Set user display from current session
        if (_sessionManager.CurrentSession?.User != null)
        {
            var user = _sessionManager.CurrentSession.User;
            if (UserDisplayTextBlock is not null)
            {
                UserDisplayTextBlock.Text = user.DisplayName;
            }

            if (UserPicture is not null)
            {
                UserPicture.DisplayName = user.DisplayName;
            }
        }

        // Wire up activity tracking
        if (Content is UIElement rootElement)
        {
            rootElement.PointerMoved += (s, e) => _sessionManager.UpdateLastActivity();
            rootElement.KeyDown += (s, e) => _sessionManager.UpdateLastActivity();
        }

        // Subscribe to theme changes to update the title bar colors and the
        // theme-aware module accent borders in the header.
        if (Content is FrameworkElement contentElement)
        {
            contentElement.ActualThemeChanged += (s, e) =>
            {
                UpdateTitleBarColors();
                UpdateTitleBarTextColor(_isWindowActive);
                ApplyHeaderAccent(ContentFrame?.Content?.GetType());
            };
        }

        this.Activated += MainWindow_Activated;

        // Subscribe to navigation events once
        if (ContentFrame is not null)
        {
            ContentFrame.Navigated += ContentFrame_Navigated;
        }

        // Wire up title bar events
        if (AppTitleBar is not null)
        {
            AppTitleBar.Loaded += AppTitleBar_Loaded;
            AppTitleBar.SizeChanged += AppTitleBar_SizeChanged;
        }

        if (NavView is not null)
        {
            ApplyNavigationMode(isSettingsMode: false);
        }

        _ = ApplyScannerAccessAsync();

        UpdateHeaderBackButton();
        UpdateStatusInfoBarActionButton();

        _ = LoadConfiguredLabelButtonsAsync();
    }

    private void HeaderBackNavigation_PropertyChanged(
        object? sender,
        PropertyChangedEventArgs e
    )
    {
        if (
            e.PropertyName
            is nameof(IService_HeaderBackNavigation.IsBackButtonVisible)
                or nameof(IService_HeaderBackNavigation.BackButtonToolTip)
        )
        {
            UpdateHeaderBackButton();
        }
    }

    /// <summary>
    /// Runs a mode button: a plain click enters that mode, and Ctrl+click remembers it as the
    /// signed-in user's default without changing the page. The projection finds the chip by the
    /// mode it carries, so this window keeps no list of a module's modes.
    /// </summary>
    private void ShellModeButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string mode })
        {
            return;
        }

        if (IsControlKeyDown())
        {
            ShellActionBar.RememberModeAsDefault(mode);
            return;
        }

        ShellActionBar.EnterMode(mode);
    }

    private static bool IsControlKeyDown() => IsKeyDown(Windows.System.VirtualKey.Control);

    private static bool IsShiftKeyDown() => IsKeyDown(Windows.System.VirtualKey.Shift);

    private static bool IsKeyDown(Windows.System.VirtualKey key)
    {
        var state = InputKeyboardSource.GetKeyStateForCurrentThread(key);

        return (state & Windows.UI.Core.CoreVirtualKeyStates.Down)
            == Windows.UI.Core.CoreVirtualKeyStates.Down;
    }

    /// <summary>
    /// Runs Clear Label Data: a plain click clears the signed-in user's own rows, and Shift+click
    /// clears every row, matching the in-page button the strip replaced.
    /// </summary>
    private void ShellClearLabelDataButton_Click(object sender, RoutedEventArgs e)
    {
        var slot = ShellActionBar.ClearLabelData;
        var command = IsShiftKeyDown() ? slot.ShiftCommand ?? slot.Command : slot.Command;

        if (command?.CanExecute(null) == true)
        {
            command.Execute(null);
        }
    }

    private void UpdateHeaderBackButton()
    {
        if (HeaderBackButton is null)
        {
            return;
        }

        // Back is offered by the shared action strip only. The header slot stays wired so
        // re-enabling it later is a visibility change rather than new plumbing.
        HeaderBackButton.Visibility = Visibility.Collapsed;
        TooltipBehavior.SetFallbackText(HeaderBackButton, _headerBackNavigation.BackButtonToolTip);
    }

    private async void HeaderBackButton_Click(object sender, RoutedEventArgs e)
    {
        await _headerBackNavigation.ExecuteBackActionAsync();
    }

    private void NotificationService_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (
            e.PropertyName
            is nameof(IService_Notification.StatusActionLabel)
                or nameof(IService_Notification.IsStatusActionVisible)
        )
        {
            UpdateStatusInfoBarActionButton();
        }
    }

    private void UpdateStatusInfoBarActionButton()
    {
        if (StatusInfoBarActionButton is null)
        {
            return;
        }

        StatusInfoBarActionButton.Content = ViewModel.NotificationService.StatusActionLabel;
        StatusInfoBarActionButton.Visibility = ViewModel
            .NotificationService
            .IsStatusActionVisible
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    /// <summary>
    /// Applies the plant-wide Scanner access policy to the navigation entry and the global
    /// send hotkey. The allow-list is a shared, system-scoped setting, so the result is
    /// cached briefly and re-evaluated when the user actually tries to open Scanner.
    /// </summary>
    private async Task ApplyScannerAccessAsync()
    {
        try
        {
            var accessPolicy = _serviceProvider.GetService<IService_ScannerAccessPolicy>();
            if (accessPolicy is null)
            {
                return;
            }

            _isScannerAccessAllowed = await accessPolicy.IsUserAllowedAsync(
                _sessionManager.CurrentSession?.User,
                Environment.UserName
            );

            var scannerItem = FindNavigationItemByTag("ScannerMainPage");
            if (scannerItem is not null)
            {
                scannerItem.Visibility = _isScannerAccessAllowed
                    ? Visibility.Visible
                    : Visibility.Collapsed;
                scannerItem.IsEnabled = _isScannerAccessAllowed;
            }

            ApplyScannerHotkey(_isScannerAccessAllowed);
            PopulateTitleBarSearchResults(TitleBarSearchBox?.QueryText);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                $"Unable to apply Scanner access policy: {ex.Message}",
                nameof(MainWindow)
            );
        }
    }

    private void NotifyScannerAccessDenied()
    {
        ViewModel.NotificationService.ShowStatus(
            "Transaction Assistant is not enabled for your user name. Ask an admin or developer to add you in Core Settings ▸ Transaction Assistant Access.",
            global::MTM_Receiving_Application.Module_Core.Models.Enums.InfoBarSeverity.Warning
        );
    }

    /// <summary>
    /// Re-checks Scanner access with a fresh read of the plant-wide allow-list. Used when a
    /// user actually tries to open Scanner so a just-saved change takes effect immediately.
    /// </summary>
    private async Task<bool> RefreshScannerAccessAsync()
    {
        _serviceProvider.GetService<IService_ScannerAccessPolicy>()?.InvalidateCache();
        await ApplyScannerAccessAsync();
        return _isScannerAccessAllowed;
    }

    /// <summary>
    /// Registers the global scanner send hotkey (Ctrl+Alt+M) against the main window and
    /// unregisters it when the window closes. The shortcut is only registered for users who
    /// may use Scanner so the chord stays free for everyone else.
    /// </summary>
    private void ApplyScannerHotkey(bool isAllowed)
    {
        try
        {
            if (!isAllowed)
            {
                if (_isScannerHotkeyRegistered)
                {
                    _serviceProvider.GetService<IService_ScannerHotkey>()?.Unregister();
                    _isScannerHotkeyRegistered = false;
                }

                return;
            }

            if (_hasAttemptedScannerHotkeyRegistration)
            {
                return;
            }

            _hasAttemptedScannerHotkeyRegistration = true;

            var hotkey = _serviceProvider.GetService<IService_ScannerHotkey>();
            if (hotkey is null)
            {
                return;
            }

            var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
            if (!hotkey.TryRegister(hwnd, "Ctrl+Alt+M"))
            {
                _logger.LogWarning(
                    "Unable to register global scanner hotkeys. Another application may already own the chord.",
                    nameof(MainWindow)
                );
                return;
            }

            _isScannerHotkeyRegistered = true;
            Closed += (_, _) => hotkey.Unregister();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                $"Unable to initialize scanner hotkeys: {ex.Message}",
                nameof(MainWindow)
            );
        }
    }

    private void MainWindow_Activated(object sender, WindowActivatedEventArgs args)
    {
        // Update the app title color based on activation state using the
        // standard theme-aware text brushes so it stays readable in both
        // light and dark mode. Re-resolved on theme changes so a live
        // light/dark toggle updates the title immediately.
        _isWindowActive = args.WindowActivationState != WindowActivationState.Deactivated;
        UpdateTitleBarTextColor(_isWindowActive);

        if (args.WindowActivationState != WindowActivationState.Deactivated)
        {
            _sessionManager.UpdateLastActivity();
            _ = LoadConfiguredLabelButtonsAsync();

            // The window can be laid out before the user session exists, so re-evaluate the
            // plant-wide Scanner access policy once the app is actually in front of a user.
            if (!_hasRefreshedScannerAccess)
            {
                _hasRefreshedScannerAccess = true;
                _ = ApplyScannerAccessAsync();
            }

            // Navigate to Receiving workflow on first activation
            if (!_hasNavigatedOnStartup)
            {
                _hasNavigatedOnStartup = true;
                // The startup route does not pass through the nav-click path, so paint its button as
                // selected here or the pane opens with no highlighted entry.
                SetNavigationSelectionByTag("ReceivingWorkflowView");
                // Title will be set by ContentFrame_Navigated
                NavigateWithDI(typeof(Module_Receiving.Views.View_Receiving_Workflow));
                NotifyWorkflowPageNavigation("ReceivingWorkflowView");

                // A print type with no printer saved fails at the first print, so the operator is told once,
                // at startup, and taken straight to the page that fixes it (FR-006, FR-041).
                _ = PromptForPrinterSetupAsync();
            }
        }
    }

    /// <summary>
    /// Handle pane toggle button click
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void PaneToggleButton_Click(object sender, RoutedEventArgs e)
    {
        NavView.IsPaneOpen = !NavView.IsPaneOpen;
        UpdateNavigationButtonVisuals();
    }

    private async void StatusInfoBarActionButton_Click(object sender, RoutedEventArgs e)
    {
        await ViewModel.NotificationService.ExecuteStatusActionAsync();
    }

    private static readonly Dictionary<
        string,
        (Type PageType, string NamespacePrefix)
    > s_settingsRoutes = new()
    {
        ["CoreSettingsHub"] = (
            typeof(View_Settings_CoreNavigationHub),
            "MTM_Receiving_Application.Module_Settings.Core.Views"
        ),
        ["ReceivingSettingsHub"] = (
            typeof(Module_Settings.Receiving.Views.View_Settings_Receiving_CategoryHub),
            "MTM_Receiving_Application.Module_Settings.Receiving.Views"
        ),
        ["DunnageSettingsHub"] = (
            typeof(Module_Settings.Dunnage.Views.View_Settings_Dunnage_CategoryHub),
            "MTM_Receiving_Application.Module_Settings.Dunnage.Views"
        ),
        ["ReportingSettingsHub"] = (
            typeof(Module_Settings.Reporting.Views.View_Settings_Reporting_NavigationHub),
            "MTM_Receiving_Application.Module_Settings.Reporting.Views"
        ),
        ["VolvoSettingsHub"] = (
            typeof(Module_Settings.Volvo.Views.View_Settings_Volvo_NavigationHub),
            "MTM_Receiving_Application.Module_Settings.Volvo.Views"
        ),
    };

    private async Task OpenLabelAsync(Model_MainWindowLabelButton button)
    {
        var executablePath = await _labelViewLauncher.ResolveExecutablePathAsync();
        if (string.IsNullOrWhiteSpace(executablePath))
        {
            await RedirectToLabelSettingsPageAsync(
                typeof(View_Settings_LabelViewExecutable),
                "LabelView is not configured. Opening LabelView settings."
            );
            return;
        }

        if (!_labelViewLauncher.IsLabelFilePathValid(button.LabelPath))
        {
            await RedirectToLabelSettingsPageAsync(
                typeof(View_Settings_LabelViewExecutable),
                $"{button.Label} path is missing or invalid. Opening LabelView settings."
            );
            return;
        }

        var launchResult = await _labelViewLauncher.LaunchLabelAsync(button.LabelPath);
        if (!launchResult.IsSuccess)
        {
            await _errorHandler.HandleDaoErrorAsync(launchResult, nameof(OpenLabelAsync));
            return;
        }

        ViewModel.NotificationService.ShowStatus(
            $"{button.Label} opened in LabelView.",
            Module_Core.Models.Enums.InfoBarSeverity.Success
        );
    }

    private async Task LoadConfiguredLabelButtonsAsync()
    {
        _labelButtonRowCount = await _labelButtonSettings.GetButtonRowCountAsync();

        var buttons = await _labelButtonSettings.GetButtonsAsync();
        _allLabelButtons.Clear();
        _allLabelButtons.AddRange(buttons.OrderBy(button => button.SortOrder));

        _configuredLabelButtons.Clear();
        _configuredLabelButtons.AddRange(
            buttons
                .Where(button => button.IsEnabled)
                .OrderBy(button => button.SortOrder)
        );

        ClampLabelButtonsPageIndex();
        RenderConfiguredLabelButtons();
    }

    private void RenderConfiguredLabelButtons()
    {
        PrimaryLabelButtonsPanel.Children.Clear();

        var buttons = GetLabelButtonsForCurrentPage();
        for (var rowStart = 0; rowStart < buttons.Count; rowStart += LabelButtonsPerRow)
        {
            var row = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                Spacing = PrimaryLabelButtonsPanel.Spacing,
            };

            foreach (var button in buttons.Skip(rowStart).Take(LabelButtonsPerRow))
            {
                row.Children.Add(CreateLabelButton(button));
            }

            PrimaryLabelButtonsPanel.Children.Add(row);
        }

        UpdateLabelButtonsPagingState();
    }

    private int LabelButtonsPerPage => LabelButtonsPerRow * _labelButtonRowCount;

    private IReadOnlyList<Model_MainWindowLabelButton> GetLabelButtonsForCurrentPage()
    {
        if (_configuredLabelButtons.Count == 0)
        {
            return Array.Empty<Model_MainWindowLabelButton>();
        }

        var pageCount = GetLabelButtonsPageCount();
        if (_labelButtonsPageIndex >= pageCount)
        {
            _labelButtonsPageIndex = pageCount - 1;
        }

        return _configuredLabelButtons
            .Skip(_labelButtonsPageIndex * LabelButtonsPerPage)
            .Take(LabelButtonsPerPage)
            .ToList();
    }

    private int GetLabelButtonsPageCount()
    {
        if (_configuredLabelButtons.Count == 0)
        {
            return 1;
        }

        return (_configuredLabelButtons.Count + LabelButtonsPerPage - 1) / LabelButtonsPerPage;
    }

    private void ClampLabelButtonsPageIndex()
    {
        var maxPageIndex = Math.Max(0, GetLabelButtonsPageCount() - 1);
        _labelButtonsPageIndex = Math.Clamp(_labelButtonsPageIndex, 0, maxPageIndex);
    }

    private void UpdateLabelButtonsPagingState()
    {
        var hasPaging = _configuredLabelButtons.Count > LabelButtonsPerPage;
        var contentRoot = GetContentRoot();

        if (contentRoot?.FindName("PrimaryLabelButtonsPagingPanel") is FrameworkElement pagingPanel)
        {
            pagingPanel.Visibility = hasPaging ? Visibility.Visible : Visibility.Collapsed;
        }

        if (contentRoot?.FindName("PrimaryLabelButtonsUpButton") is Button upButton)
        {
            upButton.IsEnabled = hasPaging && _labelButtonsPageIndex > 0;
        }

        if (contentRoot?.FindName("PrimaryLabelButtonsDownButton") is Button downButton)
        {
            downButton.IsEnabled = hasPaging && _labelButtonsPageIndex < GetLabelButtonsPageCount() - 1;
        }

        if (contentRoot?.FindName("PrimaryLabelButtonsPageIndicator") is TextBlock pageIndicator)
        {
            pageIndicator.Text = (_labelButtonsPageIndex + 1).ToString();
        }
    }

    private void MoveLabelButtonsPage(int delta)
    {
        if (_configuredLabelButtons.Count <= LabelButtonsPerPage)
        {
            return;
        }

        var nextPage = _labelButtonsPageIndex + delta;
        var maxPageIndex = Math.Max(0, GetLabelButtonsPageCount() - 1);
        _labelButtonsPageIndex = Math.Clamp(nextPage, 0, maxPageIndex);
        RenderConfiguredLabelButtons();
    }

    private Button CreateLabelButton(Model_MainWindowLabelButton configuredButton)
    {
        var contentGrid = new Grid
        {
            Width = 35,
            Height = 35,
        };

        contentGrid.Children.Add(
            new Border
            {
                Background = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 248, 250, 251)),
                BorderBrush = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 55, 65, 81)),
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(3),
            }
        );

        contentGrid.Children.Add(
            new MaterialIcon
            {
                Width = 22,
                Height = 22,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Kind = ParseIconKind(configuredButton.IconKey),
                Foreground = ResolveAccentBrush(configuredButton),
            }
        );

        var button = new Button
        {
            Content = contentGrid,
        };

        TooltipBehavior.SetFallbackText(button, $"Open {configuredButton.Label}");
        button.Click += async (_, _) => await OpenLabelAsync(configuredButton);
        button.ContextFlyout = BuildLabelButtonContextFlyout(configuredButton);

        return button;
    }

    private MenuFlyout BuildLabelButtonContextFlyout(Model_MainWindowLabelButton configuredButton)
    {
        var flyout = new MenuFlyout();

        var editItem = new MenuFlyoutItem { Text = "Edit" };
        editItem.Click += async (_, _) =>
            await RedirectToLabelSettingsPageAsync(
                typeof(View_Settings_LabelViewExecutable),
                "Opening LabelView settings."
            );

        var duplicateItem = new MenuFlyoutItem { Text = "Duplicate" };
        duplicateItem.Click += async (_, _) =>
        {
            if (_configuredLabelButtons.Count >= 10)
            {
                ViewModel.NotificationService.ShowStatus(
                    "You can configure up to 10 label buttons.",
                    Module_Core.Models.Enums.InfoBarSeverity.Warning
                );
                return;
            }

            var updated = _allLabelButtons.ToList();
            var index = updated.FindIndex(button => button.Id == configuredButton.Id);
            if (index < 0)
            {
                index = updated.Count - 1;
            }

            updated.Insert(
                index + 1,
                new Model_MainWindowLabelButton
                {
                    Id = Guid.NewGuid().ToString("N"),
                    Label = $"{configuredButton.Label} Copy",
                    LabelPath = configuredButton.LabelPath,
                    IconKey = configuredButton.IconKey,
                    Accent = configuredButton.Accent,
                    IsEnabled = true,
                    SortOrder = configuredButton.SortOrder + 1,
                }
            );

            NormalizeSortOrder(updated);
            var saveResult = await _labelButtonSettings.SaveButtonsAsync(updated);
            if (!saveResult.IsSuccess)
            {
                await _errorHandler.HandleDaoErrorAsync(saveResult, nameof(BuildLabelButtonContextFlyout));
                return;
            }

            await LoadConfiguredLabelButtonsAsync();
        };

        var deleteItem = new MenuFlyoutItem { Text = "Delete" };
        deleteItem.Click += async (_, _) =>
        {
            var updated = _allLabelButtons
                .Where(button => button.Id != configuredButton.Id)
                .ToList();

            NormalizeSortOrder(updated);
            var saveResult = await _labelButtonSettings.SaveButtonsAsync(updated);
            if (!saveResult.IsSuccess)
            {
                await _errorHandler.HandleDaoErrorAsync(saveResult, nameof(BuildLabelButtonContextFlyout));
                return;
            }

            await LoadConfiguredLabelButtonsAsync();
        };

        flyout.Items.Add(editItem);
        flyout.Items.Add(duplicateItem);

        if (!Service_SettingsUserLabelButtons.IsRequiredButton(configuredButton))
        {
            flyout.Items.Add(deleteItem);
        }

        return flyout;
    }

    private static void NormalizeSortOrder(List<Model_MainWindowLabelButton> buttons)
    {
        for (var index = 0; index < buttons.Count; index++)
        {
            buttons[index].SortOrder = index;
        }
    }

    private void PrimaryLabelButtonsPageUpButton_Click(object sender, RoutedEventArgs e)
    {
        MoveLabelButtonsPage(-1);
    }

    private void PrimaryLabelButtonsPageDownButton_Click(object sender, RoutedEventArgs e)
    {
        MoveLabelButtonsPage(1);
    }

    private static MaterialIconKind ParseIconKind(string iconKey)
    {
        return Enum.TryParse<MaterialIconKind>(iconKey, true, out var iconKind)
            ? iconKind
            : MaterialIconKind.PackageVariantClosed;
    }

    private static Brush ResolveAccentBrush(Model_MainWindowLabelButton button)
    {
        return button.Accent switch
        {
            Module_Settings.Core.Enums.Enum_MainWindowLabelButtonAccent.Green =>
                new SolidColorBrush(Windows.UI.Color.FromArgb(255, 22, 101, 52)),
            Module_Settings.Core.Enums.Enum_MainWindowLabelButtonAccent.Red =>
                new SolidColorBrush(Windows.UI.Color.FromArgb(255, 185, 28, 28)),
            Module_Settings.Core.Enums.Enum_MainWindowLabelButtonAccent.Blue =>
                new SolidColorBrush(Windows.UI.Color.FromArgb(255, 30, 64, 175)),
            Module_Settings.Core.Enums.Enum_MainWindowLabelButtonAccent.Black =>
                new SolidColorBrush(Windows.UI.Color.FromArgb(255, 17, 24, 39)),
            _ => new SolidColorBrush(Windows.UI.Color.FromArgb(255, 55, 65, 81)),
        };
    }

    private async Task RedirectToLabelSettingsPageAsync(Type pageType, string statusMessage)
    {
        var navigationSucceeded = await NavigateToSettingsPageAsync(pageType);
        if (navigationSucceeded)
        {
            ViewModel.NotificationService.ShowStatus(
                statusMessage,
                Module_Core.Models.Enums.InfoBarSeverity.Warning
            );
            return;
        }

        await _errorHandler.HandleErrorAsync(
            "Unable to open the required settings page.",
            Enum_ErrorSeverity.Warning
        );
    }

    private async void NavView_Loaded(object sender, RoutedEventArgs e)
    {
        UpdateSettingsToggleText();
        UpdateSettingsBackButtonState();
        UpdateNavigationButtonVisuals();
        await PreloadNavigationArtworkAsync();
    }

    private void NavView_BackRequested(
        NavigationView sender,
        NavigationViewBackRequestedEventArgs args
    )
    {
        if (!_isSettingsMode)
        {
            return;
        }

        NavigateToSettingsTag(GetCurrentSettingsTag());
    }

    private string? GetCurrentRouteTag()
    {
        var currentPageType = ContentFrame.Content?.GetType();
        if (currentPageType is null)
        {
            return null;
        }

        return s_navRoutes.FirstOrDefault(route => route.Value.PageType == currentPageType).Key;
    }

    private string GetCurrentSettingsTag()
    {
        if (NavView.SelectedItem is NavigationViewItem item && item.Tag is string selectedTag)
        {
            return selectedTag;
        }

        if (_currentSettingsPageType != null)
        {
            return View_Settings_CoreWindow.GetSettingsTagForPageType(_currentSettingsPageType)
                ?? "CoreSettingsHub";
        }

        return "CoreSettingsHub";
    }

    private void SetNavigationSelectionByTag(string? routeTag)
    {
        try
        {
            _isUpdatingNavSelection = true;
            NavView.SelectedItem = FindNavigationItemByTag(routeTag);
        }
        finally
        {
            _isUpdatingNavSelection = false;
        }
    }

    private NavigationViewItem? FindNavigationItemByTag(string? routeTag)
    {
        return GetNavigationItems()
            .FirstOrDefault(item =>
                string.Equals(item.Tag?.ToString(), routeTag, StringComparison.Ordinal)
            );
    }

    private IEnumerable<NavigationViewItem> GetNavigationItems()
    {
        foreach (var menuItem in NavView.MenuItems.OfType<NavigationViewItem>())
        {
            yield return menuItem;
        }

        foreach (var footerItem in NavView.FooterMenuItems.OfType<NavigationViewItem>())
        {
            yield return footerItem;
        }
    }

    private async Task<bool> ClearModuleDraftStateBeforeNavigationAsync(
        Type destinationPageType,
        string destinationTitle
    )
    {
        if (
            ContentFrame.Content is Module_Receiving.Views.View_Receiving_Workflow receivingView
        )
        {
            if (destinationPageType != typeof(Module_Receiving.Views.View_Receiving_Workflow))
            {
                return await receivingView.ConfirmLeaveModuleAsync(destinationTitle);
            }

            return true;
        }

        if (ContentFrame.Content is Module_Dunnage.Views.View_Dunnage_WorkflowView dunnageView)
        {
            if (destinationPageType != typeof(Module_Dunnage.Views.View_Dunnage_WorkflowView))
            {
                return await dunnageView.ConfirmLeaveModuleAsync(destinationTitle);
            }
        }

        return true;
    }

    private async Task<bool> ConfirmEnterSettingsModeAsync()
    {
        if (ContentFrame.Content is Module_Dunnage.Views.View_Dunnage_WorkflowView dunnageView)
        {
            return await dunnageView.ConfirmLeaveModuleAsync("Settings");
        }

        if (
            ContentFrame.Content is Module_Receiving.Views.View_Receiving_Workflow receivingView
        )
        {
            return await receivingView.ConfirmLeaveModuleAsync("Settings");
        }

        return true;
    }

    public Task<bool> NavigateToSettingsPageAsync(Type pageType)
    {
        ArgumentNullException.ThrowIfNull(pageType);
        return EnterSettingsModeAsync(pageType);
    }

    /// <summary>
    /// Tells the operator, once per launch, which print types still have no printer saved, and opens the
    /// Printing settings page when they acknowledge it (FR-006, FR-041).
    /// </summary>
    /// <returns>A task that completes once the prompt has been answered, or was not needed.</returns>
    private async Task PromptForPrinterSetupAsync()
    {
        if (_hasCheckedPrinterSetup)
        {
            return;
        }

        _hasCheckedPrinterSetup = true;

        IReadOnlyList<Module_Shared.Models.Printing.Model_PrintTypeDefinition> unconfigured;

        try
        {
            unconfigured = await _printSetupReadiness.FindUnconfiguredPrintTypesAsync();
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                $"The print setup could not be checked at startup: {exception.Message}",
                "MainWindow.PrinterSetup"
            );
            return;
        }

        if (unconfigured.Count == 0 || Content?.XamlRoot is null)
        {
            return;
        }

        var names = string.Join(", ", unconfigured.Select(printType => printType.DisplayName));

        var dialog = new ContentDialog
        {
            Title = "Printers are not configured",
            Content = new TextBlock
            {
                Text =
                    $"These print types have no printer yet: {names}.\n\n"
                    + "Choose a printer for each of them on the Printing settings page.",
                TextWrapping = TextWrapping.Wrap,
            },
            PrimaryButtonText = "OK",
            DefaultButton = ContentDialogButton.Primary,
            XamlRoot = Content.XamlRoot,
        };

        Module_Core.Helpers.Helper_UI_ContentDialogTheme.ApplyTheme(dialog, Content.XamlRoot);

        try
        {
            await dialog.ShowAsync();
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                $"The printer setup prompt could not be shown: {exception.Message}",
                "MainWindow.PrinterSetup"
            );
            return;
        }

        await NavigateToSettingsPageAsync(typeof(View_Settings_Printing));
    }

    private async Task<bool> EnterSettingsModeAsync(Type? targetPageType = null)
    {
        if (!_isSettingsMode)
        {
            if (!await ConfirmEnterSettingsModeAsync())
            {
                return false;
            }

            _settingsReturnRouteTag = ResolveSettingsReturnRouteTag();
            _isSettingsMode = true;
            View_Settings_CoreWindow.SetActiveHost(this);
            ApplyNavigationMode(isSettingsMode: true);
        }

        var pageType = targetPageType ?? typeof(View_Settings_CoreNavigationHub);
        var selectedTag =
            View_Settings_CoreWindow.GetSettingsTagForPageType(pageType) ?? "CoreSettingsHub";

        SetNavigationSelectionByTag(selectedTag);

        var navigationSucceeded = View_Settings_CoreWindow.IsHubPageType(pageType)
            ? NavigateToSettingsTag(selectedTag)
            : NavigateToPage(pageType);

        if (navigationSucceeded)
        {
            UpdateSettingsToggleText();
            UpdateSettingsBackButtonState();
        }

        return navigationSucceeded;
    }

    private async Task<bool> ExitSettingsModeAsync()
    {
        _isSettingsMode = false;
        _currentSettingsPageType = null;
        View_Settings_CoreWindow.SetActiveHost(null);
        ApplyNavigationMode(isSettingsMode: false);
        UpdateSettingsToggleText();

        var routeTag = _settingsReturnRouteTag ?? "ReceivingWorkflowView";
        _settingsReturnRouteTag = null;

        SetNavigationSelectionByTag(routeTag);
        var navigationSucceeded = await NavigateToRouteTagAsync(routeTag);
        if (navigationSucceeded)
        {
            await LoadConfiguredLabelButtonsAsync();
        }

        UpdateSettingsBackButtonState();
        return navigationSucceeded;
    }

    private string ResolveSettingsReturnRouteTag()
    {
        var currentRouteTag = GetCurrentRouteTag();
        return currentRouteTag switch
        {
            "VolvoHistory" => "VolvoShipmentEntry",
            null or "" => "ReceivingWorkflowView",
            _ => currentRouteTag,
        };
    }

    private void ApplyNavigationMode(bool isSettingsMode)
    {
        ReplaceNavigationItems(
            NavView.MenuItems,
            isSettingsMode ? _settingsMenuItems : _applicationMenuItems
        );
        ReplaceNavigationItems(
            NavView.FooterMenuItems,
            isSettingsMode ? Array.Empty<object>() : _applicationFooterItems
        );
        NavView.IsBackButtonVisible = isSettingsMode
            ? NavigationViewBackButtonVisible.Visible
            : NavigationViewBackButtonVisible.Collapsed;
        UpdateSettingsBackButtonState();
    }

    private static void ReplaceNavigationItems(
        IList<object> targetCollection,
        IEnumerable<object> items
    )
    {
        targetCollection.Clear();
        foreach (var item in items)
        {
            targetCollection.Add(item);
        }
    }

    private List<object> CreateSettingsNavigationItems()
    {
        return
        [
            CreateSettingsNavigationItem("CoreSettingsHub"),
            new NavigationViewItemSeparator(),
            CreateSettingsNavigationItem("ReceivingSettingsHub"),
            CreateSettingsNavigationItem("DunnageSettingsHub"),
            CreateSettingsNavigationItem("ReportingSettingsHub"),
            CreateSettingsNavigationItem("VolvoSettingsHub"),
        ];
    }

    private void UpdateSettingsToggleText()
    {
        if (NavView.SettingsItem is not NavigationViewItem settingsItem)
        {
            return;
        }

        EnsureSettingsNavigationVisual(settingsItem);
        UpdateSettingsNavigationText(_isSettingsMode);
    }

    private void UpdateSettingsBackButtonState()
    {
        if (!_isSettingsMode)
        {
            NavView.IsBackEnabled = false;
            return;
        }

        if (
            !View_Settings_CoreWindow.TryGetModuleContext(
                GetCurrentSettingsTag(),
                out var namespacePrefix,
                out var hubViewType
            ) || hubViewType is null
        )
        {
            NavView.IsBackEnabled = false;
            return;
        }

        var activePageType = _currentSettingsPageType ?? ContentFrame.Content?.GetType();
        NavView.IsBackEnabled =
            activePageType != null
            && activePageType != hubViewType
            && activePageType.Namespace?.StartsWith(namespacePrefix, StringComparison.Ordinal)
                == true;
    }

    private bool NavigateToSettingsTag(string? selectedTag)
    {
        if (selectedTag is null || !s_settingsRoutes.TryGetValue(selectedTag, out var route))
        {
            return false;
        }

        var navigationSucceeded = NavigateWithDI(
            route.PageType,
            View_Settings_CoreWindow.GetPageHeader(route.PageType).Title
        );

        if (!navigationSucceeded)
        {
            return false;
        }

        UpdateHeaderForPageType(route.PageType);
        NotifyWorkflowPageNavigation(selectedTag);
        return true;
    }

    public bool NavigateToPage(Type pageType)
    {
        ArgumentNullException.ThrowIfNull(pageType);

        var navigationSucceeded = NavigateWithDI(
            pageType,
            View_Settings_CoreWindow.GetPageHeader(pageType).Title
        );

        if (!navigationSucceeded)
        {
            return false;
        }

        UpdateHeaderForPageType(pageType);
        NotifyWorkflowPageNavigation(
            View_Settings_CoreWindow.GetSettingsTagForPageType(pageType) ?? "Settings"
        );
        return true;
    }

    private void NotifyWorkflowPageNavigation(string? pageKey)
    {
        if (_workflowScreenshotService is null || string.IsNullOrWhiteSpace(pageKey))
        {
            return;
        }

        _workflowScreenshotService.NotifyWorkflowTrigger(
            Enum_WorkflowScreenshotTriggerKind.PageNavigation,
            pageKey
        );
    }

    public void UpdateHeaderForPageType(Type pageType)
    {
        ArgumentNullException.ThrowIfNull(pageType);

        _currentSettingsPageType = pageType;
        var (title, _) = View_Settings_CoreWindow.GetPageHeader(pageType);
        if (!string.IsNullOrWhiteSpace(title))
        {
            UpdateHeaderText(title);
        }

        UpdateSettingsBackButtonState();
    }

    public FrameworkElement? GetContentRoot() => Content as FrameworkElement;

    public Window? GetHostWindow() => this;

    private void ClearHeaderSubscription()
    {
        if (_currentWorkflowViewModel != null && _currentPropertyChangedHandler != null)
        {
            _logger.LogInfo(
                $"Unsubscribing from previous ViewModel: {_currentWorkflowViewModel.GetType().Name}"
            );
            _currentWorkflowViewModel.PropertyChanged -= _currentPropertyChangedHandler;
        }

        _currentWorkflowViewModel = null;
        _currentPropertyChangedHandler = null;

        if (_currentStepBarProvider != null && _currentStepBarPropertyChangedHandler != null)
        {
            _currentStepBarProvider.PropertyChanged -= _currentStepBarPropertyChangedHandler;
        }

        _currentStepBarProvider = null;
        _currentStepBarPropertyChangedHandler = null;

        // Invalidate any step-bar update still queued from the page we are leaving.
        _headerStepBarGeneration++;

        ShellActionBar.Detach();

        if (HeaderStepBar is not null)
        {
            HeaderStepBar.Visibility = Visibility.Collapsed;
        }
    }

    private void UpdateHeaderText(string title)
    {
        DispatcherQueue.TryEnqueue(() =>
        {
            PageTitleTextBlock.Text = title;
        });
    }

    /// <summary>
    /// Namespace prefix to module accent brush keys. The generic
    /// Module_Settings prefix is checked last so settings pages for a
    /// specific module (Receiving, Dunnage, Volvo, Reporting) resolve to
    /// their own module color.
    /// </summary>
    private static readonly (string NamespacePrefix, string FillKey, string GradientKey, string BorderKey, string HighlightKey)[]
        s_moduleAccentMap =
        [
            ("MTM_Receiving_Application.Module_Receiving", "ReceivingAccentBrush", "ReceivingHeaderGradientBrush", "ReceivingAccentBorderBrush", "ReceivingAccentHighlightBrush"),
            ("MTM_Receiving_Application.Module_Reconciliation", "ReconciliationAccentBrush", "ReconciliationHeaderGradientBrush", "ReconciliationAccentBorderBrush", "ReconciliationAccentHighlightBrush"),
            ("MTM_Receiving_Application.Module_Settings.Reconciliation", "ReconciliationAccentBrush", "ReconciliationHeaderGradientBrush", "ReconciliationAccentBorderBrush", "ReconciliationAccentHighlightBrush"),
            ("MTM_Receiving_Application.Module_Settings.Receiving", "ReceivingAccentBrush", "ReceivingHeaderGradientBrush", "ReceivingAccentBorderBrush", "ReceivingAccentHighlightBrush"),
            ("MTM_Receiving_Application.Module_Dunnage", "DunnageAccentBrush", "DunnageHeaderGradientBrush", "DunnageAccentBorderBrush", "DunnageAccentHighlightBrush"),
            ("MTM_Receiving_Application.Module_Settings.Dunnage", "DunnageAccentBrush", "DunnageHeaderGradientBrush", "DunnageAccentBorderBrush", "DunnageAccentHighlightBrush"),
            ("MTM_Receiving_Application.Module_Volvo", "VolvoAccentBrush", "VolvoHeaderGradientBrush", "VolvoAccentBorderBrush", "VolvoAccentHighlightBrush"),
            ("MTM_Receiving_Application.Module_Settings.Volvo", "VolvoAccentBrush", "VolvoHeaderGradientBrush", "VolvoAccentBorderBrush", "VolvoAccentHighlightBrush"),
            ("MTM_Receiving_Application.Module_Reporting", "ReportingAccentBrush", "ReportingHeaderGradientBrush", "ReportingAccentBorderBrush", "ReportingAccentHighlightBrush"),
            ("MTM_Receiving_Application.Module_Settings.Reporting", "ReportingAccentBrush", "ReportingHeaderGradientBrush", "ReportingAccentBorderBrush", "ReportingAccentHighlightBrush"),
            ("MTM_Receiving_Application.Module_ShipRec_Tools", "ShipRecAccentBrush", "ShipRecHeaderGradientBrush", "ShipRecAccentBorderBrush", "ShipRecAccentHighlightBrush"),
            ("MTM_Receiving_Application.Module_Reprint", "ReprintAccentBrush", "ReprintHeaderGradientBrush", "ReprintAccentBorderBrush", "ReprintAccentHighlightBrush"),
            ("MTM_Receiving_Application.Module_Scanner", "ScannerAccentBrush", "ScannerHeaderGradientBrush", "ScannerAccentBorderBrush", "ScannerAccentHighlightBrush"),
            ("MTM_Receiving_Application.Module_Settings", "SettingsAccentBrush", "SettingsHeaderGradientBrush", "SettingsAccentBorderBrush", "SettingsAccentHighlightBrush"),
        ];

    /// <summary>
    /// Resolved accent brushes for a module: the accent fill used as the
    /// header banner fallback and edge strip, the header gradient key, the
    /// theme-aware border brush key used for the user card and initials circle,
    /// and the fixed highlight brush key used for the action-bar accent.
    /// </summary>
    private sealed record ModuleAccent(
        SolidColorBrush? Fill,
        string GradientKey,
        string BorderKey,
        string HighlightKey
    );

    /// <summary>
    /// Colors the shell header for the active module. Branded modules get a translucent
    /// accent gradient card with white labels; the module accent also appears in the narrow
    /// edge strip, on the user card's border, and in the action bar's active chip. Pages
    /// outside the branded modules keep the neutral header with no accent at all. Driven by
    /// the page type so settings pages for a module match their module too.
    /// </summary>
    private void ApplyHeaderAccent(Type? pageType)
    {
        if (HeaderBarBorder is null)
        {
            return;
        }

        ApplyNeutralHeaderCard();

        var accent = GetModuleAccent(pageType);
        if (accent?.Fill is not null)
        {
            ApplyModuleHeaderGradient(accent, IsReportingPage(pageType));
            return;
        }

        ApplyUserCardNeutralBorder();
        Helper_ShellBrush.SetModeAccent(null);
    }

    /// <summary>
    /// Restores the neutral header card: the theme card surface behind every label, a hairline
    /// card stroke, the theme title colour, and no accent on the edge strip.
    /// </summary>
    private void ApplyNeutralHeaderCard()
    {
        HeaderBarBorder.Background = ResolveAppBrush("CardBackgroundFillColorDefaultBrush");
        HeaderBarBorder.BorderBrush = ResolveAppBrush("CardStrokeColorDefaultBrush");
        HeaderBarBorder.BorderThickness = new Thickness(1);

        if (HeaderAccentEdge is not null)
        {
            HeaderAccentEdge.Background = ResolveAppBrush("DividerStrokeColorDefaultBrush");
        }

        PageTitleTextBlock.ClearValue(TextBlock.ForegroundProperty);
        HeaderBackButton.BorderBrush = ResolveAppBrush("CardStrokeColorDefaultBrush");
        HeaderBackButtonIcon?.ClearValue(IconElement.ForegroundProperty);
        HeaderStepBar?.ClearValue(Control.ForegroundProperty);
        UserMenuButton.ClearValue(Button.BackgroundProperty);
        UserDisplayTextBlock.ClearValue(TextBlock.ForegroundProperty);
    }

    /// <summary>
    /// Applies the module accent border to the user card and the initials
    /// circle. Falls back to the theme card stroke when the theme-aware
    /// brush cannot be resolved.
    /// </summary>
    private void ApplyUserCardAccentBorder(SolidColorBrush? accentBorder)
    {
        var borderBrush = accentBorder ?? ResolveAppBrush("CardStrokeColorDefaultBrush");
        if (UserMenuButton is not null)
        {
            UserMenuButton.BorderBrush = borderBrush;
            UserMenuButton.BorderThickness = new Thickness(2);
        }

        if (UserPictureBorder is not null)
        {
            UserPictureBorder.BorderBrush = borderBrush;
            UserPictureBorder.BorderThickness = new Thickness(2);
        }
    }

    /// <summary>
    /// Restores the neutral theme card stroke on the user card and the
    /// initials circle for non-branded pages.
    /// </summary>
    private void ApplyUserCardNeutralBorder()
    {
        var borderBrush = ResolveAppBrush("CardStrokeColorDefaultBrush");
        if (UserMenuButton is not null)
        {
            UserMenuButton.BorderBrush = borderBrush;
            UserMenuButton.BorderThickness = new Thickness(1);
        }

        if (UserPictureBorder is not null)
        {
            UserPictureBorder.BorderBrush = borderBrush;
            UserPictureBorder.BorderThickness = new Thickness(1);
        }
    }

    /// <summary>
    /// True for any page in the reporting module, which is the one module whose header is a
    /// banner rather than a solid accent block.
    /// </summary>
    private static bool IsReportingPage(Type? pageType) =>
        pageType?.FullName?.StartsWith(
            "MTM_Receiving_Application.Module_Reporting",
            StringComparison.Ordinal
        ) == true;

    /// <summary>
    /// Paints the module header as a translucent accent gradient card over the
    /// Mica Alt backdrop. The border stays the neutral card stroke so the banner reads as
    /// glass rather than a filled block, while the labels stay white for contrast.
    /// </summary>
    private void ApplyModuleHeaderGradient(ModuleAccent accent, bool useFillAsModeAccent)
    {
        if (HeaderBarBorder is null)
        {
            return;
        }

        HeaderBarBorder.Background =
            ResolveAppBrushAsBrush(accent.GradientKey) ?? accent.Fill;
        HeaderBarBorder.BorderBrush = ResolveAppBrush("CardStrokeColorDefaultBrush");
        HeaderBarBorder.BorderThickness = new Thickness(1);

        if (HeaderAccentEdge is not null)
        {
            HeaderAccentEdge.Background = accent.Fill;
        }

        PageTitleTextBlock.Foreground = new SolidColorBrush(Colors.White);
        HeaderBackButton.BorderBrush = new SolidColorBrush(
            ColorHelper.FromArgb(64, 255, 255, 255)
        );
        if (HeaderBackButtonIcon is not null)
        {
            HeaderBackButtonIcon.Foreground = new SolidColorBrush(Colors.White);
        }

        if (HeaderStepBar is not null)
        {
            HeaderStepBar.Foreground = new SolidColorBrush(Colors.White);
        }

        ApplyUserCardAccentBorder(ResolveThemeAwareBrush(accent.BorderKey));
        UserMenuButton.Background = new SolidColorBrush(Colors.Transparent);
        UserDisplayTextBlock.Foreground = new SolidColorBrush(Colors.White);
        Helper_ShellBrush.SetModeAccent(
            useFillAsModeAccent ? accent.Fill : ResolveAppBrush(accent.HighlightKey)
        );
    }

    private static Brush? ResolveAppBrushAsBrush(string key) =>
        App.Current.Resources[key] as Brush;

    /// <summary>
    /// Resolves a theme-aware accent border brush from the app theme
    /// dictionaries. The Light theme holds the dark brand accents (visible
    /// on light surfaces) and the Dark theme holds lighter tints (visible on
    /// dark surfaces), so the header borders stay readable in both modes.
    /// Searches the root dictionary and every merged dictionary because the
    /// theme dictionaries live inside the merged ModuleAccentBrushes.xaml.
    /// </summary>
    private SolidColorBrush? ResolveThemeAwareBrush(string key)
    {
        var themeKey = GetThemeKey(
            (Content as FrameworkElement)?.ActualTheme ?? ElementTheme.Default
        );

        if (TryResolveThemeBrush(App.Current.Resources, themeKey, key, out var brush))
        {
            return brush;
        }

        foreach (var merged in App.Current.Resources.MergedDictionaries)
        {
            if (TryResolveThemeBrush(merged, themeKey, key, out brush))
            {
                return brush;
            }
        }

        return null;
    }

    private static bool TryResolveThemeBrush(
        ResourceDictionary dictionary,
        string themeKey,
        string key,
        out SolidColorBrush? brush
    )
    {
        brush = null;

        if (dictionary.ThemeDictionaries is not { } themeDictionaries)
        {
            return false;
        }

        if (
            themeDictionaries.TryGetValue(themeKey, out var themeDictionary)
            && themeDictionary is ResourceDictionary resourceDictionary
            && resourceDictionary.TryGetValue(key, out var value)
            && value is SolidColorBrush solidBrush
        )
        {
            brush = solidBrush;
            return true;
        }

        return false;
    }

    private static string GetThemeKey(ElementTheme theme) =>
        theme switch
        {
            ElementTheme.Dark => "Dark",
            ElementTheme.Light => "Light",
            _ => Application.Current.RequestedTheme == ApplicationTheme.Dark
                ? "Dark"
                : "Light",
        };

    /// <summary>
    /// Maps a page type to its module accent brushes, or null when the page
    /// does not belong to a branded module.
    /// </summary>
    private static ModuleAccent? GetModuleAccent(Type? pageType)
    {
        if (pageType?.FullName is not string fullName)
        {
            return null;
        }

        foreach (var mapping in s_moduleAccentMap)
        {
            if (fullName.StartsWith(mapping.NamespacePrefix, StringComparison.Ordinal))
            {
                return new ModuleAccent(
                    ResolveAppBrush(mapping.FillKey),
                    mapping.GradientKey,
                    mapping.BorderKey,
                    mapping.HighlightKey
                );
            }
        }

        return null;
    }

    private static SolidColorBrush? ResolveAppBrush(string key) =>
        App.Current.Resources[key] as SolidColorBrush;

    private void UpdateHeader(IViewModel_HeaderTitleProvider viewModel)
    {
        UpdateHeaderText(viewModel.CurrentHeaderTitle);
    }

    private void TrackHeaderProvider(IViewModel_HeaderTitleProvider viewModel)
    {
        UpdateHeader(viewModel);

        _currentPropertyChangedHandler = (s, args) =>
        {
            if (
                string.IsNullOrEmpty(args.PropertyName)
                || args.PropertyName
                    == nameof(IViewModel_HeaderTitleProvider.CurrentHeaderTitle)
            )
            {
                UpdateHeader(viewModel);
            }
        };

        viewModel.PropertyChanged += _currentPropertyChangedHandler;
        _currentWorkflowViewModel = viewModel;
    }

    private void SyncPageHeader(object? content, string? fallbackTitle = null)
    {
        ClearHeaderSubscription();
        _headerBackNavigation.ClearBackAction();

        ApplyHeaderAccent(content?.GetType());
        TrackHeaderStepBar(content);
        TrackShellActions(content);

        var headerProvider = ResolveHeaderProvider(content);
        if (headerProvider != null)
        {
            TrackHeaderProvider(headerProvider);
            return;
        }

        if (!string.IsNullOrWhiteSpace(fallbackTitle))
        {
            UpdateHeaderText(fallbackTitle);
        }
    }

    private static IViewModel_HeaderTitleProvider? ResolveHeaderProvider(object? content)
    {
        if (content is null)
        {
            return null;
        }

        if (content is IViewModel_HeaderTitleProvider directProvider)
        {
            return directProvider;
        }

        if (
            content is FrameworkElement frameworkElement
            && frameworkElement.DataContext
                is IViewModel_HeaderTitleProvider dataContextProvider
        )
        {
            return dataContextProvider;
        }

        var viewModelProperty = content.GetType().GetProperty("ViewModel");
        return viewModelProperty?.GetValue(content) as IViewModel_HeaderTitleProvider;
    }

    /// <summary>
    /// Finds the page's step-bar provider, using the same lookup order as the title provider so a
    /// page that supplies one supplies both.
    /// </summary>
    private static IViewModel_HeaderStepBarProvider? ResolveStepBarProvider(object? content)
    {
        if (content is null)
        {
            return null;
        }

        if (content is IViewModel_HeaderStepBarProvider directProvider)
        {
            return directProvider;
        }

        if (
            content is FrameworkElement frameworkElement
            && frameworkElement.DataContext is IViewModel_HeaderStepBarProvider dataContextProvider
        )
        {
            return dataContextProvider;
        }

        var viewModelProperty = content.GetType().GetProperty("ViewModel");
        return viewModelProperty?.GetValue(content) as IViewModel_HeaderStepBarProvider;
    }

    /// <summary>
    /// Finds the page's shell-action provider, using the same lookup order as the title
    /// provider so a page that supplies one supplies all of them.
    /// </summary>
    private static IViewModel_ShellActionProvider? ResolveShellActionProvider(object? content)
    {
        if (content is null)
        {
            return null;
        }

        if (content is IViewModel_ShellActionProvider directProvider)
        {
            return directProvider;
        }

        if (
            content is FrameworkElement frameworkElement
            && frameworkElement.DataContext is IViewModel_ShellActionProvider dataContextProvider
        )
        {
            return dataContextProvider;
        }

        var viewModelProperty = content.GetType().GetProperty("ViewModel");
        return viewModelProperty?.GetValue(content) as IViewModel_ShellActionProvider;
    }

    /// <summary>
    /// Points the shell action bar at the page that just became active. A page without a
    /// provider leaves the bar collapsed, so the content takes the full remaining height.
    /// </summary>
    private void TrackShellActions(object? content)
    {
        var provider = ResolveShellActionProvider(content);
        if (provider is null)
        {
            // Detaching is what collapses the row: a page outside both modules offers no
            // actions, so it must not keep the strip the previous page left on screen.
            ShellActionBar.Detach();
            return;
        }

        ShellActionBar.Attach(provider);
    }

    /// <summary>
    /// Shows, updates, or hides the header step bar for the page that just became active. A page
    /// without a step-bar provider leaves the header without one.
    /// </summary>
    private void TrackHeaderStepBar(object? content)
    {
        var provider = ResolveStepBarProvider(content);
        if (provider is null)
        {
            // The destination page has no walk of its own, so clear what the previous page left.
            _headerStepBarGeneration++;
            if (HeaderStepBar is not null)
            {
                HeaderStepBar.Visibility = Visibility.Collapsed;
            }

            return;
        }

        UpdateHeaderStepBar(provider);

        _currentStepBarProvider = provider;
        _currentStepBarPropertyChangedHandler = (s, args) =>
        {
            if (
                string.IsNullOrEmpty(args.PropertyName)
                || args.PropertyName
                    is nameof(IViewModel_HeaderStepBarProvider.HeaderStepBarIndex)
                        or nameof(IViewModel_HeaderStepBarProvider.HeaderStepBarSteps)
                        or nameof(IViewModel_HeaderStepBarProvider.IsHeaderStepBarVisible)
            )
            {
                UpdateHeaderStepBar(provider);
            }
        };

        provider.PropertyChanged += _currentStepBarPropertyChangedHandler;
    }

    private void UpdateHeaderStepBar(IViewModel_HeaderStepBarProvider provider)
    {
        var generation = _headerStepBarGeneration;
        DispatcherQueue.TryEnqueue(() =>
        {
            if (HeaderStepBar is null || generation != _headerStepBarGeneration)
            {
                return;
            }

            var steps = provider.HeaderStepBarSteps;
            if (!provider.IsHeaderStepBarVisible || steps.Count == 0)
            {
                HeaderStepBar.Visibility = Visibility.Collapsed;
                return;
            }

            if (!StepBarMatches(steps))
            {
                HeaderStepBar.Items.Clear();
                foreach (var step in steps)
                {
                    HeaderStepBar.Items.Add(new StepBarItem { Content = step });
                }
            }

            HeaderStepBar.StepIndex = Math.Clamp(
                provider.HeaderStepBarIndex,
                0,
                steps.Count - 1
            );
            HeaderStepBar.Visibility = Visibility.Visible;
        });
    }

    private bool StepBarMatches(IReadOnlyList<string> steps)
    {
        if (HeaderStepBar.Items.Count != steps.Count)
        {
            return false;
        }

        for (var index = 0; index < steps.Count; index++)
        {
            if (
                HeaderStepBar.Items[index] is not StepBarItem item
                || !string.Equals(
                    item.Content as string,
                    steps[index],
                    StringComparison.Ordinal
                )
            )
            {
                return false;
            }
        }

        return true;
    }

    private static string GetFallbackTitle(Type? pageType)
    {
        if (pageType is null)
        {
            return string.Empty;
        }

        return s_navRoutes.Values.FirstOrDefault(route => route.PageType == pageType).Title
            ?? string.Empty;
    }

    private void ContentFrame_Navigated(
        object sender,
        Microsoft.UI.Xaml.Navigation.NavigationEventArgs e
    )
    {
        _logger.LogInfo(
            $"ContentFrame_Navigated: Navigated to {e.SourcePageType?.Name ?? "Unknown"}"
        );

        SyncPageHeader(ContentFrame.Content, GetFallbackTitle(e.SourcePageType));
    }

    /// <summary>
    /// Update user display from current session
    /// Call this after session is created during startup
    /// </summary>
    public void UpdateUserDisplay()
    {
        // Startup enqueues this across a dispatcher boundary, so the header can still be
        // unrealized when it runs. Skipping the label beats failing startup over it.
        if (UserDisplayTextBlock is null || UserPicture is null)
        {
            _logger.LogWarning(
                "Header user display is not realized yet; skipped the user display update.",
                nameof(MainWindow)
            );
            return;
        }

        if (_sessionManager.CurrentSession?.User != null)
        {
            var user = _sessionManager.CurrentSession.User;
            UserDisplayTextBlock.Text = user.DisplayName;
            UserPicture.DisplayName = user.DisplayName;
            return;
        }

        UserDisplayTextBlock.Text = "Not Logged In";
        UserPicture.DisplayName = string.Empty;
    }

    private async void UserLogOutMenuItem_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var reloginSucceeded = await ViewModel.LogOutAndPromptForLoginAsync();
            if (reloginSucceeded)
            {
                await ResetForAuthenticatedUserAsync();
            }
            else
            {
                UpdateUserDisplay();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(
                "Failed to complete the logout and re-login flow.",
                ex,
                "MainWindow"
            );
        }
    }

    public async Task ResetForAuthenticatedUserAsync()
    {
        _isSettingsMode = false;
        _currentSettingsPageType = null;
        _settingsReturnRouteTag = null;
        View_Settings_CoreWindow.SetActiveHost(null);
        ApplyNavigationMode(isSettingsMode: false);
        UpdateSettingsToggleText();

        await ClearCurrentModuleStateAsync();
        UpdateUserDisplay();

        SetNavigationSelectionByTag("ReceivingWorkflowView");

        NavigateWithDI(typeof(Module_Receiving.Views.View_Receiving_Workflow));
        NotifyWorkflowPageNavigation("ReceivingWorkflowView");
    }

    private async Task ClearCurrentModuleStateAsync()
    {
        if (ContentFrame.Content is Module_Receiving.Views.View_Receiving_Workflow)
        {
            var receivingWorkflow =
                _serviceProvider.GetRequiredService<IService_ReceivingWorkflow>();
            await receivingWorkflow.ResetWorkflowAsync();
            return;
        }

        if (ContentFrame.Content is Module_Dunnage.Views.View_Dunnage_WorkflowView)
        {
            var dunnageWorkflow =
                _serviceProvider.GetRequiredService<IService_DunnageWorkflow>();
            dunnageWorkflow.ClearSession();
        }
    }

    public async Task RefreshSettingsDependentStateAsync()
    {
        if (ContentFrame.Content is Module_Receiving.Views.View_Receiving_Workflow workflowView)
        {
            await workflowView.RefreshSettingsDependentStateAsync();
        }
    }

    /// <summary>
    /// Center the window on the primary display
    /// </summary>
    private void CenterWindow()
    {
        var displayArea = Microsoft.UI.Windowing.DisplayArea.Primary;
        var workArea = displayArea.WorkArea;

        var centerX = (workArea.Width - 1450) / 2;
        var centerY = (workArea.Height - 900) / 2;

        AppWindow.Move(new Windows.Graphics.PointInt32(centerX, centerY));
    }

    /// <summary>
    /// Configure custom title bar according to Windows App SDK best practices
    /// </summary>
    private void ConfigureTitleBar()
    {
        // Hide the default system title bar and extend content into the title bar area
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);

        if (AppWindowTitleBar.IsCustomizationSupported())
        {
            var titleBar = AppWindow.TitleBar;

            // Set title bar to tall mode for better touch interaction
            titleBar.PreferredHeightOption = TitleBarHeightOption.Tall;

            // Make caption buttons transparent to show Mica backdrop
            var transparentColor = Windows.UI.Color.FromArgb(0, 0, 0, 0);
            titleBar.ButtonBackgroundColor = transparentColor;
            titleBar.ButtonInactiveBackgroundColor = transparentColor;

            // Set button foreground colors based on current theme
            UpdateTitleBarColors();
        }
    }

    /// <summary>
    /// Updates title bar button colors based on the current theme.
    /// Called during initialization and when theme changes.
    /// </summary>
    private void UpdateTitleBarColors()
    {
        if (!AppWindowTitleBar.IsCustomizationSupported())
        {
            return;
        }

        var titleBar = AppWindow.TitleBar;

        // Determine if we're in light or dark mode
        // Check the root element's ActualTheme (works for both system and app-level theme)
        var isDarkMode = (Content as FrameworkElement)?.ActualTheme == ElementTheme.Dark;

        if (isDarkMode)
        {
            // Dark mode - use light/white buttons
            var foregroundColor = Windows.UI.Color.FromArgb(255, 255, 255, 255);
            titleBar.ButtonForegroundColor = foregroundColor;
            titleBar.ButtonHoverForegroundColor = foregroundColor;
            titleBar.ButtonPressedForegroundColor = foregroundColor;
            titleBar.ButtonInactiveForegroundColor = Windows.UI.Color.FromArgb(
                255,
                160,
                160,
                160
            );
        }
        else
        {
            // Light mode - use dark/black buttons
            var foregroundColor = Windows.UI.Color.FromArgb(255, 0, 0, 0);
            titleBar.ButtonForegroundColor = foregroundColor;
            titleBar.ButtonHoverForegroundColor = foregroundColor;
            titleBar.ButtonPressedForegroundColor = foregroundColor;
            titleBar.ButtonInactiveForegroundColor = Windows.UI.Color.FromArgb(255, 96, 96, 96);
        }
    }

    /// <summary>
    /// Applies a theme-aware color to the title-bar app title: the primary
    /// text fill for an active window (near-black in Light mode, near-white
    /// in Dark mode) and a muted secondary fill when the window is
    /// deactivated.
    /// </summary>
    private void UpdateTitleBarTextColor(bool isActive)
    {
        var brush = isActive
            ? ResolveAppBrush("TextFillColorPrimaryBrush")
                ?? new SolidColorBrush(Colors.Black)
            : ResolveAppBrush("TextFillColorSecondaryBrush")
                ?? ResolveAppBrush("TextFillColorDisabledBrush")
                ?? new SolidColorBrush(Colors.Gray);
        TitleBarTextBlock.Foreground = brush;
    }

    /// <summary>
    /// Called when the AppTitleBar element is loaded
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void AppTitleBar_Loaded(object sender, RoutedEventArgs e)
    {
        if (ExtendsContentIntoTitleBar)
        {
            // Set the initial interactive regions
            SetRegionsForCustomTitleBar();
        }
    }

    /// <summary>
    /// Called when the AppTitleBar element size changes
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void AppTitleBar_SizeChanged(
        object sender,
        Microsoft.UI.Xaml.SizeChangedEventArgs e
    )
    {
        if (ExtendsContentIntoTitleBar)
        {
            // Update interactive regions if the size of the window changes
            SetRegionsForCustomTitleBar();
        }
    }

    /// <summary>
    /// Define drag regions and interactive areas for the custom title bar
    /// </summary>
    private void SetRegionsForCustomTitleBar()
    {
        try
        {
            // Ensure XamlRoot is available
            if (AppTitleBar?.XamlRoot == null)
            {
                return;
            }

            double scaleAdjustment = AppTitleBar.XamlRoot.RasterizationScale;

            // Set padding columns for caption buttons
            RightPaddingColumn.Width = new Microsoft.UI.Xaml.GridLength(
                AppWindow.TitleBar.RightInset / scaleAdjustment
            );
            LeftPaddingColumn.Width = new Microsoft.UI.Xaml.GridLength(
                AppWindow.TitleBar.LeftInset / scaleAdjustment
            );

            // Define passthrough regions for interactive elements
            var rectArray = new System.Collections.Generic.List<RectInt32>();

            // Add PaneToggleButton region
            if (PaneToggleButton != null)
            {
                var transform = PaneToggleButton.TransformToVisual(null);
                var bounds = transform.TransformBounds(
                    new Windows.Foundation.Rect(
                        0,
                        0,
                        PaneToggleButton.ActualWidth,
                        PaneToggleButton.ActualHeight
                    )
                );
                rectArray.Add(GetRect(bounds, scaleAdjustment));
            }

            // Add AutoSuggestBox region
            if (TitleBarSearchBox != null)
            {
                var transform = TitleBarSearchBox.TransformToVisual(null);
                var bounds = transform.TransformBounds(
                    new Windows.Foundation.Rect(
                        0,
                        0,
                        TitleBarSearchBox.ActualWidth,
                        TitleBarSearchBox.ActualHeight
                    )
                );
                rectArray.Add(GetRect(bounds, scaleAdjustment));
            }

            // Add the version pill region so its tooltip receives pointer input.
            if (VersionPillHost != null)
            {
                var transform = VersionPillHost.TransformToVisual(null);
                var bounds = transform.TransformBounds(
                    new Windows.Foundation.Rect(
                        0,
                        0,
                        VersionPillHost.ActualWidth,
                        VersionPillHost.ActualHeight
                    )
                );
                rectArray.Add(GetRect(bounds, scaleAdjustment));
            }

            // Add the Infor Visual source pill region so its tooltip receives pointer input.
            if (VisualSourcePillHost != null)
            {
                var transform = VisualSourcePillHost.TransformToVisual(null);
                var bounds = transform.TransformBounds(
                    new Windows.Foundation.Rect(
                        0,
                        0,
                        VisualSourcePillHost.ActualWidth,
                        VisualSourcePillHost.ActualHeight
                    )
                );
                rectArray.Add(GetRect(bounds, scaleAdjustment));
            }

            // Set the interactive regions
            if (rectArray.Count > 0)
            {
                InputNonClientPointerSource nonClientInputSrc =
                    InputNonClientPointerSource.GetForWindowId(AppWindow.Id);
                nonClientInputSrc.SetRegionRects(
                    NonClientRegionKind.Passthrough,
                    rectArray.ToArray()
                );
            }
        }
        catch (Exception ex)
        {
            _logger?.LogWarning($"Failed to set title bar regions: {ex.Message}", "MainWindow");
        }
    }

    /// <summary>
    /// Helper method to convert bounds to RectInt32 with scale adjustment
    /// </summary>
    /// <param name="bounds"></param>
    /// <param name="scale"></param>
    private RectInt32 GetRect(Windows.Foundation.Rect bounds, double scale)
    {
        return new RectInt32(
            _X: (int)Math.Round(bounds.X * scale),
            _Y: (int)Math.Round(bounds.Y * scale),
            _Width: (int)Math.Round(bounds.Width * scale),
            _Height: (int)Math.Round(bounds.Height * scale)
        );
    }

    /// <summary>
    /// Navigate to a page type using dependency injection for view instantiation
    /// </summary>
    /// <param name="pageType"></param>
    /// <param name="fallbackTitle"></param>
    private bool NavigateWithDI(Type pageType, string? fallbackTitle = null)
    {
        try
        {
            // Resolve the view from DI container
            var page = _serviceProvider.GetService(pageType);
            if (page == null)
            {
                _logger.LogError(
                    $"Failed to resolve view type: {pageType.Name}",
                    null,
                    "MainWindow"
                );
                return false;
            }

            SetContentPage((Page)page, fallbackTitle ?? GetFallbackTitle(pageType));
            _logger.LogInfo($"NavigateWithDI: Navigated to {pageType.Name}");

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                $"Navigation failed for {pageType.Name}: {ex.Message}",
                ex,
                "MainWindow"
            );
            return false;
        }
    }

    /// <summary>
    /// Handle navigation failures
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void ContentFrame_NavigationFailed(
        object sender,
        Microsoft.UI.Xaml.Navigation.NavigationFailedEventArgs e
    )
    {
        _logger.LogError(
            $"Navigation failed: {e.Exception?.Message}",
            e.Exception,
            "MainWindow"
        );
        e.Handled = true;

        // Try to resolve using DI as fallback
        if (e.SourcePageType != null)
        {
            NavigateWithDI(e.SourcePageType, GetFallbackTitle(e.SourcePageType));
        }
    }
}
