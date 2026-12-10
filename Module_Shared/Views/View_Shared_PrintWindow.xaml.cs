using System;
using System.ComponentModel;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using MTM_Receiving_Application.Module_Core.Helpers.UI;
using MTM_Receiving_Application.Module_Shared.ViewModels.PrintWindow;
using MTM_Receiving_Application.Module_Shared.Views.Controls.PrintWindow;

namespace MTM_Receiving_Application.Module_Shared.Views;

/// <summary>
/// The shell of the one print window: it shows the page the requester needs and nothing else, so a
/// print never rearranges the page that asked for it. The code-behind only chooses the view for the
/// page the view model selected; every action is the page's own.
/// </summary>
public sealed partial class View_Shared_PrintWindow : Window
{
    /// <summary>Creates the window for one surface's print control.</summary>
    /// <param name="viewModel">The window's view model.</param>
    public View_Shared_PrintWindow(ViewModel_Shared_PrintWindow viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        ViewModel = viewModel;
        InitializeComponent();

        Title = viewModel.Title;

        // Wide enough for the rail, a summary card and the footer actions side by side, tall enough for a
        // page that carries both a card and a result strip.
        this.SetWindowSize(1040, 720);

        ViewModel.PropertyChanged += OnViewModelPropertyChanged;
        Closed += (_, _) => ViewModel.Dismiss();

        // The window closes itself once the operator has dismissed it, so a page never has to know how
        // the window ends.
        _ = ViewModel.Completion.ContinueWith(
            _ => DispatcherQueue.TryEnqueue(Close),
            TaskScheduler.Default
        );

        ShowPage(ViewModel.SelectedPageViewModel);
    }

    /// <summary>The print window's view model.</summary>
    public ViewModel_Shared_PrintWindow ViewModel { get; }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(ViewModel_Shared_PrintWindow.SelectedPageViewModel))
        {
            ShowPage(ViewModel.SelectedPageViewModel);
        }
    }

    /// <summary>
    /// Puts the selected page's view on screen. The page's own view model decides what the page offers;
    /// the window only knows which view shows it.
    /// </summary>
    private void ShowPage(ViewModel_Shared_PrintWindowPage? page)
    {
        PageContent.Content = page switch
        {
            ViewModel_Shared_PrintWindowPageSettings settings => OpenSettingsPage(settings),
            ViewModel_Shared_PrintWindowPageMiniLabels miniLabels =>
                new Control_Shared_PrintWindowPageMiniLabels { ViewModel = miniLabels },
            ViewModel_Shared_PrintWindowPageLabels labels =>
                new Control_Shared_PrintWindowPageLabels { ViewModel = labels },
            ViewModel_Shared_PrintWindowPageCards cards =>
                new Control_Shared_PrintWindowPageCards { ViewModel = cards },
            ViewModel_Shared_PrintWindowPageDocument document =>
                new Control_Shared_PrintWindowPageDocument { ViewModel = document },
            _ => null,
        };
    }

    /// <summary>
    /// Shows the setup page and reads the setup it shows. The read is started here because the page is
    /// only built when it is first selected.
    /// </summary>
    private static Control_Shared_PrintWindowPageSettings OpenSettingsPage(
        ViewModel_Shared_PrintWindowPageSettings settings
    )
    {
        var page = new Control_Shared_PrintWindowPageSettings { ViewModel = settings };
        _ = settings.LoadAsync();

        return page;
    }

    private void OnEscapeInvoked(
        KeyboardAccelerator sender,
        KeyboardAcceleratorInvokedEventArgs args
    )
    {
        // The window is the whole surface, so Escape leaves it the way the title bar's close does.
        args.Handled = true;
        ViewModel.Dismiss();
    }

    private void OnHelpClick(object sender, RoutedEventArgs args) =>
        ViewModel.SelectedPageViewModel?.OpenHelpCommand.Execute(null);

    private void OnPrintClick(object sender, RoutedEventArgs args) =>
        ViewModel.SelectedPageViewModel?.PrintCommand.Execute(null);

    private void OnPreviewClick(object sender, RoutedEventArgs args) =>
        ViewModel.SelectedPageViewModel?.PreviewCommand.Execute(null);
}
