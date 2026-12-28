using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_ShipRec_Tools.Services;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_ShipRec_Tools.Services;

public sealed class Service_ShipRecToolsNavigationTests
{
    [Fact]
    public void ConsumeRequestedTool_ShouldReturnRequestedKeyOnce_WhenRequested()
    {
        var service = new Service_ShipRecTools_Navigation(
            new Mock<IService_LoggingUtility>().Object
        );

        service.RequestTool("DeliverySchedule");

        service.ConsumeRequestedTool().Should().Be("DeliverySchedule");
        service.ConsumeRequestedTool().Should().BeNull();
    }
}
