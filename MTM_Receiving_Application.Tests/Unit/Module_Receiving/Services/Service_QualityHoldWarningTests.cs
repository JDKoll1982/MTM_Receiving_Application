using System;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Services;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.Services;

public sealed class Service_QualityHoldWarningTests
{
    [Fact]
    public void Constructor_ShouldRejectAMissingSettingsService_WhenTheWarningIsBuilt()
    {
        var act = () =>
            new Service_QualityHoldWarning(
                new Mock<IService_AppSettings>().Object,
                new Mock<IService_InforVisualMockDataCatalog>().Object,
                new Mock<IService_Window>().Object,
                new Mock<IService_LoggingUtility>().Object,
                receivingSettings: null!
            );

        act.Should().Throw<ArgumentNullException>().WithParameterName("receivingSettings");
    }

    [Fact]
    public void IsRestrictedPart_ShouldBeFalse_WhenNoPartIsNamed()
    {
        var service = new Service_QualityHoldWarning(
            new Mock<IService_AppSettings>().Object,
            new Mock<IService_InforVisualMockDataCatalog>().Object,
            new Mock<IService_Window>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_ReceivingSettings>().Object
        );

        service.IsRestrictedPart(null).Should().BeFalse();
    }
}
