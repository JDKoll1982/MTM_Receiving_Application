using System;
using System.Runtime.CompilerServices;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using WinRT.Interop;

namespace MTM_Receiving_Application.Module_Core.Helpers.UI;

/// <summary>
/// Extension methods for WinUI 3 Window configuration
/// Provides simplified window sizing, positioning, and presenter configuration
/// </summary>
public static class Helper_WindowExtensions
{
    private static readonly string[] s_sharedWindowIconRelativePaths =
    [
        "MTMIcon.ico",
        "Assets\\MTMIcon.ico",
    ];

    /// <summary>
    /// Tracks windows that already have the activation-time icon re-apply hook attached so the
    /// hook is attached only once per window even if <see cref="ApplySharedIcon"/> is called
    /// more than once on the same window.
    /// </summary>
    private static readonly ConditionalWeakTable<Window, object> s_iconReapplyHookRegistry = new();

    /// <summary>
    /// Sets the window size
    /// </summary>
    /// <param name="window">The window to resize</param>
    /// <param name="width">Desired width in pixels</param>
    /// <param name="height">Desired height in pixels</param>
    public static void SetWindowSize(this Window window, int width, int height)
    {
        var appWindow = window.GetAppWindow();
        appWindow.Resize(window.GetScaledWindowSize(width, height));
    }

    /// <summary>
    /// Gets a DPI-aware window size for the current window.
    /// </summary>
    /// <param name="window">The window to measure.</param>
    /// <param name="width">Desired logical width.</param>
    /// <param name="height">Desired logical height.</param>
    /// <returns>A physical pixel size adjusted for the current rasterization scale.</returns>
    public static Windows.Graphics.SizeInt32 GetScaledWindowSize(
        this Window window,
        int width,
        int height
    )
    {
        var scale = GetWindowScale(window);

        return new Windows.Graphics.SizeInt32(
            (int)Math.Round(width * scale),
            (int)Math.Round(height * scale)
        );
    }

    /// <summary>
    /// Centers the window on the primary display
    /// </summary>
    /// <param name="window">The window to center</param>
    public static void CenterOnScreen(this Window window)
    {
        var appWindow = window.GetAppWindow();
        var displayArea = DisplayArea.Primary;
        var workArea = displayArea.WorkArea;

        var x = (workArea.Width - appWindow.Size.Width) / 2;
        var y = (workArea.Height - appWindow.Size.Height) / 2;

        appWindow.Move(new Windows.Graphics.PointInt32(x, y));
    }

    /// <summary>
    /// Maximizes the window so it fills the work area of its display while keeping the
    /// title bar and taskbar accessible.
    /// </summary>
    /// <param name="window">The window to maximize</param>
    public static void Maximize(this Window window)
    {
        ArgumentNullException.ThrowIfNull(window);

        var appWindow = window.GetAppWindow();

        if (appWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.Maximize();
        }
    }

    /// <summary>
    /// Configures the window as non-resizable (fixed size)
    /// </summary>
    /// <param name="window">The window to configure</param>
    /// <param name="disableMaximize">Whether to disable maximize button</param>
    /// <param name="disableMinimize">Whether to disable minimize button</param>
    public static void SetFixedSize(
        this Window window,
        bool disableMaximize = true,
        bool disableMinimize = true
    )
    {
        var appWindow = window.GetAppWindow();

        if (appWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.IsResizable = false;
            presenter.IsMaximizable = !disableMaximize;
            presenter.IsMinimizable = !disableMinimize;
        }
    }

    /// <summary>
    /// Hides the title bar icon and system menu
    /// </summary>
    /// <param name="window">The window to configure</param>
    public static void HideTitleBarIcon(this Window window)
    {
        var appWindow = window.GetAppWindow();
        var titleBar = appWindow.TitleBar;
        titleBar.IconShowOptions = IconShowOptions.HideIconAndSystemMenu;
    }

    /// <summary>
    /// Applies the shared application icon to a top-level window so the taskbar and window
    /// frame use the same icon in packaged and unpackaged runs.
    /// </summary>
    /// <param name="window">The window to configure.</param>
    /// <param name="logger">Optional logger for diagnostic output.</param>
    public static void ApplySharedIcon(this Window window, IService_LoggingUtility? logger = null)
    {
        ArgumentNullException.ThrowIfNull(window);

        var iconPath = ResolveSharedWindowIconPath();
        if (iconPath is null)
        {
            logger?.LogWarning(
                $"Shared window icon was not found in any expected location under '{AppContext.BaseDirectory}'.",
                nameof(Helper_WindowExtensions)
            );
            return;
        }

        try
        {
            window.GetAppWindow().SetIcon(iconPath);
        }
        catch (Exception ex)
        {
            logger?.LogError(
                $"Failed to apply the shared window icon from '{iconPath}'.",
                ex,
                nameof(Helper_WindowExtensions)
            );
        }

        // AppWindow.SetIcon can be overwritten while the window is first shown or while the
        // custom title bar is applied (e.g. windows created hidden during startup, like the main
        // window). Re-apply the icon once on the first activation and again after the activation
        // turn completes so every window keeps the app icon on the taskbar, matching the splash.
        if (!s_iconReapplyHookRegistry.TryGetValue(window, out _))
        {
            s_iconReapplyHookRegistry.Add(window, new object());
            window.Activated += Window_Activated_ReapplySharedIcon;
        }
    }

    private static void Window_Activated_ReapplySharedIcon(
        object sender,
        WindowActivatedEventArgs args
    )
    {
        if (args.WindowActivationState == WindowActivationState.Deactivated)
        {
            return;
        }

        if (sender is not Window window)
        {
            return;
        }

        window.Activated -= Window_Activated_ReapplySharedIcon;

        ApplySharedWindowIcon(window);

        if (
            window.DispatcherQueue?.TryEnqueue(
                Microsoft.UI.Dispatching.DispatcherQueuePriority.Low,
                () => ApplySharedWindowIcon(window)
            ) != true
        )
        {
            ApplySharedWindowIcon(window);
        }
    }

    private static void ApplySharedWindowIcon(Window window)
    {
        try
        {
            var iconPath = ResolveSharedWindowIconPath();
            if (iconPath is not null)
            {
                window.GetAppWindow().SetIcon(iconPath);
            }
        }
        catch
        {
            // Best-effort re-apply. The initial ApplySharedIcon call already logged any
            // configuration problems.
        }
    }

    private static string? ResolveSharedWindowIconPath()
    {
        foreach (var relativePath in s_sharedWindowIconRelativePaths)
        {
            var candidatePath = System.IO.Path.Combine(AppContext.BaseDirectory, relativePath);
            if (System.IO.File.Exists(candidatePath))
            {
                return candidatePath;
            }
        }

        return null;
    }

    /// <summary>
    /// Extends content into the title bar area (custom title bar)
    /// </summary>
    /// <param name="window">The window to configure</param>
    /// <param name="customTitleBarElement">Optional custom title bar element</param>
    public static void UseCustomTitleBar(
        this Window window,
        UIElement? customTitleBarElement = null
    )
    {
        window.ExtendsContentIntoTitleBar = true;
        window.SetTitleBar(customTitleBarElement);
    }

    /// <summary>
    /// Makes the title bar transparent (for splash screens)
    /// </summary>
    /// <param name="window">The window to configure</param>
    public static void MakeTitleBarTransparent(this Window window)
    {
        var appWindow = window.GetAppWindow();
        var titleBar = appWindow.TitleBar;

        var presenter = appWindow.Presenter;

        titleBar.ButtonBackgroundColor = Microsoft.UI.Colors.Transparent;
        titleBar.ButtonInactiveBackgroundColor = Microsoft.UI.Colors.Transparent;
        titleBar.ButtonInactiveForegroundColor = Microsoft.UI.Colors.Transparent;
        titleBar.ButtonHoverBackgroundColor = Microsoft.UI.Colors.Transparent;
        titleBar.ButtonHoverForegroundColor = Microsoft.UI.Colors.Transparent;
        titleBar.ButtonPressedBackgroundColor = Microsoft.UI.Colors.Transparent;
        titleBar.ButtonPressedForegroundColor = Microsoft.UI.Colors.Transparent;
    }

    /// <summary>
    /// Brings the window to the front of the Z-order
    /// </summary>
    /// <param name="window">The window to bring to front</param>
    public static void BringToFront(this Window window)
    {
        var appWindow = window.GetAppWindow();
        appWindow.MoveInZOrderAtTop();
    }

    /// <summary>
    /// Sets whether the window should stay above other windows
    /// </summary>
    /// <param name="window">The window to configure</param>
    /// <param name="isAlwaysOnTop">True to keep the window on top</param>
    public static void SetAlwaysOnTop(this Window window, bool isAlwaysOnTop)
    {
        var appWindow = window.GetAppWindow();

        if (appWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.IsAlwaysOnTop = isAlwaysOnTop;
        }
    }

    /// <summary>
    /// Gets the AppWindow from a WinUI 3 Window
    /// </summary>
    /// <param name="window"></param>
    private static AppWindow GetAppWindow(this Window window)
    {
        var hWnd = WindowNative.GetWindowHandle(window);
        var windowId = Microsoft.UI.Win32Interop.GetWindowIdFromWindow(hWnd);
        return AppWindow.GetFromWindowId(windowId);
    }

    private static double GetWindowScale(Window window)
    {
        if (window.Content is FrameworkElement contentElement && contentElement.XamlRoot != null)
        {
            return contentElement.XamlRoot.RasterizationScale;
        }

        return 1.0;
    }
}
