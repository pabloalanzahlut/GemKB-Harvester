using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace FinanzasPersonal.Views.Components
{
    public partial class DashboardSummaryPanel : UserControl
    {
        public DashboardSummaryPanel()
        {
            InitializeComponent();
            DataContext = new ViewModels.DashboardSummaryPanelViewModel();
            Loaded += DashboardSummaryPanel_Loaded;
        }

        private async void DashboardSummaryPanel_Loaded(object sender, RoutedEventArgs e)
        {
            if (DataContext is ViewModels.DashboardSummaryPanelViewModel vm)
            {
                await vm.LoadMetricsAsync();
            }
        }
    }

    public class PercentToWidthConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (value is int percent)
            {
                return (percent / 100.0) * 300;
            }
            return 0.0;
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
