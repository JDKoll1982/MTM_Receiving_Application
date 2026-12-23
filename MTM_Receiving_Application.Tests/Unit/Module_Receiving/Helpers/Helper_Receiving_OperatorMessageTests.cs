using System;
using System.Collections.Generic;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Receiving.Helpers;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.Helpers;

/// <summary>
/// FR-028: the operator sees only the safe action sentence, the incident reference and the retry
/// instruction. The provider, procedure, server and exception detail goes to the restricted log
/// under the same incident code.
/// </summary>
public sealed class Helper_Receiving_OperatorMessageTests
{
    private const string TestServer = "TEST-SQL-SERVER-01";
    private const string TestProcedure = "sp_Receiving_GetReceivers_ByReceiver";
    private const string LookupOperatorAction = "Could not load receivers. Select Retry.";
    private const string SaveOperatorAction =
        "The receipt was not saved. Correct the highlighted details and select Save again.";

    [Fact]
    public async Task DescribeFailureAsync_ShouldRenderOnlyTheSafeMessageAndReference_WhenTheProviderErrorNamesATestServer()
    {
        var errorHandler = new Mock<IService_ErrorHandler>();
        var exception = new InvalidOperationException(
            $"MySqlException on {TestServer} calling {TestProcedure}: Unknown database 'mtm_test'"
        );

        var incident = await Helper_Receiving_OperatorMessage.DescribeFailureAsync(
            errorHandler.Object,
            LookupOperatorAction,
            exception,
            canRetry: true
        );

        incident.IncidentCode.Should().NotBeNullOrWhiteSpace();
        incident.OperatorMessage
            .Should()
            .Be($"{LookupOperatorAction} Reference {incident.IncidentCode}.");
        incident.OperatorMessage.Should().Contain("Retry");
        incident.CanRetry.Should().BeTrue();
        incident
            .OperatorMessage.Should()
            .NotContain(TestServer)
            .And.NotContain(TestProcedure)
            .And.NotContain("MySqlException")
            .And.NotContain("InvalidOperationException")
            .And.NotContain("Unknown database")
            .And.NotContain("mtm_test");
    }

    [Fact]
    public async Task DescribeFailureAsync_ShouldWriteOneRestrictedLogEntryUnderTheSameCode_WhenTheProviderErrorNamesATestServer()
    {
        var errorHandler = new Mock<IService_ErrorHandler>();
        var loggedMessages = new List<string>();
        errorHandler
            .Setup(handler =>
                handler.LogErrorAsync(
                    It.IsAny<string>(),
                    It.IsAny<Enum_ErrorSeverity>(),
                    It.IsAny<Exception?>()
                )
            )
            .Callback<string, Enum_ErrorSeverity, Exception?>(
                (message, _, _) => loggedMessages.Add(message)
            )
            .Returns(Task.CompletedTask);
        var exception = new InvalidOperationException(
            $"Server {TestServer} failed in {TestProcedure}: Duplicate entry 'TEST-LOAD-1'"
        );

        var incident = await Helper_Receiving_OperatorMessage.DescribeFailureAsync(
            errorHandler.Object,
            LookupOperatorAction,
            exception,
            canRetry: true
        );

        errorHandler.Verify(
            handler =>
                handler.LogErrorAsync(
                    It.IsAny<string>(),
                    Enum_ErrorSeverity.Error,
                    exception
                ),
            Times.Once
        );
        errorHandler.Verify(
            handler =>
                handler.HandleErrorAsync(
                    It.IsAny<string>(),
                    It.IsAny<Enum_ErrorSeverity>(),
                    It.IsAny<Exception?>(),
                    It.IsAny<bool>()
                ),
            Times.Never
        );
        errorHandler.Verify(
            handler =>
                handler.ShowErrorDialogAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<Enum_ErrorSeverity>()
                ),
            Times.Never
        );

        loggedMessages.Should().ContainSingle();
        loggedMessages[0].Should().Contain($"Incident {incident.IncidentCode}");
        loggedMessages[0].Should().Contain(TestServer);
        loggedMessages[0].Should().Contain(TestProcedure);
        loggedMessages[0].Should().Contain("Duplicate entry 'TEST-LOAD-1'");
        incident.OperatorMessage.Should().NotContain(TestServer);
        incident.OperatorMessage.Should().NotContain(TestProcedure);
    }

    [Fact]
    public async Task DescribeFailureAsync_ShouldLogTheDaoDetailUnderTheSameCode_WhenTheDaoResultCarriesProviderText()
    {
        var errorHandler = new Mock<IService_ErrorHandler>();
        string? loggedMessage = null;
        errorHandler
            .Setup(handler =>
                handler.LogErrorAsync(
                    It.IsAny<string>(),
                    It.IsAny<Enum_ErrorSeverity>(),
                    It.IsAny<Exception?>()
                )
            )
            .Callback<string, Enum_ErrorSeverity, Exception?>(
                (message, _, _) => loggedMessage = message
            )
            .Returns(Task.CompletedTask);
        var exception = new InvalidOperationException("inner provider failure");
        var result = Model_Dao_Result_Factory.Failure(
            $"Procedure {TestProcedure} failed on {TestServer}",
            exception
        );

        var incident = await Helper_Receiving_OperatorMessage.DescribeFailureAsync(
            errorHandler.Object,
            SaveOperatorAction,
            result,
            canRetry: false
        );

        incident.CanRetry.Should().BeFalse();
        incident.OperatorMessage
            .Should()
            .Be($"{SaveOperatorAction} Reference {incident.IncidentCode}.");
        incident.OperatorMessage.Should().NotContain(TestServer);
        incident.OperatorMessage.Should().NotContain(TestProcedure);
        incident.OperatorMessage.Should().NotContain("inner provider failure");

        errorHandler.Verify(
            handler =>
                handler.LogErrorAsync(
                    It.Is<string>(message =>
                        message.Contains(incident.IncidentCode)
                        && message.Contains(TestServer)
                        && message.Contains(TestProcedure)
                    ),
                    Enum_ErrorSeverity.Error,
                    exception
                ),
            Times.Once
        );
        loggedMessage.Should().NotBeNull();
        loggedMessage!.Should().Contain(TestServer);
    }

    [Fact]
    public async Task DescribeFailureAsync_ShouldMintADistinctCodeAndEntry_WhenTwoLookupsFail()
    {
        var errorHandler = new Mock<IService_ErrorHandler>();
        var loggedMessages = new List<string>();
        errorHandler
            .Setup(handler =>
                handler.LogErrorAsync(
                    It.IsAny<string>(),
                    It.IsAny<Enum_ErrorSeverity>(),
                    It.IsAny<Exception?>()
                )
            )
            .Callback<string, Enum_ErrorSeverity, Exception?>(
                (message, _, _) => loggedMessages.Add(message)
            )
            .Returns(Task.CompletedTask);

        var first = await Helper_Receiving_OperatorMessage.DescribeFailureAsync(
            errorHandler.Object,
            LookupOperatorAction,
            new InvalidOperationException($"first failure on {TestServer}"),
            canRetry: true
        );
        var second = await Helper_Receiving_OperatorMessage.DescribeFailureAsync(
            errorHandler.Object,
            LookupOperatorAction,
            new InvalidOperationException($"second failure on {TestServer}"),
            canRetry: true
        );

        first.IncidentCode.Should().NotBe(second.IncidentCode);
        first.OperatorMessage.Should().Contain($"Reference {first.IncidentCode}");
        second.OperatorMessage.Should().Contain($"Reference {second.IncidentCode}");
        first.OperatorMessage.Should().NotContain(second.IncidentCode);
        second.OperatorMessage.Should().NotContain(first.IncidentCode);

        loggedMessages.Should().HaveCount(2);
        loggedMessages[0].Should().Contain($"Incident {first.IncidentCode}");
        loggedMessages[0].Should().NotContain(second.IncidentCode);
        loggedMessages[1].Should().Contain($"Incident {second.IncidentCode}");
        loggedMessages[1].Should().NotContain(first.IncidentCode);
    }

    [Fact]
    public void BuildOperatorMessage_ShouldAppendTheReferenceSentence_WhenTheActionHasNoClosingPunctuation()
    {
        var message = Helper_Receiving_OperatorMessage.BuildOperatorMessage(
            "Could not load receivers. Select Retry",
            "ABCD1234"
        );

        message.Should().Be("Could not load receivers. Select Retry. Reference ABCD1234.");
    }
}
