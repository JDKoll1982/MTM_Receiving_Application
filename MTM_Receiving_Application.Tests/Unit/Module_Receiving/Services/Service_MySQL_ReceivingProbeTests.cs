using System.Diagnostics;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Receiving.Services;
using MySql.Data.MySqlClient;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.Services;

public sealed class Service_MySQL_ReceivingProbeTests
{
    private static readonly TimeSpan s_probeBound = TimeSpan.FromSeconds(10);

    [Fact]
    public async Task TestConnectionAsync_ShouldReturnFalseAndLogTheError_WhenTheDatabaseIsUnreachable()
    {
        const string unreachableConnectionString =
            "Server=127.0.0.1;Port=1;Database=unreachable;User ID=probe;Password=probe;SslMode=None;Connection Timeout=2;";
        var logger = new Mock<IService_LoggingUtility>();
        var service = new Service_MySQL_Receiving(unreachableConnectionString, logger.Object);
        var stopwatch = Stopwatch.StartNew();

        var probe = service.TestConnectionAsync();
        var completed = await Task.WhenAny(probe, Task.Delay(s_probeBound));

        completed.Should().Be(probe, "the probe must be one bounded operation that does not hang");
        stopwatch.Elapsed.Should().BeLessThan(s_probeBound);
        (await probe).Should().BeFalse();
        logger.Verify(
            log =>
                log.LogError(
                    It.Is<string>(message =>
                        message.Contains("connection check", StringComparison.OrdinalIgnoreCase)
                    ),
                    It.IsAny<Exception?>(),
                    nameof(Service_MySQL_Receiving)
                ),
            Times.Once
        );
    }

    [Fact]
    public async Task TestConnectionAsync_ShouldReturnFalseAndLogTheError_WhenTheConnectionStringIsNotConfigured()
    {
        var logger = new Mock<IService_LoggingUtility>();
        var service = new Service_MySQL_Receiving(string.Empty, logger.Object);
        var stopwatch = Stopwatch.StartNew();

        var probe = service.TestConnectionAsync();
        var completed = await Task.WhenAny(probe, Task.Delay(s_probeBound));

        completed.Should().Be(probe);
        stopwatch.Elapsed.Should().BeLessThan(s_probeBound);
        (await probe).Should().BeFalse();
        logger.Verify(
            log =>
                log.LogError(
                    It.Is<string>(message =>
                        message.Contains("not configured", StringComparison.OrdinalIgnoreCase)
                    ),
                    It.IsAny<Exception?>(),
                    nameof(Service_MySQL_Receiving)
                ),
            Times.Once
        );
    }

    [Fact]
    public async Task TestConnectionAsync_ShouldReturnTrue_WhenTheDatabaseAnswers()
    {
        var connectionString = Environment.GetEnvironmentVariable("MTM_TEST_MYSQL_CONNECTION_STRING");
        if (string.IsNullOrWhiteSpace(connectionString) || !IsTestSchema(connectionString))
        {
            return;
        }

        var logger = new Mock<IService_LoggingUtility>();
        var service = new Service_MySQL_Receiving(connectionString, logger.Object);

        var result = await service.TestConnectionAsync();

        result.Should().BeTrue();
        logger.VerifyNoOtherCalls();
    }

    private static bool IsTestSchema(string connectionString)
    {
        try
        {
            var database = new MySqlConnectionStringBuilder(connectionString).Database;
            return database.Contains("test", StringComparison.OrdinalIgnoreCase);
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
}
