using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Systems;
using MTM_Receiving_Application.Module_Settings.Core.Data;
using MTM_Receiving_Application.Module_Settings.Core.Helpers;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;
using MTM_Receiving_Application.Module_Settings.Core.Models;
using MTM_Receiving_Application.Module_Settings.Core.Services;

namespace MTM_Receiving_Application.Tests.Unit.Module_Settings.Core.Services;

public sealed class Service_SettingsLabelPathResolverTests
{
    private const string TestFooterButtonId = "receiving-footer";
    private const string TestUserCategory = "Receiving.UserLabels";
    private const string TestUserKey = "MasterLabelPath";
    private const string TestSystemKey = "Receiving.Labels.MasterReceivingLabelPath";
    private const string TestModule = "Receiving";

    [Fact]
    public async Task ResolveAsync_ShouldUseFooterButtonPath_WhenFooterButtonIsConfigured()
    {
        var footerPath = @"TEST-C:\Labels\footer-master.lbl";
        var userPath = @"TEST-C:\Labels\user-master.lbl";
        var systemPath = @"TEST-C:\Labels\system-master.lbl";

        var resolver = CreateResolver(
            footerButtons: new List<Model_MainWindowLabelButton>
            {
                new() { Id = TestFooterButtonId, LabelPath = footerPath }
            },
            userSettingValue: userPath,
            systemSettingValue: systemPath
        );

        var result = await resolver.ResolveAsync(
            new Model_SettingsLabelPathRequest
            {
                Module = TestModule,
                FooterButtonId = TestFooterButtonId,
                UserCategory = TestUserCategory,
                UserKey = TestUserKey,
                SystemKey = TestSystemKey,
            }
        );

        result.IsSuccess.Should().BeTrue();
        result.Data.Should().Be(footerPath);
    }

    [Fact]
    public async Task ResolveAsync_ShouldUseUserKey_WhenFooterAndSystemAreConfigured()
    {
        var userPath = @"TEST-C:\Labels\user-master.lbl";
        var systemPath = @"TEST-C:\Labels\system-master.lbl";

        var resolver = CreateResolver(
            footerButtons: new List<Model_MainWindowLabelButton>(),
            userSettingValue: userPath,
            systemSettingValue: systemPath
        );

        var result = await resolver.ResolveAsync(
            new Model_SettingsLabelPathRequest
            {
                Module = TestModule,
                FooterButtonId = TestFooterButtonId,
                UserCategory = TestUserCategory,
                UserKey = TestUserKey,
                SystemKey = TestSystemKey,
            }
        );

        result.IsSuccess.Should().BeTrue();
        result.Data.Should().Be(userPath);
    }

    [Fact]
    public async Task ResolveAsync_ShouldUseSystemKey_WhenFooterAndUserAreEmpty()
    {
        var systemPath = @"TEST-C:\Labels\system-master.lbl";

        var resolver = CreateResolver(
            footerButtons: new List<Model_MainWindowLabelButton>(),
            userSettingValue: string.Empty,
            systemSettingValue: systemPath
        );

        var result = await resolver.ResolveAsync(
            new Model_SettingsLabelPathRequest
            {
                Module = TestModule,
                FooterButtonId = TestFooterButtonId,
                UserCategory = TestUserCategory,
                UserKey = TestUserKey,
                SystemKey = TestSystemKey,
            }
        );

        result.IsSuccess.Should().BeTrue();
        result.Data.Should().Be(systemPath);
    }

    [Fact]
    public async Task ResolveAsync_ShouldFallThroughToUserKey_WhenFooterButtonIdIsUnknown()
    {
        var userPath = @"TEST-C:\Labels\user-master.lbl";

        var resolver = CreateResolver(
            footerButtons: new List<Model_MainWindowLabelButton>
            {
                new() { Id = "some-other-button", LabelPath = @"TEST-C:\Labels\other.lbl" }
            },
            userSettingValue: userPath,
            systemSettingValue: string.Empty
        );

        var result = await resolver.ResolveAsync(
            new Model_SettingsLabelPathRequest
            {
                Module = TestModule,
                FooterButtonId = "unknown-footer",
                UserCategory = TestUserCategory,
                UserKey = TestUserKey,
                SystemKey = TestSystemKey,
            }
        );

        result.IsSuccess.Should().BeTrue();
        result.Data.Should().Be(userPath);
    }

    [Fact]
    public async Task ResolveAsync_ShouldIgnoreTheOrdinaryFooterPath_WhenTheMasterRequestIsUsed()
    {
        var ordinaryPath = @"TEST-C:\Labels\receiving-label.lbl";
        var masterPath = @"TEST-C:\Labels\receiving-master.lbl";

        var resolver = CreateResolver(
            footerButtons: new List<Model_MainWindowLabelButton>
            {
                new() { Id = "receiving", LabelPath = ordinaryPath }
            },
            userSettingValue: masterPath,
            systemSettingValue: string.Empty
        );

        var result = await resolver.ResolveAsync(Helper_MasterLabelPathRequest.ForReceiving());

        result.IsSuccess.Should().BeTrue();
        result.Data.Should().Be(masterPath);
    }

    [Fact]
    public async Task ResolveAsync_ShouldReturnEmpty_WhenNothingIsConfigured()
    {
        var resolver = CreateResolver(
            footerButtons: new List<Model_MainWindowLabelButton>(),
            userSettingValue: string.Empty,
            systemSettingValue: string.Empty
        );

        var result = await resolver.ResolveAsync(
            new Model_SettingsLabelPathRequest
            {
                Module = TestModule,
                FooterButtonId = TestFooterButtonId,
                UserCategory = TestUserCategory,
                UserKey = TestUserKey,
                SystemKey = TestSystemKey,
            }
        );

        result.IsSuccess.Should().BeTrue();
        result.Data.Should().BeEmpty();
    }

    private static Service_SettingsLabelPathResolver CreateResolver(
        List<Model_MainWindowLabelButton> footerButtons,
        string userSettingValue,
        string systemSettingValue
    )
    {
        var footerButtonsMock = new Mock<IService_SettingsUserLabelButtons>();
        footerButtonsMock
            .Setup(service => service.GetButtonsAsync())
            .ReturnsAsync(footerButtons);

        var userDaoMock = new Mock<Dao_SettingsCoreUser>("TEST-connection");
        userDaoMock
            .Setup(dao =>
                dao.GetByKeyAsync(
                    It.IsAny<int>(),
                    It.IsAny<string>(),
                    It.IsAny<string>()
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new Model_UserSetting { SettingValue = userSettingValue }
                )
            );

        var settingsCoreMock = new Mock<IService_SettingsCoreFacade>();
        settingsCoreMock
            .Setup(service =>
                service.GetSettingAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int?>())
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new Model_SettingsValue { Value = systemSettingValue }
                )
            );

        var sessionManagerMock = new Mock<IService_UserSessionManager>();
        sessionManagerMock
            .SetupGet(manager => manager.CurrentSession)
            .Returns(
                new Model_UserSession { User = new Model_User { EmployeeNumber = 4242 } }
            );

        return new Service_SettingsLabelPathResolver(
            footerButtonsMock.Object,
            userDaoMock.Object,
            settingsCoreMock.Object,
            sessionManagerMock.Object,
            new Mock<IService_LoggingUtility>().Object
        );
    }
}
