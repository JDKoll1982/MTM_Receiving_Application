using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Core.Helpers;
using MTM_Receiving_Application.Module_Receiving.ViewModels;
using Windows.Storage.Pickers;
using Windows.UI;

namespace MTM_Receiving_Application.Module_Receiving.Dialogs;

/// <summary>
/// Shows the batch report in a WebView2 preview with print and Save as PDF actions.
/// </summary>
/// <remarks>
/// The code-behind does one job: it hosts the WebView2 and drives that host's own print and PDF
/// calls. What the report says, and whether it could be built, stays in the view model.
/// </remarks>
public sealed partial class Dialog_Receiving_BatchReport : ContentDialog
{
    private Task _previewReady = Task.CompletedTask;

    public ViewModel_Receiving_BatchReport ViewModel { get; }

    public Dialog_Receiving_BatchReport(ViewModel_Receiving_BatchReport viewModel)
    {
        ViewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));

        InitializeComponent();
        Helper_UI_ContentDialogTheme.ApplyTheme(this);
        Opened += OnDialogOpened;
    }

    private async void OnDialogOpened(ContentDialog sender, ContentDialogOpenedEventArgs args)
    {
        ViewModel.Build();
        _previewReady = LoadPreviewAsync();
        await _previewReady;
    }

    private async Task LoadPreviewAsync()
    {
        if (!ViewModel.HasDocument)
        {
            return;
        }

        try
        {
            ReportPreview.DefaultBackgroundColor = Color.FromArgb(255, 255, 255, 255);
            await ReportPreview.EnsureCoreWebView2Async();

            var navigation = new TaskCompletionSource<bool>(
                TaskCreationOptions.RunContinuationsAsynchronously
            );

            void OnNavigationCompleted(
                WebView2 sender,
                Microsoft.Web.WebView2.Core.CoreWebView2NavigationCompletedEventArgs e
            )
            {
                ReportPreview.NavigationCompleted -= OnNavigationCompleted;
                navigation.TrySetResult(e.IsSuccess);
            }

            ReportPreview.NavigationCompleted += OnNavigationCompleted;
            ReportPreview.NavigateToString(ViewModel.PreviewHtmlDocument);

            // Print-to-PDF reads the rendered page, so a save pressed before the page settles would
            // produce a blank sheet. Wait for the navigation, but never hang the dialog on it.
            var settled = await Task.WhenAny(
                navigation.Task,
                Task.Delay(TimeSpan.FromSeconds(10))
            );
            if (settled != navigation.Task)
            {
                ReportPreview.NavigationCompleted -= OnNavigationCompleted;
            }
        }
        catch (Exception)
        {
            // The plain text carries the same facts, so a machine without WebView2 still shows the
            // report instead of an empty box.
            ReportPreview.Visibility = Visibility.Collapsed;
            ReportFallbackBox.Visibility = Visibility.Visible;
        }
    }

    private async void RetryButton_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.Build();
        _previewReady = LoadPreviewAsync();
        await _previewReady;
    }

    private async void OnPrintClick(
        ContentDialog sender,
        ContentDialogButtonClickEventArgs args
    )
    {
        args.Cancel = true;

        if (!ViewModel.HasDocument)
        {
            return;
        }

        var deferral = args.GetDeferral();
        try
        {
            var filePath = await ViewModel.WritePrintablePageAsync();
            Process.Start(new ProcessStartInfo(filePath) { UseShellExecute = true });
        }
        catch (Exception)
        {
            ViewModel.NotePrintFailed();
        }
        finally
        {
            deferral.Complete();
        }
    }

    private async void OnSaveAsPdfClick(
        ContentDialog sender,
        ContentDialogButtonClickEventArgs args
    )
    {
        args.Cancel = true;

        if (!ViewModel.HasDocument)
        {
            return;
        }

        var deferral = args.GetDeferral();
        try
        {
            var filePath = await PickPdfPathAsync();
            if (filePath is null)
            {
                return;
            }

            await _previewReady;
            await ReportPreview.EnsureCoreWebView2Async();
            var printSettings = ReportPreview.CoreWebView2.Environment.CreatePrintSettings();
            var saved = await ReportPreview.CoreWebView2.PrintToPdfAsync(filePath, printSettings);

            if (saved)
            {
                ViewModel.NotePdfSaved(filePath);
            }
            else
            {
                ViewModel.NotePdfFailed();
            }
        }
        catch (Exception)
        {
            ViewModel.NotePdfFailed();
        }
        finally
        {
            deferral.Complete();
        }
    }

    private async Task<string?> PickPdfPathAsync()
    {
        var picker = new FileSavePicker
        {
            SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
            SuggestedFileName = ViewModel.SuggestedFileName,
            DefaultFileExtension = ".pdf",
        };
        picker.FileTypeChoices.Add("PDF", new List<string> { ".pdf" });

        if (App.MainWindow is null)
        {
            return null;
        }

        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(App.MainWindow);
        WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);

        var file = await picker.PickSaveFileAsync();
        return file?.Path;
    }
}
