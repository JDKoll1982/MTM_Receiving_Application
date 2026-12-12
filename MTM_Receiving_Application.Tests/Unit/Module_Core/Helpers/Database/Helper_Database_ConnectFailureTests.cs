using System;
using FluentAssertions;
using MTM_Receiving_Application.Module_Core.Helpers.Database;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Core.Helpers.Database;

/// <summary>
/// What the startup dialog says when the database refuses the connection. The dialog used to read as a
/// contradiction — "did not accept a connection" beside "the server answered" — and one refusal, a
/// blocked host, cannot be fixed by trying again, so it has to say so.
/// </summary>
public sealed class Helper_Database_ConnectFailureTests
{
    private const string Server = "172.16.1.104";

    private const string Summary = "- 172.16.1.104:3306 answered";

    [Fact]
    public void Describe_ShouldNameTheServerAndCarryTheSummary_WhenNothingElseIsKnown()
    {
        var message = Helper_Database_ConnectFailure.Describe(Server, Summary, exception: null);

        message.Should().Contain($"The database server {Server} did not accept a connection.");
        message.Should().Contain(Summary);
        message.Should().Contain("cannot start without the database");
    }

    [Fact]
    public void Describe_ShouldShowTheServersOwnSentence_WhenTheDriverExplainsItself()
    {
        var message = Helper_Database_ConnectFailure.Describe(
            Server,
            Summary,
            new InvalidOperationException("Access denied for user 'root'@'172.16.2.99'")
        );

        message
            .Should()
            .Contain(
                "Access denied for user",
                "the only sentence that says why the connection was refused is the server's own"
            );
    }

    [Fact]
    public void Describe_ShouldSayToFlushHosts_WhenTheServerHasBlockedThisPc()
    {
        var message = Helper_Database_ConnectFailure.Describe(
            Server,
            Summary,
            new InvalidOperationException(
                "Host '172.16.2.99' is blocked because of many connection errors; "
                    + "unblock with 'mysqladmin flush-hosts'"
            )
        );

        message.Should().Contain("FLUSH HOSTS");
        message.Should().Contain("trying again will not help");
    }

    [Fact]
    public void Describe_ShouldNotMentionFlushingHosts_WhenTheRefusalIsSomethingElse()
    {
        var message = Helper_Database_ConnectFailure.Describe(
            Server,
            Summary,
            new InvalidOperationException("Access denied for user 'root'@'172.16.2.99'")
        );

        message.Should().NotContain("FLUSH HOSTS");
    }

    [Fact]
    public void Describe_ShouldUseTheInnermostSentence_WhenTheFailureIsWrapped()
    {
        var message = Helper_Database_ConnectFailure.Describe(
            Server,
            Summary,
            new Exception("outer", new InvalidOperationException("Too many connections"))
        );

        message.Should().Contain("Too many connections");
        message.Should().NotContain("outer");
    }
}
