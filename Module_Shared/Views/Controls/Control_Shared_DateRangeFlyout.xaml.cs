using System;
using System.Windows.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace MTM_Receiving_Application.Module_Shared.Views.Controls;

/// <summary>
/// The single date-range flyout body used by every date filter in the app. It owns the layout
/// that made the old per-page copies drift: labelled start/end pickers that stretch to the popup
/// edges, a centred "to" connector, an optional preset area, and the apply action.
/// </summary>
public sealed partial class Control_Shared_DateRangeFlyout : UserControl
{
    public static readonly DependencyProperty StartDateProperty = DependencyProperty.Register(
        nameof(StartDate),
        typeof(DateTimeOffset?),
        typeof(Control_Shared_DateRangeFlyout),
        new PropertyMetadata(null)
    );

    public static readonly DependencyProperty EndDateProperty = DependencyProperty.Register(
        nameof(EndDate),
        typeof(DateTimeOffset?),
        typeof(Control_Shared_DateRangeFlyout),
        new PropertyMetadata(null)
    );

    public static readonly DependencyProperty StartHeaderProperty = DependencyProperty.Register(
        nameof(StartHeader),
        typeof(string),
        typeof(Control_Shared_DateRangeFlyout),
        new PropertyMetadata("START DATE")
    );

    public static readonly DependencyProperty EndHeaderProperty = DependencyProperty.Register(
        nameof(EndHeader),
        typeof(string),
        typeof(Control_Shared_DateRangeFlyout),
        new PropertyMetadata("END DATE")
    );

    public static readonly DependencyProperty ConnectorTextProperty = DependencyProperty.Register(
        nameof(ConnectorText),
        typeof(string),
        typeof(Control_Shared_DateRangeFlyout),
        new PropertyMetadata("to")
    );

    public static readonly DependencyProperty StartPlaceholderProperty =
        DependencyProperty.Register(
            nameof(StartPlaceholder),
            typeof(string),
            typeof(Control_Shared_DateRangeFlyout),
            new PropertyMetadata("Start date")
        );

    public static readonly DependencyProperty EndPlaceholderProperty = DependencyProperty.Register(
        nameof(EndPlaceholder),
        typeof(string),
        typeof(Control_Shared_DateRangeFlyout),
        new PropertyMetadata("End date")
    );

    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title),
        typeof(string),
        typeof(Control_Shared_DateRangeFlyout),
        new PropertyMetadata(string.Empty, OnOptionalSectionChanged)
    );

    public static readonly DependencyProperty FooterTextProperty = DependencyProperty.Register(
        nameof(FooterText),
        typeof(string),
        typeof(Control_Shared_DateRangeFlyout),
        new PropertyMetadata(string.Empty, OnOptionalSectionChanged)
    );

    public static readonly DependencyProperty PresetContentProperty = DependencyProperty.Register(
        nameof(PresetContent),
        typeof(object),
        typeof(Control_Shared_DateRangeFlyout),
        new PropertyMetadata(null, OnOptionalSectionChanged)
    );

    public static readonly DependencyProperty ApplyButtonTextProperty = DependencyProperty.Register(
        nameof(ApplyButtonText),
        typeof(string),
        typeof(Control_Shared_DateRangeFlyout),
        new PropertyMetadata("Apply Date Range")
    );

    public static readonly DependencyProperty ApplyCommandProperty = DependencyProperty.Register(
        nameof(ApplyCommand),
        typeof(ICommand),
        typeof(Control_Shared_DateRangeFlyout),
        new PropertyMetadata(null)
    );

    public static readonly DependencyProperty ApplyCommandParameterProperty =
        DependencyProperty.Register(
            nameof(ApplyCommandParameter),
            typeof(object),
            typeof(Control_Shared_DateRangeFlyout),
            new PropertyMetadata(null)
        );

    public static readonly DependencyProperty SecondaryButtonTextProperty =
        DependencyProperty.Register(
            nameof(SecondaryButtonText),
            typeof(string),
            typeof(Control_Shared_DateRangeFlyout),
            new PropertyMetadata(string.Empty, OnOptionalSectionChanged)
        );

    public static readonly DependencyProperty SecondaryCommandProperty =
        DependencyProperty.Register(
            nameof(SecondaryCommand),
            typeof(ICommand),
            typeof(Control_Shared_DateRangeFlyout),
            new PropertyMetadata(null)
        );

    public Control_Shared_DateRangeFlyout()
    {
        InitializeComponent();
        UpdateOptionalSections();
    }

    /// <summary>Raised after the apply command runs, so the hosting page can close the flyout.</summary>
    public event EventHandler? Applied;

    /// <summary>Raised after the optional secondary command runs, so the hosting page can close the flyout.</summary>
    public event EventHandler? SecondaryClicked;

    public DateTimeOffset? StartDate
    {
        get => (DateTimeOffset?)GetValue(StartDateProperty);
        set => SetValue(StartDateProperty, value);
    }

    public DateTimeOffset? EndDate
    {
        get => (DateTimeOffset?)GetValue(EndDateProperty);
        set => SetValue(EndDateProperty, value);
    }

    public string StartHeader
    {
        get => (string)GetValue(StartHeaderProperty);
        set => SetValue(StartHeaderProperty, value);
    }

    public string EndHeader
    {
        get => (string)GetValue(EndHeaderProperty);
        set => SetValue(EndHeaderProperty, value);
    }

    public string ConnectorText
    {
        get => (string)GetValue(ConnectorTextProperty);
        set => SetValue(ConnectorTextProperty, value);
    }

    public string StartPlaceholder
    {
        get => (string)GetValue(StartPlaceholderProperty);
        set => SetValue(StartPlaceholderProperty, value);
    }

    public string EndPlaceholder
    {
        get => (string)GetValue(EndPlaceholderProperty);
        set => SetValue(EndPlaceholderProperty, value);
    }

    /// <summary>Optional heading shown above the date row.</summary>
    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>Optional caption shown between the presets and the apply button.</summary>
    public string FooterText
    {
        get => (string)GetValue(FooterTextProperty);
        set => SetValue(FooterTextProperty, value);
    }

    /// <summary>
    /// Optional quick-range UI (a preset button row or a drop-down), hosted between the date row
    /// and the apply button. Its content stretches with the popup.
    /// </summary>
    public object? PresetContent
    {
        get => GetValue(PresetContentProperty);
        set => SetValue(PresetContentProperty, value);
    }

    public string ApplyButtonText
    {
        get => (string)GetValue(ApplyButtonTextProperty);
        set => SetValue(ApplyButtonTextProperty, value);
    }

    public ICommand? ApplyCommand
    {
        get => (ICommand?)GetValue(ApplyCommandProperty);
        set => SetValue(ApplyCommandProperty, value);
    }

    public object? ApplyCommandParameter
    {
        get => GetValue(ApplyCommandParameterProperty);
        set => SetValue(ApplyCommandParameterProperty, value);
    }

    /// <summary>Optional second action beside the apply button, hidden while its text is empty.</summary>
    public string SecondaryButtonText
    {
        get => (string)GetValue(SecondaryButtonTextProperty);
        set => SetValue(SecondaryButtonTextProperty, value);
    }

    public ICommand? SecondaryCommand
    {
        get => (ICommand?)GetValue(SecondaryCommandProperty);
        set => SetValue(SecondaryCommandProperty, value);
    }

    private static void OnOptionalSectionChanged(
        DependencyObject dependencyObject,
        DependencyPropertyChangedEventArgs args
    )
    {
        ((Control_Shared_DateRangeFlyout)dependencyObject).UpdateOptionalSections();
    }

    private void UpdateOptionalSections()
    {
        if (TitleTextBlock is null)
        {
            return;
        }

        TitleTextBlock.Visibility = IsBlank(Title) ? Visibility.Collapsed : Visibility.Visible;
        FooterTextBlock.Visibility = IsBlank(FooterText)
            ? Visibility.Collapsed
            : Visibility.Visible;
        PresetContentPresenter.Visibility =
            PresetContent is null ? Visibility.Collapsed : Visibility.Visible;
        SecondaryButton.Visibility = IsBlank(SecondaryButtonText)
            ? Visibility.Collapsed
            : Visibility.Visible;
    }

    private static bool IsBlank(string? value) => string.IsNullOrWhiteSpace(value);

    private void ApplyButton_Click(object sender, RoutedEventArgs e)
    {
        if (ApplyCommand is { } command && command.CanExecute(ApplyCommandParameter))
        {
            command.Execute(ApplyCommandParameter);
        }

        Applied?.Invoke(this, EventArgs.Empty);
    }

    private void SecondaryButton_Click(object sender, RoutedEventArgs e)
    {
        if (SecondaryCommand is { } command && command.CanExecute(null))
        {
            command.Execute(null);
        }

        SecondaryClicked?.Invoke(this, EventArgs.Empty);
    }
}
