using System.Globalization;
using System.Windows.Data;
using System.Windows.Media.Imaging;

namespace NyxGrab.Helpers;

/// <summary>
/// Thumbnail URL → image decoded at the width given as parameter (small lists stay light).
/// A missing URL gives no image; a BitmapImage without a source would throw while the list is built.
/// </summary>
public class ThumbnailConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string s || !Uri.TryCreate(s, UriKind.Absolute, out var uri)) return null;
        var image = new BitmapImage();
        image.BeginInit();
        image.UriSource = uri;
        image.DecodePixelWidth = int.Parse((string)parameter!, CultureInfo.InvariantCulture);
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.EndInit();
        return image;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
