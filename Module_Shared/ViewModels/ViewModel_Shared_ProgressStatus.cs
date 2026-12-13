using System;
using CommunityToolkit.Mvvm.ComponentModel;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_Shared.ViewModels;

/// <summary>
/// The status window's view model: what the work is, what it is doing now, and a bar that is
/// indeterminate until a step can say how far through it is.
/// </summary>
public partial class ViewModel_Shared_ProgressStatus : ObservableObject
{
    /// <summary>What the work is, shown as the window's own heading.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTitle))]
    public partial string Title { get; set; } = string.Empty;

    /// <summary>What is happening now.</summary>
    [ObservableProperty]
    public partial string StatusText { get; set; } = "Starting…";

    /// <summary>A sentence under the status, such as what the step covers.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDetail))]
    public partial string DetailText { get; set; } = string.Empty;

    /// <summary>True while the step cannot say how much of itself is done.</summary>
    [ObservableProperty]
    public partial bool IsIndeterminate { get; set; } = true;

    /// <summary>How much of the step is done, from 0 to 1, when it can say.</summary>
    [ObservableProperty]
    public partial double Fraction { get; set; }

    /// <summary>True when there is a heading to show.</summary>
    public bool HasTitle => Title.Length > 0;

    /// <summary>True when there is a sentence under the status to show.</summary>
    public bool HasDetail => DetailText.Length > 0;

    /// <summary>
    /// Applies one progress report. A report with no fraction leaves the bar indeterminate, which is the
    /// honest answer for work nobody counted.
    /// </summary>
    /// <param name="update">The report to show.</param>
    public void Apply(Model_SharedProgressStatus update)
    {
        ArgumentNullException.ThrowIfNull(update);

        StatusText = update.Status ?? string.Empty;
        DetailText = update.Detail ?? string.Empty;
        IsIndeterminate = update.Fraction is null;
        Fraction = Math.Clamp(update.Fraction ?? 0d, 0d, 1d);
    }
}
