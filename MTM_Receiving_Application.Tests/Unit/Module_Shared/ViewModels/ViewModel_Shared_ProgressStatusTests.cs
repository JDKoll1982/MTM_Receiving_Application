using System;
using FluentAssertions;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.ViewModels;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.ViewModels;

/// <summary>
/// The shared status window's view model: what the work is, what it is doing, and whether the bar can
/// count itself or only say it is busy.
/// </summary>
public sealed class ViewModel_Shared_ProgressStatusTests
{
    [Fact]
    public void Apply_ShouldShowTheStatusAndItsDetail_WhenTheReportNamesThem()
    {
        var viewModel = new ViewModel_Shared_ProgressStatus();

        viewModel.Apply(new Model_SharedProgressStatus("Rendering 3 pages…", "Each page as printed."));

        viewModel.StatusText.Should().Be("Rendering 3 pages…");
        viewModel.DetailText.Should().Be("Each page as printed.");
        viewModel.HasDetail.Should().BeTrue();
    }

    [Fact]
    public void Apply_ShouldLeaveTheBarIndeterminate_WhenTheReportHasNoFraction()
    {
        var viewModel = new ViewModel_Shared_ProgressStatus();

        viewModel.Apply(new Model_SharedProgressStatus("Reading the lists…"));

        viewModel.IsIndeterminate.Should().BeTrue();
        viewModel.DetailText.Should().BeEmpty();
        viewModel.HasDetail.Should().BeFalse();
    }

    [Fact]
    public void Apply_ShouldShowTheBarAtItsFraction_WhenTheReportCountsItself()
    {
        var viewModel = new ViewModel_Shared_ProgressStatus();

        viewModel.Apply(new Model_SharedProgressStatus("Halfway…", Fraction: 0.5));

        viewModel.IsIndeterminate.Should().BeFalse();
        viewModel.Fraction.Should().Be(0.5);
    }

    [Fact]
    public void Apply_ShouldClampTheFraction_WhenTheReportOvershoots()
    {
        var viewModel = new ViewModel_Shared_ProgressStatus();

        viewModel.Apply(new Model_SharedProgressStatus("Almost…", Fraction: 1.4));

        viewModel.Fraction.Should().Be(1d);
    }

    [Fact]
    public void Apply_ShouldThrow_WhenTheReportIsMissing()
    {
        var viewModel = new ViewModel_Shared_ProgressStatus();

        var apply = () => viewModel.Apply(null!);

        apply.Should().Throw<ArgumentNullException>();
    }
}
