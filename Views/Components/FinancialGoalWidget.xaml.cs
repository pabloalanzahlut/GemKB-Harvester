using System;
using System.Windows;
using System.Windows.Controls;

namespace FinanzasPersonal.Views.Components
{
    public partial class FinancialGoalWidget : UserControl
    {
        public FinancialGoalWidget()
        {
            InitializeComponent();
            DataContext = new ViewModels.FinancialGoalWidgetViewModel();
            Loaded += FinancialGoalWidget_Loaded;
        }

        private async void FinancialGoalWidget_Loaded(object sender, RoutedEventArgs e)
        {
            if (DataContext is ViewModels.FinancialGoalWidgetViewModel vm)
            {
                await vm.LoadGoalsAsync();
            }
        }
    }
}
