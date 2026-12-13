using System;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Services.Startup;
using MTM_Receiving_Application.Module_Dunnage.Contracts;
using MTM_Receiving_Application.Module_Settings.Core.Data;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Core.Services.Startup;

public sealed class Service_OnStartup_AppLifecycleTests
{
    [Fact]
    public void Constructor_ShouldRejectAMissingLabelDataService_WhenTheLifecycleIsBuilt()
    {
        var act = () =>
            new Service_OnStartup_AppLifecycle(
                new Mock<IServiceProvider>().Object,
                new Mock<IService_Authentication>().Object,
                new Mock<IService_UserSessionManager>().Object,
                new Mock<IService_UserLoginCoordinator>().Object,
                new Mock<IService_SoftwareVersionMonitor>().Object,
                new Mock<IService_ApplicationShutdown>().Object,
                new Mock<IService_ErrorHandler>().Object,
                labelDataService: null!,
                new Mock<IService_DunnageImageStorage>().Object,
                new Dao_SettingsCoreRoles("Server=test;Database=test;"),
                new Dao_SettingsCoreUserRoles("Server=test;Database=test;")
            );

        act.Should().Throw<ArgumentNullException>().WithParameterName("labelDataService");
    }
}
