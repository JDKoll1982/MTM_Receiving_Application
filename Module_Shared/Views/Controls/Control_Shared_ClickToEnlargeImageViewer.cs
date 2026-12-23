using System;
using Microsoft.UI.Xaml;
using MTM_Receiving_Application.Module_Shared.Services;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Windows.System;

namespace MTM_Receiving_Application.Module_Shared.Views.Controls;

/// <summary>
/// The enlarged view behind <see cref="Control_Shared_ClickToEnlargeImage"/>: the popup sizing, the
/// Shift+click gesture for pictures inside clickable cards, and the three ways out (backdrop, X, Esc).
/// </summary>
internal sealed class Control_Shared_ClickToEnlargeImageViewer
{
    private const double PictureMargin = 64;

    private readonly FrameworkElement _owner;
    private readonly Popup _popup;
    private readonly FrameworkElement _backdrop;
    private readonly FrameworkElement _picture;
    private readonly Control _closeButton;
    private readonly Func<ImageSource?> _source;

    private XamlRoot? _sizedRoot;

    /// <summary>Remembers that the press opened the view so the release and tap that follow are claimed too.</summary>
    private bool _enlargedOnPress;

    public Control_Shared_ClickToEnlargeImageViewer(
        FrameworkElement owner,
        Popup popup,
        FrameworkElement backdrop,
        FrameworkElement picture,
        Control closeButton,
        Func<ImageSource?> source)
    {
        _owner = owner ?? throw new ArgumentNullException(nameof(owner));
        _popup = popup ?? throw new ArgumentNullException(nameof(popup));
        _backdrop = backdrop ?? throw new ArgumentNullException(nameof(backdrop));
        _picture = picture ?? throw new ArgumentNullException(nameof(picture));
        _closeButton = closeButton ?? throw new ArgumentNullException(nameof(closeButton));
        _source = source ?? throw new ArgumentNullException(nameof(source));
    }

    public void ApplyAffordance()
    {
        var hint = IsEnlargingOffered
            ? IsClickSpokenFor
                ? "Shift+click to view the full image"
                : "Click to view the full image"
            : null;

        TooltipBehavior.SetFallbackText(_owner, hint);
        AutomationProperties.SetName(_closeButton, "Close image");
        TooltipBehavior.SetFallbackText(_closeButton, "Close image");
    }

    public void HandlePointerPressed(PointerRoutedEventArgs e)
    {
        ApplyAffordance();

        if (!IsEnlargingOffered || !IsClickSpokenFor || !IsShiftHeld(e) || _owner.XamlRoot is null)
        {
            return;
        }

        _enlargedOnPress = true;
        Show();
        e.Handled = true;
    }

    public void HandlePointerReleased(PointerRoutedEventArgs e)
    {
        if (_enlargedOnPress)
        {
            e.Handled = true;
        }
    }

    public void HandleTapped(TappedRoutedEventArgs e)
    {
        if (_enlargedOnPress)
        {
            _enlargedOnPress = false;
            e.Handled = true;
            return;
        }

        ApplyAffordance();
        if (!IsEnlargingOffered || IsClickSpokenFor || _owner.XamlRoot is null)
        {
            return;
        }

        Show();
    }

    public void HandleBackdropKeyDown(KeyRoutedEventArgs e)
    {
        if (e.Key != VirtualKey.Escape)
        {
            return;
        }

        Close();
        e.Handled = true;
    }

    public void Show()
    {
        if (_popup.IsOpen)
        {
            return;
        }

        SizeToPage();
        _popup.IsOpen = true;
        _closeButton.Focus(FocusState.Programmatic);
    }

    public void Close()
    {
        if (!_popup.IsOpen)
        {
            return;
        }

        _popup.IsOpen = false;
        _enlargedOnPress = false;

        if (_sizedRoot is not null)
        {
            _sizedRoot.Changed -= OnPageSizeChanged;
            _sizedRoot = null;
        }
    }

    private void SizeToPage()
    {
        if (_owner.XamlRoot is not { } page)
        {
            return;
        }

        var width = Math.Ceiling(page.Size.Width);
        var height = Math.Ceiling(page.Size.Height);

        _backdrop.Width = width;
        _backdrop.Height = height;
        _picture.MaxWidth = Math.Max(1, width - (2 * PictureMargin));
        _picture.MaxHeight = Math.Max(1, height - (2 * PictureMargin));

        if (_popup.Parent is UIElement host && page.Content is UIElement content)
        {
            var origin = host.TransformToVisual(content).TransformPoint(new Point(0, 0));
            _popup.HorizontalOffset = -origin.X;
            _popup.VerticalOffset = -origin.Y;
        }

        if (_sizedRoot is null)
        {
            _sizedRoot = page;
            _sizedRoot.Changed += OnPageSizeChanged;
        }
    }

    private void OnPageSizeChanged(XamlRoot sender, XamlRootChangedEventArgs args) => SizeToPage();

    private bool IsEnlargingOffered => _source() is not null;

    /// <summary>
    /// Whether a plain click belongs to the host around the picture: a button, or the nearest list
    /// that acts on a click. There the picture enlarges only with Shift+click.
    /// </summary>
    private bool IsClickSpokenFor
    {
        get
        {
            for (
                var ancestor = VisualTreeHelper.GetParent(_owner);
                ancestor is not null;
                ancestor = VisualTreeHelper.GetParent(ancestor)
            )
            {
                switch (ancestor)
                {
                    case ButtonBase:
                        return true;
                    case ListViewBase list:
                        return list.IsItemClickEnabled
                            || list.SelectionMode != ListViewSelectionMode.None;
                }
            }

            return false;
        }
    }

    private static bool IsShiftHeld(PointerRoutedEventArgs e)
    {
        if ((e.KeyModifiers & VirtualKeyModifiers.Shift) == VirtualKeyModifiers.Shift)
        {
            return true;
        }

        return Control_Shared_ClickToEnlargeImage.IsShiftKeyDown();
    }
}
