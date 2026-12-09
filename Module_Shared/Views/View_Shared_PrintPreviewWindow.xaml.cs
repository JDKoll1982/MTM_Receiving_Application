using System;
using System.ComponentModel;
using System.Drawing.Imaging;
using System.IO;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media.Imaging;
using MTM_Receiving_Application.Module_Shared.ViewModels;
using Windows.Storage.Streams;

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
    public View_Shared_PrintPreviewWindow(ViewModel_Shared_PrintPreview viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        ViewModel = viewModel;
        InitializeComponent();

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

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(ViewModel_Shared_PrintPreview.CurrentPageImage))
        {
            _ = ShowCurrentPageAsync();
        }
    }

    private async Task ShowCurrentPageAsync()
    {
        var page = ViewModel.CurrentPageImage;

        if (page is null)
        {
            PageImage.Source = null;
            return;
        }

        using var stream = new InMemoryRandomAccessStream();

        using (var bitmap = new System.Drawing.Bitmap(page))
        {
            bitmap.Save(stream.AsStreamForWrite(), ImageFormat.Png);
        }

        await stream.FlushAsync();
        stream.Seek(0);

        var source = new BitmapImage();
        await source.SetSourceAsync(stream);

        PageImage.Source = source;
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
