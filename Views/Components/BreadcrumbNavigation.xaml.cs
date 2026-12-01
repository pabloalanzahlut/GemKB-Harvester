using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace FinanzasPersonal.Views.Components
{
    public partial class BreadcrumbNavigation : UserControl
    {
        public static readonly DependencyProperty CurrentLocationProperty =
            DependencyProperty.Register(nameof(CurrentLocation), typeof(string), typeof(BreadcrumbNavigation));

        public string CurrentLocation
        {
            get => (string)GetValue(CurrentLocationProperty);
            set => SetValue(CurrentLocationProperty, value);
        }

        public static readonly DependencyProperty NavigateCommandProperty =
            DependencyProperty.Register(nameof(NavigateCommand), typeof(ICommand), typeof(BreadcrumbNavigation));

        public ICommand NavigateCommand
        {
            get => (ICommand)GetValue(NavigateCommandProperty);
            set => SetValue(NavigateCommandProperty, value);
        }

        public BreadcrumbNavigation()
        {
            InitializeComponent();
            DataContext = new ViewModels.BreadcrumbNavigationViewModel();
        }

        private void BreadcrumbItem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is string path)
            {
                NavigateCommand?.Execute(path);
            }
        }
    }
}