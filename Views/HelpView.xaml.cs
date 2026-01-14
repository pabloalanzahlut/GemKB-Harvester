using System.Windows.Controls;
using FinanzasPersonal.Core.ViewModels;

namespace FinanzasPersonal.Views
{
    public partial class HelpView : UserControl
    {
        public HelpView(HelpViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
        }
    }
}