using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Services;
using MTM_Receiving_Application.Module_Shared.Settings;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.Printing;

/// <summary>
/// The summary is one line the operator can read before paper is spent, and the log entry carries the
/// same job identifier with every field the job is traced by (FR-066, FR-073, SC-017).
/// </summary>
public sealed class Service_SharedPrintJobLoggerTests
{
    [Fact]
    public void Record_ShouldWriteOneEntryCarryingTheJobIdentifierAndEveryField_WhenAJobIsReported()
    {
        var logger = new Mock<IService_LoggingUtility>();
        IReadOnlyDictionary<string, object?>? captured = null;

        logger
            .Setup(service =>
                service.LogInfo(
                    It.IsAny<string>(),
                    It.IsAny<IReadOnlyDictionary<string, object?>>(),
                    It.IsAny<string?>()
                )
            )
            .Callback<string, IReadOnlyDictionary<string, object?>, string?>(
                (_, properties, _) => captured = properties
            );

        var result = new Model_PrintJobResult
        {
            JobId = "job-42",
            Outcome = Enum_PrintJobOutcome.Sent,
            PrintTypeKey = PrintTypeCatalog.NormalLabelsKey,
            LabelKey = LabelCatalog.ReceivingKey,
            TemplateRevision = "1.1",
            PrinterName = "Receiving Printer",
            Copies = 2,
            PageCount = 12,
            OperatorId = 6229,
            SentAt = DateTimeOffset.UtcNow,
        };

        new Service_SharedPrintJobLogger(logger.Object).Record(result);

        captured.Should().NotBeNull();
        captured!["JobId"].Should().Be("job-42");
        captured["PrintTypeKey"].Should().Be(PrintTypeCatalog.NormalLabelsKey);
        captured["LabelKey"].Should().Be(LabelCatalog.ReceivingKey);
        captured["TemplateRevision"].Should().Be("1.1");
        captured["PrinterName"].Should().Be("Receiving Printer");
        captured["Copies"].Should().Be(2);
        captured["PageCount"].Should().Be(12);
        captured["OperatorId"].Should().Be(6229);
        captured["Outcome"].Should().Be(nameof(Enum_PrintJobOutcome.Sent));
    }

    [Fact]
    public void Record_ShouldNameTheReason_WhenTheJobWasRefused()
    {
        var logger = new Mock<IService_LoggingUtility>();
        IReadOnlyDictionary<string, object?>? captured = null;

        logger
            .Setup(service =>
                service.LogInfo(
                    It.IsAny<string>(),
                    It.IsAny<IReadOnlyDictionary<string, object?>>(),
                    It.IsAny<string?>()
                )
            )
            .Callback<string, IReadOnlyDictionary<string, object?>, string?>(
                (_, properties, _) => captured = properties
            );

        new Service_SharedPrintJobLogger(logger.Object)
            .Record(
                new Model_PrintJobResult
                {
                    JobId = "job-43",
                    Outcome = Enum_PrintJobOutcome.Refused,
                    Message = "Copies must be between 1 and 50.",
                }
            );

        captured!["Outcome"].Should().Be(nameof(Enum_PrintJobOutcome.Refused));
        captured["Message"].Should().Be("Copies must be between 1 and 50.");
        captured.Should().NotContainKey("LabelKey", "a table document has no label");
    }
}
