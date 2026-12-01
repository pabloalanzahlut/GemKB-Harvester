using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using FinanzasPersonal.ViewModels;

namespace FinanzasPersonal.Views
{
    public partial class AdvisorView : UserControl
    {
        public AdvisorView()
        {
            InitializeComponent();
            DataContext = new AdvisorViewModel();
        }

        private void InputTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && DataContext is AdvisorViewModel vm)
            {
                vm.SendMessageCommand.Execute(null);
                e.Handled = true;
            }
        }
    }
}