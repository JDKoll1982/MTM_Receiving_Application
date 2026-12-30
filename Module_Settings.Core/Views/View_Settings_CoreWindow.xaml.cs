using System;
using System.Linq;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Helpers.UI;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;
using MTM_Receiving_Application.Module_Settings.Core.ViewModels;

namespace MTM_Receiving_Application.Module_Settings.Core.Views;

/// <summary>
/// Core Settings window shell.
/// </summary>
public sealed partial class View_Settings_CoreWindow : Window, ISettingsNavigationHost
{
    // Static reference to allow child pages to access this window
    private static View_Settings_CoreWindow? s_instance;
    private static ISettingsNavigationHost? s_activeHost;

    public ViewModel_SettingsWindow? ViewModel { get; }
    private bool _hasSetTitleBarDragRegion;
    private bool _isHandlingSelectionChanged;
    private readonly IServiceProvider _serviceProvider;
    private readonly IService_LoggingUtility _logger;
    private Type? _currentNestedSettingsPageType;

    public View_Settings_CoreWindow(
        ViewModel_SettingsWindow viewModel,
        IServiceProvider serviceProvider
    )
    {
        InitializeComponent();
        s_instance = this;
        SetActiveHost(this);
        Closed += (_, _) =>
        {
            if (ReferenceEquals(s_instance, this))
            {
                s_instance = null;
            }

            if (ReferenceEquals(s_activeHost, this))
            {
                s_activeHost = null;
            }
        };

        if (
            Content is FrameworkElement settingsContent
            && App.MainWindow?.Content is FrameworkElement mainContent
        )
        {
            settingsContent.RequestedTheme = mainContent.RequestedTheme;
        }

        ViewModel = viewModel;
        _serviceProvider = serviceProvider;
        _logger = serviceProvider.GetRequiredService<IService_LoggingUtility>();

        _logger.LogInfo("View_Settings_CoreWindow initialized", "Settings.CoreWindow");
        this.ApplySharedIcon(_logger);

        SettingsFrame.Navigated += OnSettingsFrameNavigated;

        Title = ViewModel.Title;
        WindowHelper_WindowSizeAndStartupLocation.SetWindowSize(this, 1400, 900);

        // Open maximized; the size set above defines the size restored on un-maximize.
        this.Maximize();

        ConfigureTitleBar();
        Activated += OnWindowActivated;
        UpdateTitleBarColors();

        // Subscribe to theme changes to update title bar colors
        if (Content is FrameworkElement contentElement)
        {
            contentElement.ActualThemeChanged += (s, e) => UpdateTitleBarColors();
        }

        SettingsNavView.SelectedItem = SettingsNavView.MenuItems[0];
        NavigateToCoreHub();
        SetHeader(
            "Configuration",
            "Manage core system defaults, users, and infrastructure settings."
        );
        UpdateHeaderActions();
    }

    private async void OnHelpClick(object sender, RoutedEventArgs e)
    {
        var helpService = App.GetService<IService_Help>();
        var pageType = SettingsFrame.Content?.GetType() ?? _currentNestedSettingsPageType;

        Model_HelpContent content;
        if (pageType is null)
        {
            content = new Model_HelpContent
            {
                Key = "Settings.General",
                Title = "Settings",
                Content =
                    "Browse settings by module using the left navigation. Each page applies changes when you navigate away or use its save action.",
            };
        }
        else
        {
            var (title, description) = GetPageHeader(pageType);
            content = new Model_HelpContent
            {
                Key = $"Settings.{pageType.Name}",
                Title = string.IsNullOrWhiteSpace(title) ? "Settings" : title,
                Content =
                    (string.IsNullOrWhiteSpace(description)
                        ? "Configure this settings page."
                        : description)
                    + "\n\n"
                    + "• Changes made here are saved when you leave the page or use the page's save action.\n"
                    + "• Use Back or the module list on the left to move between pages.\n"
                    + "• Some settings are user-specific; others apply to all users.",
            };
        }

        await helpService.ShowHelpAsync(content, Content?.XamlRoot);
    }

    /// <summary>
    /// Gets the current instance of the CoreWindow for use by child pages/NavigationHubs.
    /// </summary>
    public static View_Settings_CoreWindow? GetInstance() => s_instance;

    public static ISettingsNavigationHost? GetActiveHost() => s_instance ?? s_activeHost;

    public static void SetActiveHost(ISettingsNavigationHost? host)
    {
        s_activeHost = host;
    }

    public FrameworkElement? GetContentRoot() => Content as FrameworkElement;

    public Window? GetHostWindow() => this;

    public bool NavigateToPage(Type pageType)
    {
        ArgumentNullException.ThrowIfNull(pageType);

        var targetTag = GetSettingsTagForPageType(pageType);
        if (string.IsNullOrWhiteSpace(targetTag))
        {
            _logger.LogWarning(
                $"No settings module tag found for page type {pageType.Name}",
                "Settings.Navigation"
            );
            return false;
        }

        SetSelectedSettingsTag(targetTag);

        if (IsHubPageType(pageType))
        {
            return NavigateToSettingsTag(targetTag);
        }

        if (ActivatorUtilities.CreateInstance(_serviceProvider, pageType) is not Page page)
        {
            _logger.LogError(
                $"Failed to create settings page instance for {pageType.Name}",
                null,
                "Settings.Navigation"
            );
            return false;
        }

        SettingsFrame.Content = page;
        UpdateHeaderForPageType(pageType);
        return true;
    }

    private void OnSettingsFrameNavigated(
        object sender,
        Microsoft.UI.Xaml.Navigation.NavigationEventArgs e
    )
    {
        _logger.LogInfo("Frame navigation event triggered", "Settings.Navigation");
        UpdateHeaderForCurrentPage();
        UpdateHeaderActions();
    }

    /// <summary>
    /// Updates the header title and description based on the currently displayed page in the SettingsFrame.
    /// This is called automatically when navigating via the Frame.Navigate() event, but must be called manually
    /// when navigating directly via frame.Content assignment (as with DI-based navigation).
    /// </summary>
    public void UpdateHeaderForCurrentPage()
    {
        if (SettingsFrame.Content is null)
        {
            return;
        }

        var pageType = SettingsFrame.Content.GetType();
        _currentNestedSettingsPageType = pageType;
        var pageName = pageType.Name;

        // Extract friendly name from class name (e.g., "View_Settings_Receiving_Defaults" → "Receiving Defaults")
        var friendlyName = ExtractFriendlyPageName(pageName);
        if (string.IsNullOrEmpty(friendlyName))
        {
            return;
        }

        // Get page-specific header based on type
        var (title, description) = GetPageHeader(pageType);
        if (!string.IsNullOrEmpty(title))
        {
            SetHeader(title, description);
        }
    }

    /// <summary>
    /// Updates the header for a specific page type. Used by NavigationHubs to tell CoreWindow
    /// which child page is currently being displayed (since the SettingsFrame contains the NavigationHub,
    /// not the actual child page).
    /// </summary>
    /// <param name="pageType"></param>
    public void UpdateHeaderForPageType(Type pageType)
    {
        if (pageType is null)
        {
            _logger.LogWarning(
                "UpdateHeaderForPageType called with null pageType",
                "Settings.Navigation"
            );
            return;
        }

        _currentNestedSettingsPageType = pageType;
        _logger.LogInfo(
            $"UpdateHeaderForPageType called with: {pageType.Name} (Full: {pageType.FullName})",
            "Settings.Navigation"
        );

        var (title, description) = GetPageHeader(pageType);

        if (!string.IsNullOrEmpty(title))
        {
            _logger.LogInfo(
                $"Header mapping found - Title: '{title}', Description: '{description}'",
                "Settings.Navigation"
            );
            SetHeader(title, description);
            _logger.LogInfo($"SetHeader called with: {title}", "Settings.Navigation");
        }
        else
        {
            _logger.LogWarning(
                $"NO HEADER MAPPING FOUND for page type: {pageType.Name} (Full: {pageType.FullName})",
                "Settings.Navigation"
            );
        }

        UpdateHeaderActions();
    }

    /// <summary>
    /// Gets the header title and description for a specific page type.
    /// </summary>
    /// <param name="pageType"></param>
    public static (string Title, string Description) GetPageHeader(Type pageType)
    {
        return pageType.Name switch
        {
            // Receiving Settings Pages
            "View_Settings_Receiving_EntryDefaults" => (
                "Entry Defaults",
                "Set the baseline location and other entry-start defaults used by Receiving."
            ),
            "View_Settings_Receiving_ValidationRules" => (
                "Validation Rules",
                "Control required fields, warnings, and threshold rules applied during Receiving."
            ),
            "View_Settings_Receiving_PartFormatting" => (
                "Part Formatting",
                "Configure receiving part-number padding rules and test part normalization behavior."
            ),
            "View_Settings_Receiving_WorkflowDefaults" => (
                "Workflow Defaults",
                "Configure startup mode, review defaults, and developer-only workflow options."
            ),
            "View_Settings_Receiving_KeyboardShortcuts" => (
                "Keyboard Shortcuts",
                "Configure the Receiving workflow shortcuts and the simple navigation toggle."
            ),
            "View_Settings_Receiving_LabelPaths" => (
                "Label Files",
                "Configure the LabelView template paths used by Receiving workflow label buttons."
            ),
            "View_Settings_Receiving_CategoryHub" => (
                "Receiving Settings",
                "Manage Receiving settings by category."
            ),

            // Dunnage Settings Pages
            "View_Settings_Dunnage_PersonalDefaults" => (
                "Personal Defaults",
                "Manage your default Non-Inventoried Labels location, preferred thumbnail size, and image preference order."
            ),
            "View_Settings_Dunnage_ImageAssets" => (
                "Image Assets",
                "Configure the shared Non-Inventoried Labels image folder and the file size limit used for image imports."
            ),
            "View_Settings_Dunnage_ImagePresentation" => (
                "Image Presentation",
                "Control the global Non-Inventoried Labels image display options and visual source priority."
            ),
            "View_Settings_Dunnage_WorkflowVisuals" => (
                "Workflow Visuals",
                "Control when Non-Inventoried Labels images appear during the workflow and how missing images should fall back."
            ),
            "View_Settings_Dunnage_KeyboardShortcuts" => (
                "Keyboard Shortcuts",
                "Configure the Non-Inventoried Labels workflow shortcuts and the simple navigation toggle."
            ),
            "View_Settings_Dunnage_LabelPaths" => (
                "Label Files",
                "Configure the LabelView template path used for non-inventoried labels."
            ),
            "View_Settings_Dunnage_WaitlistNames" => (
                "Waitlist Names",
                "Choose which dunnage parts appear on waitlist surfaces and edit their waitlist names."
            ),
            "View_Settings_Dunnage_CategoryHub" => (
                "Non-Inventoried Labels Settings",
                "Manage Non-Inventoried Labels settings by category."
            ),

            // Reporting Settings Pages
            "View_Settings_Reporting_SettingsOverview" => (
                "Reporting Settings",
                "Review the current Reporting configuration and jump to common sections."
            ),
            "View_Settings_Reporting_FileIO" => (
                "File I/O Settings",
                "Configure file export options and output locations."
            ),
            "View_Settings_Reporting_Csv" => (
                "Data Export Settings",
                "Configure data export format and options."
            ),
            "View_Settings_Reporting_EmailUx" => (
                "Email Settings",
                "Configure email delivery and formatting options."
            ),
            "View_Settings_Reporting_BusinessRules" => (
                "Business Rules",
                "Define business rules for report generation."
            ),
            "View_Settings_Reporting_Permissions" => (
                "Permissions",
                "Manage user permissions for reporting features."
            ),
            "View_Settings_Reporting_NavigationHub" => (
                "Reporting Settings",
                "Reporting settings are not currently implemented."
            ),
            "View_Settings_Reporting_PdfOutput" => (
                "Report PDF Output",
                "Choose the folder Save PDF writes the end-of-day report into."
            ),

            // Volvo Settings Pages
            "View_Settings_Volvo_PartCatalog" => (
                "Part Catalog",
                "Manage Volvo part master data, import catalog rows, and launch part maintenance actions."
            ),
            "View_Settings_Volvo_LabelPaths" => (
                "Label Files",
                "Configure the LabelView template path used for Volvo labels."
            ),
            "View_Settings_Volvo_NavigationHub" => (
                "Volvo Settings",
                "Open the active Volvo settings surface."
            ),

            // Core Settings Pages
            "View_Settings_CoreNavigationHub" => (
                "Configuration",
                "Manage core system defaults, users, and infrastructure settings."
            ),
            "View_Settings_System" => (
                "System Settings",
                "Configure core system settings and defaults."
            ),
            "View_Settings_Users" => ("User Management", "Manage application users and accounts."),
            "View_Settings_Theme" => (
                "Theme Settings",
                "Configure application appearance and theme."
            ),
            "View_Settings_SearchPreferences" => (
                "Search Preferences",
                "Choose the character that separates multiple search terms in find-anything search boxes."
            ),
            "View_Settings_DatabaseConfig" => (
                "Database Config",
                "Choose the MySQL database the application connects to and run the reference-data sync tool."
            ),
            "View_Settings_SharedPaths" => (
                "Shared Paths",
                "Configure shared file paths and locations."
            ),
            "View_Settings_LabelViewExecutable" => (
                "LabelView",
                "Configure the LabelView executable path used when opening label template files."
            ),
            "View_Settings_MaterialAvailabilityBoardFields" => (
                "Material Availability Fields",
                "Control which work-order details are shown in the Material Availability dialog and print output."
            ),
            "View_Settings_LotMarking" => (
                "Heat / Lot Management",
                "Give every heat number and supplier a permanent shape and color, and choose which parts receive markings."
            ),
            "View_Settings_ScannerAccess" => (
                "Transaction Assistant Access",
                "Choose which users may open the Transaction Assistant module. This allow-list applies to every workstation."
            ),
            "View_Settings_Printing" => (
                "Printing",
                "Choose the printer each print type uses, and test print one page to prove the device and its media."
            ),
            "View_WorkflowScreenshots_Settings" => (
                "Workflow Screenshots",
                "Capture tutorial screenshots during a workflow and configure hotkeys and output paths."
            ),

            _ => (string.Empty, string.Empty),
        };
    }

    /// <summary>
    /// Extracts a friendly page name from a View class name.
    /// E.g., "View_Settings_Receiving_Defaults" → "Receiving Defaults"
    /// </summary>
    /// <param name="className"></param>
    private static string ExtractFriendlyPageName(string className)
    {
        // Remove "View_Settings_" prefix
        if (className.StartsWith("View_Settings_", StringComparison.Ordinal))
        {
            className = className.Substring("View_Settings_".Length);
        }
        else if (className.StartsWith("View_", StringComparison.Ordinal))
        {
            className = className.Substring("View_".Length);
        }

        // Replace underscores with spaces
        return className.Replace("_", " ");
    }

    private void UpdateHeaderActions()
    {
        var selectedTag = (SettingsNavView.SelectedItem as NavigationViewItem)?.Tag?.ToString();
        if (
            TryGetModuleContext(selectedTag, out var moduleNamespacePrefix, out var hubViewType)
            is false
        )
        {
            SettingsNavView.IsBackEnabled = false;
            return;
        }

        if (hubViewType is null)
        {
            SettingsNavView.IsBackEnabled = false;
            return;
        }

        var activePageType = _currentNestedSettingsPageType ?? SettingsFrame.Content?.GetType();
        if (activePageType is null)
        {
            SettingsNavView.IsBackEnabled = false;
            return;
        }

        if (activePageType == hubViewType)
        {
            SettingsNavView.IsBackEnabled = false;
            return;
        }

        SettingsNavView.IsBackEnabled =
            activePageType.Namespace?.StartsWith(moduleNamespacePrefix, StringComparison.Ordinal)
            == true;
    }

    public static bool TryGetModuleContext(
        string? selectedTag,
        out string moduleNamespacePrefix,
        out Type? hubViewType
    )
    {
        moduleNamespacePrefix = string.Empty;
        hubViewType = null;

        if (string.IsNullOrWhiteSpace(selectedTag))
        {
            return false;
        }

        switch (selectedTag)
        {
            case "ReceivingSettingsHub":
                moduleNamespacePrefix = "MTM_Receiving_Application.Module_Settings.Receiving.Views";
                hubViewType =
                    typeof(Module_Settings.Receiving.Views.View_Settings_Receiving_CategoryHub);
                return true;
            case "DunnageSettingsHub":
                moduleNamespacePrefix = "MTM_Receiving_Application.Module_Settings.Dunnage.Views";
                hubViewType =
                    typeof(Module_Settings.Dunnage.Views.View_Settings_Dunnage_CategoryHub);
                return true;
            case "ReportingSettingsHub":
                moduleNamespacePrefix = "MTM_Receiving_Application.Module_Settings.Reporting.Views";
                hubViewType =
                    typeof(Module_Settings.Reporting.Views.View_Settings_Reporting_NavigationHub);
                return true;
            case "VolvoSettingsHub":
                moduleNamespacePrefix = "MTM_Receiving_Application.Module_Settings.Volvo.Views";
                hubViewType = typeof(Module_Settings.Volvo.Views.View_Settings_Volvo_NavigationHub);
                return true;
            default:
                return false;
        }
    }

    private void OnBackRequested(NavigationView sender, NavigationViewBackRequestedEventArgs args)
    {
        NavigateBackToHub();
    }

    private void NavigateBackToHub()
    {
        _logger.LogInfo("Settings back requested", "Settings.Navigation");
        var selectedTag = (SettingsNavView.SelectedItem as NavigationViewItem)?.Tag?.ToString();
        if (!TryGetModuleContext(selectedTag, out _, out var hubViewType) || hubViewType is null)
        {
            _logger.LogWarning(
                $"Failed to navigate back: Invalid module context for {selectedTag}",
                "Settings.Navigation"
            );
            return;
        }

        // Avoid walking the back stack which can transiently null `Content`.
        // Instead, replace the content with the hub page for the currently selected module.
        SettingsFrame.Content = _serviceProvider.GetRequiredService(hubViewType);
        _currentNestedSettingsPageType = hubViewType;
        _logger.LogInfo($"Navigated back to hub: {selectedTag}", "Settings.Navigation");
        UpdateHeaderActions();
    }

    private void NavigateToCoreHub()
    {
        _logger.LogInfo("Navigating to Core Hub", "Settings.Navigation");
        SettingsFrame.Content =
            _serviceProvider.GetRequiredService<View_Settings_CoreNavigationHub>();
        _currentNestedSettingsPageType = typeof(View_Settings_CoreNavigationHub);
    }

    private void OnWindowActivated(object sender, WindowActivatedEventArgs args)
    {
        if (
            args.WindowActivationState != WindowActivationState.Deactivated
            && !_hasSetTitleBarDragRegion
        )
        {
            _hasSetTitleBarDragRegion = true;
            SetTitleBarDragRegion();
        }
    }

    private void ConfigureTitleBar()
    {
        try
        {
            if (AppWindow.TitleBar != null)
            {
                AppWindow.TitleBar.ExtendsContentIntoTitleBar = true;
                AppWindow.TitleBar.PreferredHeightOption = Microsoft
                    .UI
                    .Windowing
                    .TitleBarHeightOption
                    .Tall;

                var transparentColor = Windows.UI.Color.FromArgb(0, 0, 0, 0);
                AppWindow.TitleBar.ButtonBackgroundColor = transparentColor;
                AppWindow.TitleBar.ButtonInactiveBackgroundColor = transparentColor;

                // Set button foreground colors based on current theme
                UpdateTitleBarColors();
            }

            if (AppTitleBar != null)
            {
                SetTitleBar(AppTitleBar);
            }
        }
        catch
        {
            // Ignore title bar customization errors
        }
    }

    /// <summary>
    /// Updates title bar button colors based on the current theme.
    /// Called during initialization and when theme changes.
    /// </summary>
    private void UpdateTitleBarColors()
    {
        if (AppWindow.TitleBar is null)
        {
            return;
        }

        // Determine if we're in light or dark mode
        var isDarkMode =
            (Content as FrameworkElement)?.ActualTheme == Microsoft.UI.Xaml.ElementTheme.Dark;

        if (isDarkMode)
        {
            // Dark mode - use light/white buttons
            var foregroundColor = Windows.UI.Color.FromArgb(255, 255, 255, 255);
            AppWindow.TitleBar.ButtonForegroundColor = foregroundColor;
            AppWindow.TitleBar.ButtonHoverForegroundColor = foregroundColor;
            AppWindow.TitleBar.ButtonPressedForegroundColor = foregroundColor;
            AppWindow.TitleBar.ButtonInactiveForegroundColor = Windows.UI.Color.FromArgb(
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
            AppWindow.TitleBar.ButtonForegroundColor = foregroundColor;
            AppWindow.TitleBar.ButtonHoverForegroundColor = foregroundColor;
            AppWindow.TitleBar.ButtonPressedForegroundColor = foregroundColor;
            AppWindow.TitleBar.ButtonInactiveForegroundColor = Windows.UI.Color.FromArgb(
                255,
                96,
                96,
                96
            );
        }
    }

    private void SetTitleBarDragRegion()
    {
        try
        {
            if (AppWindow.TitleBar is not null && AppTitleBar?.XamlRoot is not null)
            {
                var scale = AppTitleBar.XamlRoot.RasterizationScale;
                var titleBarHeight = (int)(AppTitleBar.ActualHeight * scale);

                var dragRect = new Windows.Graphics.RectInt32
                {
                    X = 0,
                    Y = 0,
                    Width = (int)(AppTitleBar.ActualWidth * scale),
                    Height = titleBarHeight,
                };

                AppWindow.TitleBar.SetDragRectangles(new[] { dragRect });
            }
        }
        catch
        {
            // Ignore drag region setup errors
        }
    }

    private void OnSelectionChanged(
        NavigationView sender,
        NavigationViewSelectionChangedEventArgs args
    )
    {
        if (_isHandlingSelectionChanged)
        {
            return;
        }

        _isHandlingSelectionChanged = true;
        try
        {
            if (args.SelectedItem is NavigationViewItem item)
            {
                var selectedModule = item.Tag?.ToString() ?? "Unknown";
                _logger.LogInfo(
                    $"Navigation selection changed to: {selectedModule}",
                    "Settings.Navigation"
                );

                NavigateToSettingsTag(item.Tag?.ToString());
            }
        }
        finally
        {
            _isHandlingSelectionChanged = false;
        }
    }

    private bool NavigateToSettingsTag(string? selectedTag)
    {
        switch (selectedTag)
        {
            case "CoreSettingsHub":
                SettingsFrame.Content =
                    _serviceProvider.GetRequiredService<View_Settings_CoreNavigationHub>();
                _currentNestedSettingsPageType = typeof(View_Settings_CoreNavigationHub);
                SetHeader(
                    "Configuration",
                    "Manage core system defaults, users, and infrastructure settings."
                );
                UpdateHeaderActions();
                return true;
            case "ReceivingSettingsHub":
                SettingsFrame.Content =
                    _serviceProvider.GetRequiredService<Module_Settings.Receiving.Views.View_Settings_Receiving_CategoryHub>();
                _currentNestedSettingsPageType =
                    typeof(Module_Settings.Receiving.Views.View_Settings_Receiving_CategoryHub);
                SetHeader("Receiving Settings", "Manage Receiving settings by category.");
                UpdateHeaderActions();
                return true;
            case "DunnageSettingsHub":
                SettingsFrame.Content =
                    _serviceProvider.GetRequiredService<Module_Settings.Dunnage.Views.View_Settings_Dunnage_CategoryHub>();
                _currentNestedSettingsPageType =
                    typeof(Module_Settings.Dunnage.Views.View_Settings_Dunnage_CategoryHub);
                SetHeader("Non-Inventoried Labels Settings", "Manage Non-Inventoried Labels settings by category.");
                UpdateHeaderActions();
                return true;
            case "ReportingSettingsHub":
                SettingsFrame.Content =
                    _serviceProvider.GetRequiredService<Module_Settings.Reporting.Views.View_Settings_Reporting_NavigationHub>();
                _currentNestedSettingsPageType =
                    typeof(Module_Settings.Reporting.Views.View_Settings_Reporting_NavigationHub);
                SetHeader(
                    "Reporting Settings",
                    "Reporting settings are not currently implemented."
                );
                UpdateHeaderActions();
                return true;
            case "VolvoSettingsHub":
                SettingsFrame.Content =
                    _serviceProvider.GetRequiredService<Module_Settings.Volvo.Views.View_Settings_Volvo_PartCatalog>();
                _currentNestedSettingsPageType =
                    typeof(Module_Settings.Volvo.Views.View_Settings_Volvo_PartCatalog);
                SetHeader(
                    "Part Catalog",
                    "Manage Volvo part master data, import catalog rows, and launch part maintenance actions."
                );
                UpdateHeaderActions();
                return true;
            default:
                return false;
        }
    }

    private void SetSelectedSettingsTag(string selectedTag)
    {
        var targetItem = SettingsNavView
            .MenuItems.OfType<NavigationViewItem>()
            .FirstOrDefault(item =>
                string.Equals(item.Tag?.ToString(), selectedTag, StringComparison.Ordinal)
            );

        if (targetItem is null)
        {
            return;
        }

        try
        {
            _isHandlingSelectionChanged = true;
            SettingsNavView.SelectedItem = targetItem;
        }
        finally
        {
            _isHandlingSelectionChanged = false;
        }
    }

    public static bool IsHubPageType(Type pageType)
    {
        return pageType == typeof(View_Settings_CoreNavigationHub)
            || pageType
                == typeof(Module_Settings.Receiving.Views.View_Settings_Receiving_CategoryHub)
            || pageType == typeof(Module_Settings.Dunnage.Views.View_Settings_Dunnage_CategoryHub)
            || pageType
                == typeof(Module_Settings.Reporting.Views.View_Settings_Reporting_NavigationHub)
            || pageType == typeof(Module_Settings.Volvo.Views.View_Settings_Volvo_NavigationHub);
    }

    public static string? GetSettingsTagForPageType(Type pageType)
    {
        if (pageType.Namespace == typeof(View_Settings_CoreNavigationHub).Namespace)
        {
            return "CoreSettingsHub";
        }

        if (
            pageType.Namespace
            == typeof(Module_Settings.Receiving.Views.View_Settings_Receiving_NavigationHub).Namespace
        )
        {
            return "ReceivingSettingsHub";
        }

        if (
            pageType.Namespace
            == typeof(Module_Settings.Dunnage.Views.View_Settings_Dunnage_NavigationHub).Namespace
        )
        {
            return "DunnageSettingsHub";
        }

        if (
            pageType.Namespace
            == typeof(Module_Settings.Reporting.Views.View_Settings_Reporting_NavigationHub).Namespace
        )
        {
            return "ReportingSettingsHub";
        }

        if (
            pageType.Namespace
            == typeof(Module_Settings.Volvo.Views.View_Settings_Volvo_NavigationHub).Namespace
        )
        {
            return "VolvoSettingsHub";
        }

        return null;
    }

    private void SetHeader(string title, string description)
    {
        HeaderTitleText.Text = title;
        HeaderDescriptionText.Text = description;
    }
}
