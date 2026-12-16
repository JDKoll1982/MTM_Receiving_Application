using System;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;

namespace MTM_Receiving_Application.Module_Core.Converters;

/// <summary>
/// Converts a Part ID string to a SolidColorBrush for quality hold highlighting.
/// Returns red brush for restricted parts (MMFSR, MMCSR), transparent/default otherwise.
/// Used in WinUI 3 DataGrid RowStyle for conditional row highlighting.
/// </summary>
public partial class Converter_PartIDToQualityHoldBrush : IValueConverter
{
    private static readonly SolidColorBrush s_lightRedBrush = new(
        Windows.UI.Color.FromArgb(255, 255, 230, 230)
    ); // #FFE6E6
    private static readonly SolidColorBrush s_transparentBrush = new(Microsoft.UI.Colors.Transparent);

    /// <summary>
    /// Converts a part ID string to a brush color for highlighting.
    /// </summary>
    /// <param name="value">Part ID string (e.g., "MMFSR05645")</param>
    /// <param name="targetType">Target type (SolidColorBrush)</param>
    /// <param name="parameter">Optional parameter (not used)</param>
    /// <param name="language">Language string (not used)</param>
    /// <returns>SolidColorBrush - Red background for restricted parts, transparent otherwise</returns>
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        if (value is not string partID)
        {
            return s_transparentBrush;
        }

        if (string.IsNullOrWhiteSpace(partID))
        {
            return s_transparentBrush;
        }

        // Check for restricted part patterns: MMFSR or MMCSR
        if (
            partID.Contains("MMFSR", StringComparison.OrdinalIgnoreCase)
            || partID.Contains("MMCSR", StringComparison.OrdinalIgnoreCase)
        )
        {
            return s_lightRedBrush; // Light red background for visibility
        }

        return s_transparentBrush;
    }

    /// <summary>
    /// Not implemented - this is a one-way converter.
    /// </summary>
    /// <param name="value"></param>
    /// <param name="targetType"></param>
    /// <param name="parameter"></param>
    /// <param name="language"></param>
    /// <exception cref="NotImplementedException"></exception>
    public object ConvertBack(object value, Type targetType, object parameter, string language)
    {
        throw new NotImplementedException("Converter_PartIDToQualityHoldBrush is one-way only");
    }
}
