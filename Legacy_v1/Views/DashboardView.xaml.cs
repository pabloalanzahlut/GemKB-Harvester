using System.Windows;
using System.Windows.Controls;

namespace GemKBHarvester.Views
{
    public partial class DashboardView : UserControl
    {
        public DashboardView()
        {
            InitializeComponent();
            var mainWindow = Application.Current.MainWindow as MainWindow;
            if (mainWindow != null)
            {
                // The DataContext will be set by MainWindow
            }
        }
    }
}
