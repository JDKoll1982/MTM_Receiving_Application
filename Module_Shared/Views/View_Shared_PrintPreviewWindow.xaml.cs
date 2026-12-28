using System;
using System.ComponentModel;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media.Imaging;
using MTM_Receiving_Application.Module_Core.Helpers.UI;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.ViewModels;

namespace MTM_Receiving_Application.Module_Shared.Views;

/// <summary>
/// The one preview window: it shows the pages the job produced and sends the same job when the operator
/// presses Print. The code-behind only converts the page to an image source and forwards the two
/// gestures; every decision is the view model's.
/// </summary>
public sealed partial class View_Shared_PrintPreviewWindow : Window
{
    /// <summary>Creates the window for one job.</summary>
    /// <param name="viewModel">The preview's view model.</param>
    /// <param name="showHelp">Shows the printing help topic, hosted in this window.</param>
    public View_Shared_PrintPreviewWindow(
        ViewModel_Shared_PrintPreview viewModel,
        Func<XamlRoot, Task>? showHelp = null
    )
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        ViewModel = viewModel;
        _showHelp = showHelp;

        // Start busy before the bindings are created, so the Print button is born disabled until the
        // first page image is ready to show.
        ViewModel.BeginPageLoad();
        InitializeComponent();

        // The toolbar needs its width: the printer, the range and the setup action share one row, and the
        // sheet below needs enough height to be read at fit-to-window.
        this.SetWindowSize(1380, 720);
        ViewModel.PreviewWindowHandle = WinRT.Interop.WindowNative.GetWindowHandle(this);

        ViewModel.PropertyChanged += OnViewModelPropertyChanged;
        Closed += (_, _) => ViewModel.Dismiss();

        // The window closes itself once the operator has dismissed it, never on the Print click: the
        // outcome is reported in the strip first (FR-011).
        _ = ViewModel.Completion.ContinueWith(
            _ => DispatcherQueue.TryEnqueue(Close),
            TaskScheduler.Default
        );

        _ = ShowCurrentPageAsync();
    }

    /// <summary>The preview's view model.</summary>
    public ViewModel_Shared_PrintPreview ViewModel { get; }

    private readonly Func<XamlRoot, Task>? _showHelp;
    private readonly SemaphoreSlim _pageImageGate = new(1, 1);
    private int _pageLoadsInProgress;
    private int _pageLoadVersion;

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(ViewModel_Shared_PrintPreview.CurrentPageImage))
        {
            _ = ShowCurrentPageAsync();
        }
    }

    private async Task ShowCurrentPageAsync()
    {
        var version = ++_pageLoadVersion;
        _pageLoadsInProgress++;
        ViewModel.BeginPageLoad();

        try
        {
            var page = ViewModel.CurrentPageImage;

            if (version != _pageLoadVersion)
            {
                return;
            }

            if (page is null)
            {
                PageImage.Source = null;
                return;
            }

            // The page arrives in the printer's device pixels (a Letter sheet at 600 dpi is 6599 pixels
            // wide), so it is rasterised to a screen-sized image of the same sheet rather than shown as a
            // corner of a gigantic one. Encoding runs off the UI thread so the window opens and stays
            // responsive while the image is prepared. A GDI+ image can only be drawn by one thread at a
            // time, so a newer page waits for the in-flight encode instead of drawing the same image twice.
            await _pageImageGate.WaitAsync();

            try
            {
                if (version != _pageLoadVersion)
                {
                    return;
                }

                using var encoded = await Task.Run(
                    () => Helper_PreviewPageImage.EncodePng(page)
                );

                if (version != _pageLoadVersion)
                {
                    return;
                }

                using var stream = encoded.AsRandomAccessStream();

                var source = new BitmapImage();
                await source.SetSourceAsync(stream);

                if (version != _pageLoadVersion)
                {
                    return;
                }

                PageImage.Source = source;
            }
            finally
            {
                _pageImageGate.Release();
            }
        }
        finally
        {
            _pageLoadsInProgress--;

            if (_pageLoadsInProgress == 0)
            {
                ViewModel.EndPageLoad();
            }
        }
    }

    private void OnPrintClick(object sender, RoutedEventArgs args)
    {
        // Once the job has gone out the same button closes the window, so the operator reads the outcome
        // here rather than after it has gone. A send that failed leaves the window open on the reason, so
        // the same button is the second attempt (FR-011).
        if (ViewModel.HasSent)
        {
            ViewModel.Dismiss();
            return;
        }

        _ = ViewModel.PrintAsync();
    }

    private void OnCloseClick(object sender, RoutedEventArgs args) => ViewModel.Dismiss();

    private async void OnHelpClick(object sender, RoutedEventArgs args)
    {
        if (_showHelp is not null)
        {
            await _showHelp(Content.XamlRoot);
        }
    }

    private async void OnExportClick(object sender, RoutedEventArgs args)
    {
        var path = await PickWorkbookPathAsync();

        if (path is null)
        {
            return;
        }

        await ViewModel.ExportTableAsync(path);
    }

    /// <summary>
    /// Asks where the workbook goes. The code-behind only shows the picker; what is written, with which
    /// columns and in what order, is the view model's.
    /// </summary>
    private async Task<string?> PickWorkbookPathAsync()
    {
        var picker = new Windows.Storage.Pickers.FileSavePicker
        {
            SuggestedStartLocation = Windows.Storage.Pickers.PickerLocationId.DocumentsLibrary,
            SuggestedFileName = ViewModel.Title,
            DefaultFileExtension = ".xlsx",
        };
        picker.FileTypeChoices.Add(
            "Excel workbook",
            new System.Collections.Generic.List<string> { ".xlsx" }
        );

        WinRT.Interop.InitializeWithWindow.Initialize(
            picker,
            WinRT.Interop.WindowNative.GetWindowHandle(this)
        );

        var file = await picker.PickSaveFileAsync();

        return file?.Path;
    }
}
