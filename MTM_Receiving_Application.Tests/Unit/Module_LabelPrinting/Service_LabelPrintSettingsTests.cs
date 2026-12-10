using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_LabelPrinting.Services;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Services;
using MTM_Receiving_Application.Module_Shared.Settings;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting;

/// <summary>
/// The label-keyed face the label surfaces hold stays, while the setup itself lives in the one store
/// keyed by print type: a label key resolves to its print type through the catalogue (FR-036).
/// </summary>
public sealed class Service_LabelPrintSettingsTests
{
    [Fact]
    public async Task GetAsync_ShouldReadTheNormalLabelsType_WhenTheReceivingLabelAsks()
    {
        var settings = new Mock<IService_SharedPrintSettings>();
        settings
            .Setup(service => service.GetAsync(PrintTypeCatalog.NormalLabelsKey))
            .ReturnsAsync(new Model_PrintSetup { PrinterName = "Receiving Printer" });

        var setup = await CreateService(settings).GetAsync(LabelCatalog.ReceivingKey);

        setup.PrinterName.Should().Be("Receiving Printer");
        settings.Verify(service => service.GetAsync(PrintTypeCatalog.NormalLabelsKey), Times.Once);
    }

    [Fact]
    public async Task GetAsync_ShouldReadTheMiniLabelsType_WhenTheMiniLabelAsks()
    {
        var settings = new Mock<IService_SharedPrintSettings>();
        settings
            .Setup(service => service.GetAsync(PrintTypeCatalog.MiniLabelsKey))
            .ReturnsAsync(new Model_PrintSetup { PrinterName = "Zebra" });

        var setup = await CreateService(settings).GetAsync(LabelCatalog.ReceivingMiniKey);

        setup.PrinterName.Should().Be("Zebra");
        settings.Verify(service => service.GetAsync(PrintTypeCatalog.MiniLabelsKey), Times.Once);
    }

    [Fact]
    public async Task SaveAsync_ShouldWriteToThePrintTypesKey_WhenALabelSaves()
    {
        var settings = new Mock<IService_SharedPrintSettings>();
        settings
            .Setup(service =>
                service.SaveAsync(It.IsAny<string>(), It.IsAny<Model_PrintSetup>())
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success());

        var given = new Model_PrintSetup { PrinterName = "Receiving Printer" };

        await CreateService(settings).SaveAsync(LabelCatalog.MasterKey, given);

        settings.Verify(
            service => service.SaveAsync(PrintTypeCatalog.NormalLabelsKey, given),
            Times.Once,
            "the master label prints as the normal label stock"
        );
    }

    [Fact]
    public async Task GetAsync_ShouldReturnTheDefaults_WhenTheLabelIsNotInTheCatalogue()
    {
        var settings = new Mock<IService_SharedPrintSettings>();

        var setup = await CreateService(settings).GetAsync("no-such-label");

        setup.HasStoredSetup.Should().BeFalse();
        settings.Verify(
            service => service.GetAsync(It.IsAny<string>()),
            Times.Never,
            "an unknown label never reaches the store"
        );
    }

    [Fact]
    public void KeyFor_ShouldNameThePrintType_WhenTwoLabelsShareOneType()
    {
        Service_LabelPrintSettings
            .KeyFor(LabelCatalog.ReceivingKey)
            .Should()
            .Be($"{PrintTypeCatalog.NormalLabelsKey}.PrintSetup");

        Service_LabelPrintSettings
            .KeyFor(LabelCatalog.DunnageMiniKey)
            .Should()
            .Be($"{PrintTypeCatalog.MiniLabelsKey}.PrintSetup");
    }

    [Fact]
    public void Category_ShouldBeTheSharedPrintingCategory_WhenRead()
    {
        Service_LabelPrintSettings.Category.Should().Be(Service_SharedPrintSettings.Category);
    }

    private static Service_LabelPrintSettings CreateService(
        Mock<IService_SharedPrintSettings> settings
    ) => new(settings.Object, new Mock<IService_LoggingUtility>().Object);
}
