using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace FinanzasPersonal.Core.Converters
{
    public class BooleanToStatusConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return (bool)value ? "✅ Activo" : "❌ Inactivo";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class BooleanToColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return (bool)value 
                ? new SolidColorBrush(Color.FromRgb(40, 167, 69)) // Green
                : new SolidColorBrush(Color.FromRgb(108, 117, 125)); // Gray
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}