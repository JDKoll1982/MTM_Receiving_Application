using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Services;
using MTM_Receiving_Application.Module_Receiving.Settings;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;
using MTM_Receiving_Application.Module_Settings.Core.Models;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.Services;

/// <summary>
/// Covers the order the receiving label file is resolved in: the operator's Receiving button, then
/// the user-scoped label path, then the application-wide key, with a path that is not an existing
/// .lbl file falling through to the next store.
/// </summary>
public sealed class Service_ReceivingLabelPathResolverTests
{
    [Fact]
    public async Task ResolveAsync_ShouldReturnTheReceivingButtonPath_WhenTheButtonPointsAtALabelFile()
    {
        const string buttonPath = @"C:\labels\TEST-operator-receiving.lbl";

        var resolver = CreateResolver(
            buttons:
            [
                new Model_MainWindowLabelButton
                {
                    Id = "receiving",
                    Label = "Receiving",
                    LabelPath = buttonPath,
                },
            ],
            validPaths: [buttonPath],
            userPath: @"C:\labels\TEST-user-receiving.lbl",
            systemPath: @"C:\labels\TEST-system-receiving.lbl"
        );

        var resolved = await resolver.ResolveAsync();

        resolved.Should().Be(buttonPath);
    }

    [Fact]
    public async Task ResolveAsync_ShouldFallBackToTheUserPath_WhenTheButtonPathIsNotALabelFile()
    {
        const string userPath = @"C:\labels\TEST-user-receiving.lbl";

        var resolver = CreateResolver(
            buttons:
            [
                new Model_MainWindowLabelButton
                {
                    Id = "receiving",
                    Label = "Receiving",
                    LabelPath = @"C:\labels\TEST-missing.lbl",
                },
            ],
            validPaths: [userPath],
            userPath: userPath,
            systemPath: @"C:\labels\TEST-system-receiving.lbl"
        );

        var resolved = await resolver.ResolveAsync();

        resolved.Should().Be(userPath);
    }

    [Fact]
    public async Task ResolveAsync_ShouldFallBackToTheApplicationWidePath_WhenTheUserHasNoLabelPath()
    {
        const string systemPath = @"C:\labels\TEST-system-receiving.lbl";

        var resolver = CreateResolver(
            buttons: [],
            validPaths: [systemPath],
            userPath: string.Empty,
            systemPath: systemPath
        );

        var resolved = await resolver.ResolveAsync();

        resolved.Should().Be(systemPath);
    }

    [Fact]
    public async Task ResolveAsync_ShouldReturnEmpty_WhenNoStoreHoldsAUsablePath()
    {
        var resolver = CreateResolver(
            buttons: [],
            validPaths: [],
            userPath: string.Empty,
            systemPath: string.Empty
        );

        var resolved = await resolver.ResolveAsync();

        resolved.Should().BeEmpty();
    }

    private static Service_ReceivingLabelPathResolver CreateResolver(
        List<Model_MainWindowLabelButton> buttons,
        List<string> validPaths,
        string userPath,
        string systemPath
    )
    {
        var labelButtons = new Mock<IService_SettingsUserLabelButtons>();
        labelButtons.Setup(service => service.GetButtonsAsync()).ReturnsAsync(buttons);

        var userSettings = new Mock<IService_ReceivingUserLabelSettings>();
        userSettings
            .Setup(service => service.GetReceivingLabelPathAsync())
            .ReturnsAsync(userPath);

        var receivingSettings = new Mock<IService_ReceivingSettings>();
        receivingSettings
            .Setup(service =>
                service.GetStringAsync(
                    ReceivingSettingsKeys.Labels.ReceivingLabelPath,
                    It.IsAny<int?>()
                )
            )
            .ReturnsAsync(systemPath);

        var launcher = new Mock<IService_LabelViewLauncher>();
        foreach (var path in validPaths)
        {
            launcher.Setup(service => service.IsLabelFilePathValid(path)).Returns(true);
        }

        return new Service_ReceivingLabelPathResolver(
            labelButtons.Object,
            userSettings.Object,
            receivingSettings.Object,
            launcher.Object,
            new Mock<IService_LoggingUtility>().Object
        );
    }
}
