using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Data.InforVisual.Cache;
using MTM_Receiving_Application.Module_Shared.ViewModels;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.ViewModels;

public sealed class ViewModel_Shared_InforVisualCacheNoticeTests
{
    [Fact]
    public void Attach_ShouldOpenNoticeWithRefreshTimeAndAge_WhenProviderCurrentIsCached()
    {
        var refreshedUtc = new DateTime(2026, 12, 19, 18, 30, 0, DateTimeKind.Utc);
        var provider = new StubStatusProvider
        {
            Current = new Model_InforVisualCachedDataSnapshot
            {
                Status = Model_InforVisualReadStatus.Cached,
                IsFreshnessAvailable = true,
                LastRefreshedUtc = refreshedUtc,
                CachedDataAge = TimeSpan.FromMinutes(12),
            },
        };
        var viewModel = CreateViewModel(provider);

        viewModel.Attach();

        viewModel.IsNoticeOpen.Should().BeTrue();
        viewModel.NoticeTitle.Should().Be("Infor Visual is unreachable");
        var localTime = refreshedUtc.ToLocalTime().ToString("g", CultureInfo.CurrentCulture);
        viewModel
            .NoticeMessage.Should()
            .Be($"Cached data is in use. Last mirror refresh: {localTime} (12 minutes ago).");
    }

    [Fact]
    public void Attach_ShouldShowBaselineSeedMessage_WhenNoMirrorRefreshHasSucceeded()
    {
        var provider = new StubStatusProvider
        {
            Current = new Model_InforVisualCachedDataSnapshot
            {
                Status = Model_InforVisualReadStatus.Cached,
                IsFreshnessAvailable = true,
                IsSeedContentOnly = true,
            },
        };
        var viewModel = CreateViewModel(provider);

        viewModel.Attach();

        viewModel.IsNoticeOpen.Should().BeTrue();
        viewModel
            .NoticeMessage.Should()
            .Be(
                "Cached data is in use. No mirror refresh has succeeded yet; showing baseline seed data."
            );
    }

    [Fact]
    public void Attach_ShouldShowUnknownFreshnessMessage_WhenTheMirrorCannotBeRead()
    {
        var provider = new StubStatusProvider
        {
            Current = new Model_InforVisualCachedDataSnapshot
            {
                Status = Model_InforVisualReadStatus.Cached,
                IsFreshnessAvailable = false,
            },
        };
        var viewModel = CreateViewModel(provider);

        viewModel.Attach();

        viewModel.IsNoticeOpen.Should().BeTrue();
        viewModel
            .NoticeMessage.Should()
            .Be("Cached data is in use. Mirror freshness is currently unavailable.");
    }

    [Fact]
    public void Attach_ShouldKeepNoticeClosed_WhenJsonMockModeIsEnabled()
    {
        var provider = new StubStatusProvider
        {
            Current = new Model_InforVisualCachedDataSnapshot
            {
                Status = Model_InforVisualReadStatus.Cached,
                IsFreshnessAvailable = true,
                IsSeedContentOnly = true,
            },
        };
        var viewModel = CreateViewModel(provider, useInforVisualMockData: true);

        viewModel.Attach();

        viewModel.IsNoticeOpen.Should().BeFalse();
        viewModel.NoticeMessage.Should().BeEmpty();
    }

    [Fact]
    public void Attach_ShouldCloseNotice_WhenProviderReturnsToLive()
    {
        var provider = new StubStatusProvider
        {
            Current = new Model_InforVisualCachedDataSnapshot
            {
                Status = Model_InforVisualReadStatus.Cached,
                IsFreshnessAvailable = true,
                IsSeedContentOnly = true,
            },
        };
        var viewModel = CreateViewModel(provider);
        viewModel.Attach();
        viewModel.IsNoticeOpen.Should().BeTrue();

        provider.Raise(
            new Model_InforVisualCachedDataSnapshot
            {
                Status = Model_InforVisualReadStatus.Live,
            }
        );

        viewModel.IsNoticeOpen.Should().BeFalse();
        viewModel.NoticeTitle.Should().BeEmpty();
        viewModel.NoticeMessage.Should().BeEmpty();
    }

    [Fact]
    public void Attach_ShouldMarshalStatusUpdatesThroughTheDispatcher_WhenASnapshotChanges()
    {
        var provider = new StubStatusProvider
        {
            Current = new Model_InforVisualCachedDataSnapshot
            {
                Status = Model_InforVisualReadStatus.Live,
            },
        };
        Action? pending = null;
        var dispatcher = new Mock<IService_Dispatcher>();
        dispatcher
            .Setup(service => service.TryEnqueue(It.IsAny<Action>()))
            .Returns<Action>(callback =>
            {
                pending = callback;
                return true;
            });
        var viewModel = CreateViewModel(provider, dispatcher: dispatcher.Object);
        viewModel.Attach();

        provider.Raise(
            new Model_InforVisualCachedDataSnapshot
            {
                Status = Model_InforVisualReadStatus.Cached,
                IsFreshnessAvailable = true,
                IsSeedContentOnly = true,
            }
        );

        viewModel.IsNoticeOpen.Should().BeFalse("the update must wait for the dispatcher");
        pending.Should().NotBeNull();
        pending!();
        viewModel.IsNoticeOpen.Should().BeTrue();
    }

    [Fact]
    public void Attach_ShouldShowLivePillWithConnectedDetail_WhenProviderCurrentIsLive()
    {
        var provider = new StubStatusProvider
        {
            Current = new Model_InforVisualCachedDataSnapshot
            {
                Status = Model_InforVisualReadStatus.Live,
            },
        };
        var viewModel = CreateViewModel(provider);

        viewModel.Attach();

        viewModel.IsVisualDatabaseLive.Should().BeTrue();
        viewModel.IsVisualDatabaseCached.Should().BeFalse();
        viewModel.IsVisualDatabaseChecking.Should().BeFalse();
        viewModel.IsVisualDatabaseOffline.Should().BeFalse();
        viewModel.VisualDatabaseDetail.Should().Be("Reads are coming from the Infor Visual database.");
        viewModel
            .VisualDatabaseAccessibleName.Should()
            .Be("Infor Visual database in use");
    }

    [Fact]
    public void Attach_ShouldShowCachedPillWithRefreshDetail_WhenCachedWithReadableFreshness()
    {
        var refreshedUtc = new DateTime(2026, 12, 19, 18, 30, 0, DateTimeKind.Utc);
        var provider = new StubStatusProvider
        {
            Current = new Model_InforVisualCachedDataSnapshot
            {
                Status = Model_InforVisualReadStatus.Cached,
                IsFreshnessAvailable = true,
                LastRefreshedUtc = refreshedUtc,
                CachedDataAge = TimeSpan.FromMinutes(12),
            },
        };
        var viewModel = CreateViewModel(provider);

        viewModel.Attach();

        viewModel.IsVisualDatabaseCached.Should().BeTrue();
        viewModel.IsVisualDatabaseLive.Should().BeFalse();
        viewModel.IsVisualDatabaseChecking.Should().BeFalse();
        viewModel.IsVisualDatabaseOffline.Should().BeFalse();
        var localTime = refreshedUtc.ToLocalTime().ToString("g", CultureInfo.CurrentCulture);
        viewModel
            .VisualDatabaseDetail.Should()
            .Be(
                $"Infor Visual is unreachable; reads are served from the cache. Last mirror refresh: {localTime} (12 minutes ago)."
            );
        viewModel
            .VisualDatabaseAccessibleName.Should()
            .Be("Infor Visual cache in use");
    }

    [Fact]
    public void Attach_ShouldShowSeedCacheDetail_WhenNoMirrorRefreshHasSucceeded()
    {
        var provider = new StubStatusProvider
        {
            Current = new Model_InforVisualCachedDataSnapshot
            {
                Status = Model_InforVisualReadStatus.Cached,
                IsFreshnessAvailable = true,
                IsSeedContentOnly = true,
            },
        };
        var viewModel = CreateViewModel(provider);

        viewModel.Attach();

        viewModel.IsVisualDatabaseCached.Should().BeTrue();
        viewModel
            .VisualDatabaseDetail.Should()
            .Be(
                "Infor Visual is unreachable; reads are served from the cache. No mirror refresh has succeeded yet; showing baseline seed data."
            );
    }

    [Fact]
    public void Attach_ShouldShowOfflinePill_WhenCachedAndTheMirrorCannotBeRead()
    {
        var provider = new StubStatusProvider
        {
            Current = new Model_InforVisualCachedDataSnapshot
            {
                Status = Model_InforVisualReadStatus.Cached,
                IsFreshnessAvailable = false,
            },
        };
        var viewModel = CreateViewModel(provider);

        viewModel.Attach();

        viewModel.IsVisualDatabaseOffline.Should().BeTrue();
        viewModel.IsVisualDatabaseCached.Should().BeFalse();
        viewModel.IsVisualDatabaseLive.Should().BeFalse();
        viewModel.IsVisualDatabaseChecking.Should().BeFalse();
        viewModel
            .VisualDatabaseDetail.Should()
            .Be("Infor Visual is unreachable and the cached data cannot be read.");
        viewModel
            .VisualDatabaseAccessibleName.Should()
            .Be("Infor Visual is unreachable and the cache cannot be read");
    }

    [Fact]
    public void Attach_ShouldShowCheckingPill_WhenTheFirstProbeHasNotSettled()
    {
        var provider = new StubStatusProvider();
        var viewModel = CreateViewModel(provider);

        viewModel.Attach();

        viewModel.IsVisualDatabaseChecking.Should().BeTrue();
        viewModel.IsVisualDatabaseLive.Should().BeFalse();
        viewModel.IsVisualDatabaseCached.Should().BeFalse();
        viewModel.IsVisualDatabaseOffline.Should().BeFalse();
        viewModel
            .VisualDatabaseDetail.Should()
            .Be("Checking the connection to Infor Visual\u2026");
    }

    [Fact]
    public void Attach_ShouldKeepThePillState_WhenJsonMockModeIsEnabled()
    {
        var provider = new StubStatusProvider
        {
            Current = new Model_InforVisualCachedDataSnapshot
            {
                Status = Model_InforVisualReadStatus.Live,
            },
        };
        var viewModel = CreateViewModel(provider, useInforVisualMockData: true);

        viewModel.Attach();

        viewModel.IsNoticeOpen.Should().BeFalse();
        viewModel.IsVisualDatabaseLive.Should().BeTrue();
    }

    [Fact]
    public void Attach_ShouldSwitchPillToLive_WhenProviderReturnsToLive()
    {
        var provider = new StubStatusProvider
        {
            Current = new Model_InforVisualCachedDataSnapshot
            {
                Status = Model_InforVisualReadStatus.Cached,
                IsFreshnessAvailable = true,
                IsSeedContentOnly = true,
            },
        };
        var viewModel = CreateViewModel(provider);
        viewModel.Attach();
        viewModel.IsVisualDatabaseCached.Should().BeTrue();

        provider.Raise(
            new Model_InforVisualCachedDataSnapshot { Status = Model_InforVisualReadStatus.Live }
        );

        viewModel.IsVisualDatabaseLive.Should().BeTrue();
        viewModel.IsVisualDatabaseCached.Should().BeFalse();
        viewModel.VisualDatabaseDetail.Should().Be("Reads are coming from the Infor Visual database.");
    }

    private static ViewModel_Shared_InforVisualCacheNotice CreateViewModel(
        StubStatusProvider provider,
        bool useInforVisualMockData = false,
        IService_Dispatcher? dispatcher = null
    )
    {
        var appSettings = new Mock<IService_AppSettings>();
        appSettings
            .Setup(settings => settings.GetUseInforVisualMockData())
            .Returns(useInforVisualMockData);

        if (dispatcher is null)
        {
            var immediate = new Mock<IService_Dispatcher>();
            immediate
                .Setup(service => service.TryEnqueue(It.IsAny<Action>()))
                .Returns<Action>(callback =>
                {
                    callback();
                    return true;
                });
            dispatcher = immediate.Object;
        }

        return new ViewModel_Shared_InforVisualCacheNotice(
            provider,
            dispatcher,
            appSettings.Object
        );
    }

    private sealed class StubStatusProvider : Interface_InforVisualCachedDataStatusProvider
    {
        public Model_InforVisualCachedDataSnapshot Current { get; set; } = new();

        public event EventHandler<Model_InforVisualCachedDataSnapshot>? Changed;

        public Task RefreshAsync(CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public void Raise(Model_InforVisualCachedDataSnapshot snapshot)
        {
            Current = snapshot;
            Changed?.Invoke(this, snapshot);
        }
    }
}
