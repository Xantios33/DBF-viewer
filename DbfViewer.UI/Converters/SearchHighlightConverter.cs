using System.Globalization;
using System.Windows.Data;

namespace DbfViewer.UI.Converters;

public class SearchHighlightConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length < 2 || values[0] is not string text || values[1] is not string search)
            return values.Length > 0 ? values[0]?.ToString() ?? string.Empty : string.Empty;

        if (string.IsNullOrEmpty(search))
            return text;

        return text.Contains(search, StringComparison.OrdinalIgnoreCase);
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
