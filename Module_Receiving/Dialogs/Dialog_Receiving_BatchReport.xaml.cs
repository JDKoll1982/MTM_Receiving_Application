using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Core.Helpers;
using MTM_Receiving_Application.Module_Receiving.ViewModels;
using Windows.Storage.Pickers;

namespace MTM_Receiving_Application.Module_Receiving.Dialogs;

/// <summary>
/// Confirms the batch report, prints it through the one preview and saves the same pages as a PDF.
/// </summary>
/// <remarks>
/// This surface shows no page of its own: the report is reviewed where it is printed. The code-behind
/// only picks the PDF's destination and parents the preview to the application window; what the report
/// says, and whether it could be built, stays in the view model.
/// </remarks>
public sealed partial class Dialog_Receiving_BatchReport : ContentDialog
{
    /// <summary>The dialog's view model.</summary>
    public ViewModel_Receiving_BatchReport ViewModel { get; }

    /// <summary>Creates the dialog.</summary>
    /// <param name="viewModel">The view model holding the built report.</param>
    public Dialog_Receiving_BatchReport(ViewModel_Receiving_BatchReport viewModel)
    {
        ViewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));

        InitializeComponent();
        Helper_UI_ContentDialogTheme.ApplyTheme(this);
        ViewModel.GetWindowHandle = GetMainWindowHandle;
        Opened += OnDialogOpened;
    }

    private void OnDialogOpened(ContentDialog sender, ContentDialogOpenedEventArgs args) =>
        ViewModel.Build();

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

            // The PDF is written from the same document the preview shows and the printer receives.
            await ViewModel.SavePdfAsync(filePath);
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

    private void RetryButton_Click(object sender, RoutedEventArgs e) => ViewModel.Build();

    /// <summary>The application window a print is parented to.</summary>
    private static IntPtr GetMainWindowHandle() =>
        App.MainWindow is { } owner ? WinRT.Interop.WindowNative.GetWindowHandle(owner) : IntPtr.Zero;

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
