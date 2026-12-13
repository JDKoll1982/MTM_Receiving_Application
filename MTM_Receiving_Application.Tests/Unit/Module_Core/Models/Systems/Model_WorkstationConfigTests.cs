using System;
using FluentAssertions;
using MTM_Receiving_Application.Module_Core.Models.Systems;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Core.Models.Systems;

public sealed class Model_WorkstationConfigTests
{
    [Fact]
    public void ComputerName_ShouldFallBackToTheMachineName_WhenNoNameIsSupplied()
    {
        var config = new Model_WorkstationConfig(computerName: null);

        config.ComputerName.Should().Be(Environment.MachineName);
    }

    [Fact]
    public void ComputerName_ShouldKeepTheSuppliedName_WhenOneIsGiven()
    {
        var config = new Model_WorkstationConfig("TEST-WORKSTATION-01");

        config.ComputerName.Should().Be("TEST-WORKSTATION-01");
    }
}
