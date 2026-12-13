using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.Services;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.Services;

/// <summary>
/// The label-data service is a stub until the MySQL replacement lands: every call must say so in the
/// result and in the log, rather than failing silently.
/// </summary>
public sealed class Service_ReceivingLabelDataTests
{
    [Fact]
    public async Task SaveLabelDataAsync_ShouldReportTheReplacement_WhenTheStubIsCalled()
    {
        var logger = new Mock<IService_LoggingUtility>();
        var service = Create(logger);

        var result = await service.SaveLabelDataAsync(new List<Model_ReceivingLoad>());

        result.ErrorMessage.Should().Contain("replaced by MySQL");
        logger.Verify(
            utility =>
                utility.LogWarningAsync(It.Is<string>(message => message.Contains("SaveLabelDataAsync"))),
            Times.Once
        );
    }

    [Fact]
    public async Task CheckLabelDataAvailabilityAsync_ShouldReportNothingAvailable_WhenTheStubIsCalled()
    {
        var service = Create(new Mock<IService_LoggingUtility>());

        var result = await service.CheckLabelDataAvailabilityAsync();

        result.ArchiveQueueAvailable.Should().BeFalse();
        result.ArchiveQueueAccessible.Should().BeFalse();
    }

    private static Service_ReceivingLabelData Create(Mock<IService_LoggingUtility> logger) =>
        new(
            new Mock<IService_UserSessionManager>().Object,
            logger.Object,
            new Mock<IService_SettingsCoreFacade>().Object
        );
}
