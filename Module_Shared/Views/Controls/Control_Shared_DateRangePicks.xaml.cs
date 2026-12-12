using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Shared.Helpers;

namespace MTM_Receiving_Application.Module_Shared.Views.Controls;

/// <summary>
/// The five quick picks a date range offers — Today, Yesterday, Week, Quarter, All. A pick fills both
/// ends and never applies anything by itself, so the host decides what "apply" means: the flyout's own
/// button, or a dialog's Apply beside it.
/// </summary>
public sealed partial class Control_Shared_DateRangePicks : UserControl
{
    public static readonly DependencyProperty StartDateProperty = DependencyProperty.Register(
        nameof(StartDate),
        typeof(DateTimeOffset?),
        typeof(Control_Shared_DateRangePicks),
        new PropertyMetadata(null)
    );

    public static readonly DependencyProperty EndDateProperty = DependencyProperty.Register(
        nameof(EndDate),
        typeof(DateTimeOffset?),
        typeof(Control_Shared_DateRangePicks),
        new PropertyMetadata(null)
    );

    public Control_Shared_DateRangePicks()
    {
        InitializeComponent();
    }

    /// <summary>The first day of the range, written when a pick is clicked.</summary>
    public DateTimeOffset? StartDate
    {
        get => (DateTimeOffset?)GetValue(StartDateProperty);
        set => SetValue(StartDateProperty, value);
    }

    /// <summary>The last day of the range, written when a pick is clicked.</summary>
    public DateTimeOffset? EndDate
    {
        get => (DateTimeOffset?)GetValue(EndDateProperty);
        set => SetValue(EndDateProperty, value);
    }

    private void PresetButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string preset })
        {
            return;
        }

        var (start, end) = Helper_DateRangePresetDates.Resolve(preset, DateTime.Today);

        StartDate = start;
        EndDate = end;
    }
}
