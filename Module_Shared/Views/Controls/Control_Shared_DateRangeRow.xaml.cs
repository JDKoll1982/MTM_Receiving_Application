using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace MTM_Receiving_Application.Module_Shared.Views.Controls;

/// <summary>
/// One date range drawn the same way everywhere: start and end boxes that stretch to the width
/// they are given, a centred "to" connector, and optional captions above each box.
/// </summary>
public sealed partial class Control_Shared_DateRangeRow : UserControl
{
    public static readonly DependencyProperty StartDateProperty = DependencyProperty.Register(
        nameof(StartDate),
        typeof(DateTimeOffset?),
        typeof(Control_Shared_DateRangeRow),
        new PropertyMetadata(null)
    );

    public static readonly DependencyProperty EndDateProperty = DependencyProperty.Register(
        nameof(EndDate),
        typeof(DateTimeOffset?),
        typeof(Control_Shared_DateRangeRow),
        new PropertyMetadata(null)
    );

    public static readonly DependencyProperty StartHeaderProperty = DependencyProperty.Register(
        nameof(StartHeader),
        typeof(string),
        typeof(Control_Shared_DateRangeRow),
        new PropertyMetadata("START DATE")
    );

    public static readonly DependencyProperty EndHeaderProperty = DependencyProperty.Register(
        nameof(EndHeader),
        typeof(string),
        typeof(Control_Shared_DateRangeRow),
        new PropertyMetadata("END DATE")
    );

    public static readonly DependencyProperty ConnectorTextProperty = DependencyProperty.Register(
        nameof(ConnectorText),
        typeof(string),
        typeof(Control_Shared_DateRangeRow),
        new PropertyMetadata("to")
    );

    public static readonly DependencyProperty StartPlaceholderProperty =
        DependencyProperty.Register(
            nameof(StartPlaceholder),
            typeof(string),
            typeof(Control_Shared_DateRangeRow),
            new PropertyMetadata("Start date")
        );

    public static readonly DependencyProperty EndPlaceholderProperty = DependencyProperty.Register(
        nameof(EndPlaceholder),
        typeof(string),
        typeof(Control_Shared_DateRangeRow),
        new PropertyMetadata("End date")
    );

    public static readonly DependencyProperty ShowHeadersProperty = DependencyProperty.Register(
        nameof(ShowHeaders),
        typeof(bool),
        typeof(Control_Shared_DateRangeRow),
        new PropertyMetadata(true, OnShowHeadersChanged)
    );

    public Control_Shared_DateRangeRow()
    {
        InitializeComponent();
        UpdateHeaderVisibility();
    }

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

    /// <summary>False on a page row that already has its own heading, such as a filter ribbon.</summary>
    public bool ShowHeaders
    {
        get => (bool)GetValue(ShowHeadersProperty);
        set => SetValue(ShowHeadersProperty, value);
    }

    private static void OnShowHeadersChanged(
        DependencyObject dependencyObject,
        DependencyPropertyChangedEventArgs args
    )
    {
        ((Control_Shared_DateRangeRow)dependencyObject).UpdateHeaderVisibility();
    }

    private void UpdateHeaderVisibility()
    {
        if (StartHeaderTextBlock is null)
        {
            return;
        }

        var visibility = ShowHeaders ? Visibility.Visible : Visibility.Collapsed;
        StartHeaderTextBlock.Visibility = visibility;
        EndHeaderTextBlock.Visibility = visibility;
    }
}
