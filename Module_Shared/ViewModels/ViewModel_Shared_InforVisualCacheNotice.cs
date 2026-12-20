using System;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Data.InforVisual.Cache;

namespace MTM_Receiving_Application.Module_Shared.ViewModels;

/// <summary>
/// The shell's cached-data notice: states when Infor Visual is unreachable, that cached data is in use,
/// and how old the mirror is.
/// </summary>
/// <remarks>
/// The notice opens while the reachability detector reports Cached and closes when it returns to Live.
/// It is hidden while the explicit JSON mock-data mode is enabled, because that mode never reads the
/// cache. Age is stated, never enforced: cached data is never refused because it is old.
/// </remarks>
public partial class ViewModel_Shared_InforVisualCacheNotice : ObservableObject
{
    /// <summary>Title shown beside the cached-data notice.</summary>
    internal const string UnreachableTitle = "Infor Visual is unreachable";

    private readonly Interface_InforVisualCachedDataStatusProvider _statusProvider;
    private readonly IService_Dispatcher _dispatcher;
    private readonly IService_AppSettings _appSettings;

    [ObservableProperty]
    public partial bool IsNoticeOpen { get; private set; }

    [ObservableProperty]
    public partial string NoticeTitle { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string NoticeMessage { get; private set; } = string.Empty;

    /// <summary>Creates the notice view model.</summary>
    /// <param name="statusProvider">Publishes the reachability and freshness snapshot.</param>
    /// <param name="dispatcher">Marshals status changes onto the UI thread.</param>
    /// <param name="appSettings">Detects the explicit JSON mock-data mode that never uses the cache.</param>
    public ViewModel_Shared_InforVisualCacheNotice(
        Interface_InforVisualCachedDataStatusProvider statusProvider,
        IService_Dispatcher dispatcher,
        IService_AppSettings appSettings
    )
    {
        _statusProvider = statusProvider ?? throw new ArgumentNullException(nameof(statusProvider));
        _dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));
        _appSettings = appSettings ?? throw new ArgumentNullException(nameof(appSettings));
    }

    /// <summary>Follows the provider from the snapshot it already holds and every change after that.</summary>
    public void Attach()
    {
        _statusProvider.Changed += OnStatusChanged;
        Apply(_statusProvider.Current);
    }

    /// <summary>Stops following the provider so a closed window keeps no subscription.</summary>
    public void Detach()
    {
        _statusProvider.Changed -= OnStatusChanged;
    }

    private void OnStatusChanged(
        object? sender,
        Model_InforVisualCachedDataSnapshot snapshot
    )
    {
        _dispatcher.TryEnqueue(() => Apply(snapshot));
    }

    private void Apply(Model_InforVisualCachedDataSnapshot snapshot)
    {
        if (!snapshot.IsCachedDataInUse || _appSettings.GetUseInforVisualMockData())
        {
            IsNoticeOpen = false;
            NoticeTitle = string.Empty;
            NoticeMessage = string.Empty;
            return;
        }

        NoticeTitle = UnreachableTitle;
        NoticeMessage = BuildMessage(snapshot);
        IsNoticeOpen = true;
    }

    internal static string BuildMessage(Model_InforVisualCachedDataSnapshot snapshot)
    {
        const string prefix = "Cached data is in use.";

        if (!snapshot.IsFreshnessAvailable)
        {
            return $"{prefix} Mirror freshness is currently unavailable.";
        }

        if (snapshot.IsSeedContentOnly)
        {
            return $"{prefix} No mirror refresh has succeeded yet; showing baseline seed data.";
        }

        if (
            snapshot.LastRefreshedUtc is { } refreshedUtc
            && snapshot.CachedDataAge is { } age
        )
        {
            var localTime = refreshedUtc.ToLocalTime().ToString("g", CultureInfo.CurrentCulture);
            return $"{prefix} Last mirror refresh: {localTime} ({FormatAge(age)}).";
        }

        return $"{prefix} Mirror freshness is currently unavailable.";
    }

    internal static string FormatAge(TimeSpan age)
    {
        if (age < TimeSpan.Zero)
        {
            age = TimeSpan.Zero;
        }

        if (age.TotalMinutes < 1)
        {
            return "less than a minute ago";
        }

        if (age.TotalMinutes < 60)
        {
            var minutes = (int)age.TotalMinutes;
            return minutes == 1
                ? "1 minute ago"
                : string.Format(CultureInfo.CurrentCulture, "{0} minutes ago", minutes);
        }

        if (age.TotalHours < 48)
        {
            var hours = (int)age.TotalHours;
            return hours == 1
                ? "1 hour ago"
                : string.Format(CultureInfo.CurrentCulture, "{0} hours ago", hours);
        }

        var days = (int)age.TotalDays;
        return days == 1
            ? "1 day ago"
            : string.Format(CultureInfo.CurrentCulture, "{0} days ago", days);
    }
}
