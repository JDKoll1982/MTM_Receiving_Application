using System;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Shared.ViewModels;

namespace MTM_Receiving_Application.Module_Shared.Views;

/// <summary>
/// The shared status surface: what the work is, what it is doing, and how far through it is. It is
/// hosted by <see cref="View_Shared_ProgressStatusWindow"/> and carries no controls of its own, because
/// the work it reports closes it.
/// </summary>
public sealed partial class View_Shared_ProgressStatusPage : Page
{
    /// <summary>Creates the status surface.</summary>
    /// <param name="viewModel">The status to show.</param>
    public View_Shared_ProgressStatusPage(ViewModel_Shared_ProgressStatus viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        ViewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();
    }

    /// <summary>The status shown.</summary>
    public ViewModel_Shared_ProgressStatus ViewModel { get; }
}
