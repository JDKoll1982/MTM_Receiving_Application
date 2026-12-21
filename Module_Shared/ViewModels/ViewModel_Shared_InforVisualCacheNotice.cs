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
/// <para>
/// The same snapshot drives the title bar's Infor Visual source pill: V while reads go to the
/// database, C while they come from the cache, ? until the first probe settles, and ! when Infor
/// Visual is unreachable and the cache cannot be read. The pill stays visible in JSON mock-data mode,
/// because it states where the Infor Visual path itself is answered from.
/// </para>
/// </remarks>
public partial class ViewModel_Shared_InforVisualCacheNotice : ObservableObject
{
    /// <summary>Title shown beside the cached-data notice.</summary>
    internal const string UnreachableTitle = "Infor Visual is unreachable";

    /// <summary>Pill tooltip while the first Infor Visual probe is still running.</summary>
    internal const string CheckingDetail = "Checking the connection to Infor Visual\u2026";

    /// <summary>Pill tooltip while reads go straight to the Infor Visual database.</summary>
    internal const string LiveDetail = "Reads are coming from the Infor Visual database.";

    /// <summary>Pill tooltip while Infor Visual is unreachable and the cache cannot be read.</summary>
    internal const string OfflineDetail =
        "Infor Visual is unreachable and the cached data cannot be read.";

    /// <summary>Pill accessible name while the first Infor Visual probe is still running.</summary>
    internal const string CheckingAccessibleName = "Checking the Infor Visual connection";

    /// <summary>Pill accessible name while reads go straight to the Infor Visual database.</summary>
    internal const string LiveAccessibleName = "Infor Visual database in use";

    /// <summary>Pill accessible name while reads are served from the Visual cache.</summary>
    internal const string CacheAccessibleName = "Infor Visual cache in use";

    /// <summary>Pill accessible name while the cache cannot be read.</summary>
    internal const string OfflineAccessibleName =
        "Infor Visual is unreachable and the cache cannot be read";

    private readonly Interface_InforVisualCachedDataStatusProvider _statusProvider;
    private readonly IService_Dispatcher _dispatcher;
    private readonly IService_AppSettings _appSettings;

    [ObservableProperty]
    public partial bool IsNoticeOpen { get; private set; }

    [ObservableProperty]
    public partial string NoticeTitle { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string NoticeMessage { get; private set; } = string.Empty;

    /// <summary>Gets a value indicating whether reads go to the live Infor Visual database.</summary>
    [ObservableProperty]
    public partial bool IsVisualDatabaseLive { get; private set; }

    /// <summary>Gets a value indicating whether reads are served from the Visual cache.</summary>
    [ObservableProperty]
    public partial bool IsVisualDatabaseCached { get; private set; }

    /// <summary>Gets a value indicating whether the Infor Visual connection has not been checked yet.</summary>
    [ObservableProperty]
    public partial bool IsVisualDatabaseChecking { get; private set; } = true;

    /// <summary>
    /// Gets a value indicating whether Infor Visual is unreachable and the cached data cannot be read.
    /// </summary>
    [ObservableProperty]
    public partial bool IsVisualDatabaseOffline { get; private set; }

    /// <summary>Gets the explanation the title-bar pill's tooltip shows.</summary>
    [ObservableProperty]
    public partial string VisualDatabaseDetail { get; private set; } = CheckingDetail;

    /// <summary>Gets the screen-reader name for the title-bar pill.</summary>
    [ObservableProperty]
    public partial string VisualDatabaseAccessibleName { get; private set; } =
        CheckingAccessibleName;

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
        ApplyVisualDatabasePill(snapshot);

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

    private void ApplyVisualDatabasePill(Model_InforVisualCachedDataSnapshot snapshot)
    {
        // Entering Cached waits for the freshness read; when that read fails the mirror cannot be
        // read either, which is the only "offline" evidence the reachability detector produces.
        var isCacheUnreadable =
            snapshot.Status == Model_InforVisualReadStatus.Cached && !snapshot.IsFreshnessAvailable;

        IsVisualDatabaseLive = snapshot.Status == Model_InforVisualReadStatus.Live;
        IsVisualDatabaseCached =
            snapshot.Status == Model_InforVisualReadStatus.Cached && !isCacheUnreadable;
        IsVisualDatabaseOffline = isCacheUnreadable;
        IsVisualDatabaseChecking = snapshot.Status == Model_InforVisualReadStatus.Unknown;

        (VisualDatabaseDetail, VisualDatabaseAccessibleName) = snapshot.Status switch
        {
            Model_InforVisualReadStatus.Live => (LiveDetail, LiveAccessibleName),
            Model_InforVisualReadStatus.Cached when isCacheUnreadable
                => (OfflineDetail, OfflineAccessibleName),
            Model_InforVisualReadStatus.Cached => (BuildCacheDetail(snapshot), CacheAccessibleName),
            _ => (CheckingDetail, CheckingAccessibleName),
        };
    }

    internal static string BuildCacheDetail(Model_InforVisualCachedDataSnapshot snapshot)
    {
        const string prefix = "Infor Visual is unreachable; reads are served from the cache.";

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
