using System;
using System.Collections.Generic;
using FluentAssertions;
using MTM_Receiving_Application.Module_Core.Helpers.UI;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Core.Helpers;

/// <summary>
/// The switch that keeps a window out of use while a window shown over it is being answered. The switch is
/// injected, so the counts can be proven without a window: what matters is that the first hold switches the
/// owner off, that further holds do not switch it again, and that only the last release switches it back on.
/// </summary>
public sealed class Helper_ModalOwnerLockTests
{
    private static readonly IntPtr s_owner = new(0x1234);

    [Fact]
    public void Ctor_ShouldSwitchTheOwnerOff_WhenTheFirstWindowIsShownOverIt()
    {
        var switches = new List<bool>();

        using var hold = new Helper_ModalOwnerLock(s_owner, (_, enabled) => switches.Add(enabled));

        switches.Should().Equal(false);
    }

    [Fact]
    public void Dispose_ShouldSwitchTheOwnerBackOn_WhenTheWindowIsClosed()
    {
        var switches = new List<bool>();

        var hold = new Helper_ModalOwnerLock(s_owner, (_, enabled) => switches.Add(enabled));
        hold.Dispose();

        switches.Should().Equal(false, true);
    }

    [Fact]
    public void Dispose_ShouldLeaveTheOwnerOff_WhenAnotherWindowIsStillOpenOverIt()
    {
        var switches = new List<bool>();
        void Switch(IntPtr _, bool enabled) => switches.Add(enabled);

        var first = new Helper_ModalOwnerLock(s_owner, Switch);
        var second = new Helper_ModalOwnerLock(s_owner, Switch);

        first.Dispose();

        switches
            .Should()
            .Equal(new[] { false }, "a preview over the saved-label window owns the same main window");

        second.Dispose();

        switches
            .Should()
            .Equal(new[] { false, true }, "only the last release switches the owner back on");
    }

    [Fact]
    public void Dispose_ShouldSwitchTheOwnerOnce_WhenTheSameWindowIsClosedTwice()
    {
        var switches = new List<bool>();

        var hold = new Helper_ModalOwnerLock(s_owner, (_, enabled) => switches.Add(enabled));
        hold.Dispose();
        hold.Dispose();

        switches.Should().Equal(false, true);
    }

    [Fact]
    public void Ctor_ShouldSwitchNothing_WhenThereIsNoOwnerWindow()
    {
        var switches = new List<bool>();

        using var hold = new Helper_ModalOwnerLock(IntPtr.Zero, (_, enabled) => switches.Add(enabled));

        switches.Should().BeEmpty();
    }
}
