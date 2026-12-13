using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;
using MTM_Receiving_Application.Module_Settings.Core.Models;
using MTM_Receiving_Application.Module_Settings.Core.Services;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Settings.Core.Services;

/// <summary>
/// Covers the order every workflow's Print action relies on: the operator's footer button first,
/// then the user-scoped path, then the application-wide fallback. A store holding something that is
/// not an existing .lbl file must fall through instead of stopping the search.
/// </summary>
public sealed class Service_SettingsLabelPathResolverTests
{
    private const string ButtonFile = @"\\server\labels\button.lbl";
    private const string UserFile = @"\\server\labels\user.lbl";
    private const string SystemFile = @"\\server\labels\system.lbl";

    private static readonly Model_LabelPathSource s_source = new()
    {
        ButtonId = "dunnage",
        ButtonLabel = "Mini Dunnage Label",
        UserCategory = "Dunnage.UserLabels",
        UserKey = "MiniDunnageLabelPath",
        SystemCategory = "Dunnage",
        SystemKey = "Dunnage.Labels.MiniDunnageLabelPath",
    };

    [Fact]
    public async Task ResolveAsync_ShouldReturnButtonPath_WhenTheButtonIdMatches()
    {
        var resolver = CreateResolver(
            buttons:
            (Model_MainWindowLabelButton[])[
                Button("dunnage", "Dunnage", ButtonFile),
                Button("generated", "Mini Dunnage Label", UserFile),
            ],
            userValue: UserFile,
            systemValue: SystemFile
        );

        var path = await resolver.ResolveAsync(s_source);

        path.Should().Be(ButtonFile);
    }

    [Fact]
    public async Task ResolveAsync_ShouldMatchButtonByLabel_WhenTheButtonHasAGeneratedId()
    {
        var resolver = CreateResolver(
            buttons: (Model_MainWindowLabelButton[])[Button("generated", "Mini Dunnage Label", ButtonFile)],
            userValue: string.Empty,
            systemValue: string.Empty
        );

        var path = await resolver.ResolveAsync(s_source);

        path.Should().Be(ButtonFile);
    }

    [Fact]
    public async Task ResolveAsync_ShouldReturnUserPath_WhenNoButtonHoldsAValidFile()
    {
        var resolver = CreateResolver(
            buttons: (Model_MainWindowLabelButton[])[Button("dunnage", "Dunnage", @"\\server\labels\not-a-label-file.txt")],
            userValue: UserFile,
            systemValue: SystemFile
        );

        var path = await resolver.ResolveAsync(s_source);

        path.Should().Be(UserFile);
    }

    [Fact]
    public async Task ResolveAsync_ShouldReturnSystemPath_WhenNeitherButtonNorUserHoldsAValidFile()
    {
        var resolver = CreateResolver(
            buttons: (Model_MainWindowLabelButton[])[],
            userValue: string.Empty,
            systemValue: SystemFile
        );

        var path = await resolver.ResolveAsync(s_source);

        path.Should().Be(SystemFile);
    }

    [Fact]
    public async Task ResolveAsync_ShouldReturnEmpty_WhenNoStoreHoldsAPath()
    {
        var resolver = CreateResolver(buttons: (Model_MainWindowLabelButton[])[], userValue: string.Empty, systemValue: string.Empty);

        var path = await resolver.ResolveAsync(s_source);

        path.Should().BeEmpty();
    }

    private static Model_MainWindowLabelButton Button(string id, string label, string path) =>
        new()
        {
            Id = id,
            Label = label,
            LabelPath = path,
        };

    private static Service_SettingsLabelPathResolver CreateResolver(
        IReadOnlyList<Model_MainWindowLabelButton> buttons,
        string userValue,
        string systemValue
    )
    {
        var labelButtons = new Mock<IService_SettingsUserLabelButtons>();
        labelButtons.Setup(service => service.GetButtonsAsync()).ReturnsAsync([.. buttons]);

        var userValues = new Mock<IService_SettingsUserValues>();
        userValues
            .Setup(service => service.GetAsync(It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(userValue);

        var facade = new Mock<IService_SettingsCoreFacade>();
        facade
            .Setup(service =>
                service.GetSettingAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int?>())
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new Model_SettingsValue { Value = systemValue })
            );

        var launcher = new Mock<IService_LabelViewLauncher>();
        launcher
            .Setup(service => service.IsLabelFilePathValid(It.IsAny<string>()))
            .Returns<string>(path => path.EndsWith(".lbl", System.StringComparison.OrdinalIgnoreCase));

        return new Service_SettingsLabelPathResolver(
            labelButtons.Object,
            userValues.Object,
            facade.Object,
            launcher.Object,
            new Mock<IService_LoggingUtility>().Object
        );
    }
}
