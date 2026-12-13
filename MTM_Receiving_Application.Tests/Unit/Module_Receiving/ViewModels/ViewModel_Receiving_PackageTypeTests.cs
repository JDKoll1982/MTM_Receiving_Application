using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Settings;
using MTM_Receiving_Application.Module_Receiving.ViewModels;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.ViewModels;

public sealed class ViewModel_Receiving_PackageTypeTests
{
    [Fact]
    public void PackageTypes_ShouldOfferTheFourStandardChoices_WhenTheStepIsBuilt()
    {
        var viewModel = CreateViewModel();

        viewModel.PackageTypes.Should().Equal("Coils", "Sheets", "Skids", "Custom");
        viewModel.SelectedPackageType.Should().BeEmpty("the operator has not chosen a package type yet");
        viewModel.IsCustomTypeVisible.Should().BeFalse();
    }

    private static ViewModel_Receiving_PackageType CreateViewModel()
    {
        var settings = new Mock<IService_ReceivingSettings>();
        settings
            .Setup(service => service.GetStringAsync(It.IsAny<string>(), It.IsAny<int?>()))
            .ReturnsAsync(
                (string key, int? _) =>
                    ReceivingSettingsDefaults.StringDefaults.TryGetValue(key, out var value)
                        ? value
                        : string.Empty
            );

        return new ViewModel_Receiving_PackageType(
            new Mock<IService_ReceivingWorkflow>().Object,
            new Mock<IService_MySQL_PackagePreferences>().Object,
            new Mock<IService_ReceivingValidation>().Object,
            new Mock<IService_Help>().Object,
            settings.Object,
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Notification>().Object
        );
    }
}
