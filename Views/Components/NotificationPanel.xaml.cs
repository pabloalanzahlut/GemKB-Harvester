using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace FinanzasPersonal.Views.Components
{
    public partial class NotificationPanel : UserControl
    {
        public NotificationPanel()
        {
            InitializeComponent();
            DataContext = new ViewModels.NotificationPanelViewModel();
        }
    }

    public class OpacityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (value is bool isRead)
            {
                return isRead ? 0.6 : 1.0;
            }
            return 1.0;
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
