using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Contracts.ViewModels;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_Shared.ViewModels;

namespace MTM_Receiving_Application.Module_LabelPrinting.ViewModels;

/// <summary>
/// The shell for the Other Labels hub: a square-card picker that hosts each label's own page.
/// </summary>
public partial class ViewModel_LabelPrinting_OtherLabels
    : ViewModel_Shared_Base,
        IViewModel_HeaderTitleProvider
{
    private const string HubTitle = "Other Labels";

    private const string RackLabelKey = "RackLabel";

    private const string HomeLocationLabelKey = "HomeLocation";

    private const string HomeAndDieLocationTitle = "MTM Home / Die Location Labels";

    private readonly IService_HeaderBackNavigation _headerBackNavigation;

    /// <summary>Creates the hub shell.</summary>
    /// <param name="headerBackNavigation">The shared header's back action.</param>
    /// <param name="errorHandler">The shared error handler.</param>
    /// <param name="logger">The application log.</param>
    /// <param name="notificationService">The shared notification service.</param>
    public ViewModel_LabelPrinting_OtherLabels(
        IService_HeaderBackNavigation headerBackNavigation,
        IService_ErrorHandler errorHandler,
        IService_LoggingUtility logger,
        IService_Notification notificationService
    )
        : base(errorHandler, logger, notificationService)
    {
        _headerBackNavigation =
            headerBackNavigation ?? throw new ArgumentNullException(nameof(headerBackNavigation));
    }

    /// <summary>The label cards offered on the hub, in the order they are shown.</summary>
    public IReadOnlyList<Model_OtherLabelCard> Cards { get; } =
        (Model_OtherLabelCard[])[
            new Model_OtherLabelCard(RackLabelKey, "MTM Rack Label"),
            new Model_OtherLabelCard(HomeLocationLabelKey, HomeAndDieLocationTitle),
        ];

    /// <summary>The title the shell header shows for the active hub or label page.</summary>
    public string CurrentHeaderTitle => CurrentTitle;

    /// <summary>The title the shell header shows for the active hub or label page.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CurrentHeaderTitle))]
    public partial string CurrentTitle { get; set; } = HubTitle;

    /// <summary>True while the square-card hub is the visible content.</summary>
    [ObservableProperty]
    public partial bool IsHubVisible { get; set; } = true;

    /// <summary>True while the rack label page is the visible content.</summary>
    [ObservableProperty]
    public partial bool IsRackLabelVisible { get; set; }

    /// <summary>True while the home location label page is the visible content.</summary>
    [ObservableProperty]
    public partial bool IsHomeLocationVisible { get; set; }

    /// <summary>Opens the page for one card; an unknown key returns to the hub.</summary>
    /// <param name="key">The card's stable key.</param>
    public void NavigateToLabel(string key)
    {
        if (string.Equals(key, RackLabelKey, StringComparison.Ordinal))
        {
            ShowLabelPage("MTM Rack Label", () => IsRackLabelVisible = true);
            _logger.LogInfo("Opened the MTM Rack Label page.");
            return;
        }

        if (string.Equals(key, HomeLocationLabelKey, StringComparison.Ordinal))
        {
            ShowLabelPage(HomeAndDieLocationTitle, () => IsHomeLocationVisible = true);
            _logger.LogInfo("Opened the MTM Home / Die Location Labels page.");
            return;
        }

        _logger.LogWarning($"Unknown Other Labels card '{key}' - returning to the hub.");
        ShowHub();
    }

    /// <summary>Returns to the square-card hub and clears the header back action.</summary>
    public void ShowHub()
    {
        HideAllViews();
        IsHubVisible = true;
        CurrentTitle = HubTitle;
        _headerBackNavigation.ClearBackAction();
    }

    private void ShowLabelPage(string title, Action showView)
    {
        HideAllViews();
        showView();
        CurrentTitle = title;
        _headerBackNavigation.RegisterBackAction(
            () =>
            {
                ShowHub();
                return Task.CompletedTask;
            },
            "Back to Other Labels"
        );
    }

    private void HideAllViews()
    {
        IsHubVisible = false;
        IsRackLabelVisible = false;
        IsHomeLocationVisible = false;
    }
}
