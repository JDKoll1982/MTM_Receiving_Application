using System;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media.Imaging;

namespace MTM_Receiving_Application.Module_Core.Converters;

public partial class Converter_UriToImageSource : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, string language)
    {
        if (
            value is not string uriText
            || string.IsNullOrWhiteSpace(uriText)
            || Uri.TryCreate(uriText, UriKind.Absolute, out var uri) is false
        )
        {
            return null!;
        }

        return new BitmapImage(uri);
    }

    public object ConvertBack(
        object? value,
        Type targetType,
        object? parameter,
        string language
    )
    {
        throw new NotImplementedException();
    }
}
