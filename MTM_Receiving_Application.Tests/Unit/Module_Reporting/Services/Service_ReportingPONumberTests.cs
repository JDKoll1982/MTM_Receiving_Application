using System;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Reporting.Contracts;
using MTM_Receiving_Application.Module_Reporting.Data;
using MTM_Receiving_Application.Module_Reporting.Services;

namespace MTM_Receiving_Application.Tests.Unit.Module_Reporting.Services;

/// <summary>
/// PO numbers arrive in whatever shape the workstation typed: bare digits, padded digits, an existing
/// prefix, or the "Customer Supplied" marker. One normaliser makes them compare equal.
/// </summary>
public sealed class Service_ReportingPONumberTests
{
    [Theory]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("   ", "")]
    [InlineData("12345", "PO-012345")]
    [InlineData(" 123456 ", "PO-123456")]
    [InlineData("1234567", "PO-1234567")]
    [InlineData("1234", "1234")]
    [InlineData("PO-12345", "PO-12345")]
    [InlineData("po-12345", "po-12345")]
    [InlineData("Customer Supplied", "Customer Supplied")]
    [InlineData("customer supplied", "Customer Supplied")]
    [InlineData("RCV12345", "RCV12345")]
    [InlineData("12345A", "PO-012345A")]
    public void NormalizePONumber_ShouldReturnTheReportForm_ForEveryStoredShape(
        string? stored,
        string expected
    )
    {
        var service = new Service_Reporting(
            new Dao_Reporting("Server=test;Database=test;"),
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_ReceivingSettings>().Object,
            new Mock<IService_ReportingDunnageImages>().Object
        );

        service.NormalizePONumber(stored).Should().Be(expected);
    }
}
