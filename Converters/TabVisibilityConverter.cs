using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace QuickNote.Converters;

public class TabVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is int tab && parameter is string p && int.TryParse(p, out int target))
            return tab == target ? Visibility.Visible : Visibility.Collapsed;
        return Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}
