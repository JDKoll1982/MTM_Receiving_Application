using System;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Windows.System;
using Windows.UI.Core;

namespace MTM_Receiving_Application.Module_Shared.Views.Controls;

/// <summary>
/// A picture that opens an enlarged view over the page. Where the picture sits inside a button or a
/// list row that acts on a click, Shift+click opens the view so the plain click still belongs to the card.
/// </summary>
public sealed partial class Control_Shared_ClickToEnlargeImage : UserControl
{
    public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(
        nameof(Source),
        typeof(ImageSource),
        typeof(Control_Shared_ClickToEnlargeImage),
        new PropertyMetadata(null)
    );

    public static readonly DependencyProperty StretchProperty = DependencyProperty.Register(
        nameof(Stretch),
        typeof(Stretch),
        typeof(Control_Shared_ClickToEnlargeImage),
        new PropertyMetadata(Stretch.Uniform)
    );

    public static readonly DependencyProperty ThumbnailOpacityProperty = DependencyProperty.Register(
        nameof(ThumbnailOpacity),
        typeof(double),
        typeof(Control_Shared_ClickToEnlargeImage),
        new PropertyMetadata(1.0)
    );

    public static readonly DependencyProperty CaptionProperty = DependencyProperty.Register(
        nameof(Caption),
        typeof(string),
        typeof(Control_Shared_ClickToEnlargeImage),
        new PropertyMetadata(string.Empty)
    );

    public static readonly DependencyProperty CaptionDetailProperty = DependencyProperty.Register(
        nameof(CaptionDetail),
        typeof(string),
        typeof(Control_Shared_ClickToEnlargeImage),
        new PropertyMetadata(string.Empty)
    );

    private readonly Control_Shared_ClickToEnlargeImageViewer _viewer;

    public Control_Shared_ClickToEnlargeImage()
    {
        InitializeComponent();

        _viewer = new Control_Shared_ClickToEnlargeImageViewer(
            this,
            EnlargedView,
            EnlargedBackdrop,
            EnlargedPicture,
            CloseButton,
            () => Source
        );

        Loaded += (_, _) => _viewer.ApplyAffordance();
        Unloaded += (_, _) => _viewer.Close();
        ThumbnailFrame.SizeChanged += OnThumbnailFrameSizeChanged;
    }

    public ImageSource? Source
    {
        get => (ImageSource?)GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    public Stretch Stretch
    {
        get => (Stretch)GetValue(StretchProperty);
        set => SetValue(StretchProperty, value);
    }

    public double ThumbnailOpacity
    {
        get => (double)GetValue(ThumbnailOpacityProperty);
        set => SetValue(ThumbnailOpacityProperty, value);
    }

    /// <summary>Primary line shown beneath the enlarged picture, such as the part ID.</summary>
    public string Caption
    {
        get => (string)GetValue(CaptionProperty);
        set => SetValue(CaptionProperty, value);
    }

    /// <summary>Secondary line shown under the caption, such as the dunnage category.</summary>
    public string CaptionDetail
    {
        get => (string)GetValue(CaptionDetailProperty);
        set => SetValue(CaptionDetailProperty, value);
    }

    /// <summary>Whether Shift is down for the current gesture, for pages that guard a card click.</summary>
    public static bool IsShiftKeyDown()
    {
        try
        {
            return (
                    InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Shift)
                    & CoreVirtualKeyStates.Down
                ) == CoreVirtualKeyStates.Down;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private void OnThumbnailFrameSizeChanged(object sender, SizeChangedEventArgs e) =>
        ThumbnailFrame.Clip = new RectangleGeometry
        {
            Rect = new Rect(0, 0, e.NewSize.Width, e.NewSize.Height),
        };

    private void OnThumbnailPointerPressed(object sender, PointerRoutedEventArgs e) =>
        _viewer.HandlePointerPressed(e);

    private void OnThumbnailPointerReleased(object sender, PointerRoutedEventArgs e) =>
        _viewer.HandlePointerReleased(e);

    private void OnThumbnailTapped(object sender, TappedRoutedEventArgs e) =>
        _viewer.HandleTapped(e);

    private void OnEnlargedBackdropTapped(object sender, TappedRoutedEventArgs e) =>
        _viewer.Close();

    private void OnEnlargedPictureTapped(object sender, TappedRoutedEventArgs e) =>
        e.Handled = true;

    private void OnCloseClicked(object sender, RoutedEventArgs e) => _viewer.Close();

    private void OnEnlargedBackdropKeyDown(object sender, KeyRoutedEventArgs e) =>
        _viewer.HandleBackdropKeyDown(e);
}
