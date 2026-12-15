using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using MTM_Receiving_Application.Module_Core.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Dialogs;
using Windows.UI;

namespace MTM_Receiving_Application.Module_Shared.Views;

/// <summary>
/// Confirmation modal that previews the queued rows Clear Label Data is about to archive.
/// </summary>
public sealed partial class View_Shared_ClearLabelDataDialog : ContentDialog
{
    public Model_Shared_ClearLabelDataDialogRequest Request { get; }

    public View_Shared_ClearLabelDataDialog(Model_Shared_ClearLabelDataDialogRequest request)
    {
        Request = request ?? throw new ArgumentNullException(nameof(request));
        InitializeComponent();
        Title = request.Title;
        PrimaryButtonText = request.ConfirmText;
        CloseButtonText = request.CancelText;
        Helper_UI_ContentDialogTheme.ApplyTheme(this);
        ApplyModeAppearance();
    }

    private void ApplyModeAppearance()
    {
        if (!Request.IsDangerMode)
        {
            return;
        }

        var dangerBrush = ResolveBrush(
            "SystemFillColorCriticalBrush",
            Color.FromArgb(255, 0xC4, 0x2B, 0x1C)
        );
        HeaderCard.BorderBrush = dangerBrush;
        HeaderIconBadge.Background = dangerBrush;
        ScopeBadge.Background = dangerBrush;
        HeaderIcon.Glyph = "\uE7BA";

        if (Resources.TryGetValue("DangerDialogPrimaryButtonStyle", out var style))
        {
            PrimaryButtonStyle = (Style)style;
        }
    }

    private static Brush ResolveBrush(string key, Color fallback)
    {
        if (
            Application.Current?.Resources is { } resources
            && resources.TryGetValue(key, out var resolved)
            && resolved is Brush brush
        )
        {
            return brush;
        }

        return new SolidColorBrush(fallback);
    }
}
