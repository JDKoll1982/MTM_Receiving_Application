using System;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.WinUI.UI.Controls;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Shared.ViewModels;

namespace MTM_Receiving_Application.Module_Shared.Views;

/// <summary>
/// The one print control for labels already saved on a module's label data table, as the content of its own
/// window. It raises <see cref="CloseRequested"/> once the operator is done, and the window that hosts it
/// closes; the view model decides everything else.
/// </summary>
public sealed partial class View_Shared_PrintSavedLabelsPage : Page
{
    /// <summary>Creates the control's surface.</summary>
    /// <param name="viewModel">The control's view model.</param>
    public View_Shared_PrintSavedLabelsPage(ViewModel_Shared_PrintSavedLabels viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        ViewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();

        // The Close button runs the view model's dismiss command, which completes its own task; watching
        // that task is what lets the window close, whichever way the view model was dismissed.
        _ = viewModel.Completion.ContinueWith(
            _ => DispatcherQueue.TryEnqueue(() => CloseRequested?.Invoke(this, EventArgs.Empty)),
            TaskScheduler.Default
        );
    }

    /// <summary>The control's view model.</summary>
    public ViewModel_Shared_PrintSavedLabels ViewModel { get; }

    /// <summary>Raised when the window that hosts this page should close.</summary>
    public event EventHandler? CloseRequested;

    /// <summary>
    /// Turns a heading click into the view model's sort: the first click on a column sorts it ascending,
    /// and the same heading again reverses it. The grid marks the column so the operator can see which
    /// one is ordering the table.
    /// </summary>
    private void SavedLabelsDataGrid_Sorting(object sender, DataGridColumnEventArgs e)
    {
        if (e.Column.Tag is not string columnKey || columnKey.Length == 0)
        {
            return;
        }

        var ascending = e.Column.SortDirection != DataGridSortDirection.Ascending;
        e.Column.SortDirection = ascending
            ? DataGridSortDirection.Ascending
            : DataGridSortDirection.Descending;

        if (sender is DataGrid grid)
        {
            foreach (var column in grid.Columns.Where(column => column != e.Column))
            {
                column.SortDirection = null;
            }
        }

        ViewModel.SortBy(columnKey, ascending);
    }
}
