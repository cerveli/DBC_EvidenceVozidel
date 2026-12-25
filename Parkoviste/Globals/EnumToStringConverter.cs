using System.ComponentModel;
using System.Globalization;
using System.Windows.Data;

namespace Parkoviste;

public class EnumToStringConverter : IValueConverter
{
    public object Convert(object value, Type type, object parameter, CultureInfo culture)
    {
        if (value is not Enum e) return "";
        var field = e.GetType().GetField(e.ToString());
        var popis = field?.GetCustomAttributes(typeof(DescriptionAttribute), false).FirstOrDefault();
        return (popis as DescriptionAttribute)?.Description ?? e.ToString();
    }

    public object ConvertBack(object value, Type type, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
