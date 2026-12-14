using System;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Contracts.ViewModels;
using MTM_Receiving_Application.Module_Scanner.Contracts;
using MTM_Receiving_Application.Module_Scanner.Models;
using MTM_Receiving_Application.Module_Shared.ViewModels;

namespace MTM_Receiving_Application.Module_Scanner.ViewModels;

/// <summary>
/// Main host ViewModel for the scanner module.
/// </summary>
public partial class ViewModel_Scanner_Main
    : ViewModel_Shared_Base,
        IViewModel_HeaderTitleProvider
{
    private readonly IService_ScannerNavigation _navigationService;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CurrentHeaderTitle))]
    public partial string CurrentPageTitle { get; set; } = "Scanner - Workbench";

    [ObservableProperty]
    public partial bool IsWorkbenchVisible { get; set; } = true;

    [ObservableProperty]
    public partial bool IsHistoryVisible { get; set; }

    [ObservableProperty]
    public partial bool IsSettingsVisible { get; set; }

    public string CurrentHeaderTitle => CurrentPageTitle;

    public ViewModel_Scanner_Main(
        IService_ScannerNavigation navigationService,
        IService_ErrorHandler errorHandler,
        IService_LoggingUtility logger,
        IService_Notification notificationService
    )
        : base(errorHandler, logger, notificationService)
    {
        ArgumentNullException.ThrowIfNull(navigationService);
        _navigationService = navigationService;
        Activate();
        UpdateVisiblePage();
    }

    /// <summary>Listens for module page changes while the hosting page is loaded.</summary>
    public void Activate()
    {
        _navigationService.PropertyChanged -= OnNavigationChanged;
        _navigationService.PropertyChanged += OnNavigationChanged;
    }

    /// <summary>Stops listening when the hosting page unloads.</summary>
    public void Deactivate()
    {
        _navigationService.PropertyChanged -= OnNavigationChanged;
    }

    private void OnNavigationChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(IService_ScannerNavigation.CurrentPage))
        {
            UpdateVisiblePage();
        }
    }

    private void UpdateVisiblePage()
    {
        IsWorkbenchVisible = _navigationService.CurrentPage == Enum_ScannerPage.Workbench;
        IsHistoryVisible = _navigationService.CurrentPage == Enum_ScannerPage.History;
        IsSettingsVisible = _navigationService.CurrentPage == Enum_ScannerPage.Settings;

        CurrentPageTitle = _navigationService.CurrentPage switch
        {
            Enum_ScannerPage.Workbench => "Scanner - Workbench",
            Enum_ScannerPage.History => "Scanner - History",
            Enum_ScannerPage.Settings => "Scanner - Settings",
            _ => "Scanner",
        };
    }

    /// <summary>Switches the module host to the Workbench page.</summary>
    [RelayCommand]
    private void ShowWorkbench() => _navigationService.ShowWorkbench();

    /// <summary>Switches the module host to the History page.</summary>
    [RelayCommand]
    private void ShowHistory() => _navigationService.ShowHistory();

    /// <summary>Switches the module host to the Settings page.</summary>
    [RelayCommand]
    private void ShowSettings() => _navigationService.ShowSettings();
}
