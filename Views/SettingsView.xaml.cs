using System.Windows.Controls;
using FinanzasPersonal.Core.ViewModels;

namespace FinanzasPersonal.Views
{
    public partial class SettingsView : UserControl
    {
        public SettingsView()
        {
            InitializeComponent();
            DataContext = new SettingsViewModel();
        }
    }
}