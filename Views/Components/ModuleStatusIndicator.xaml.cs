using System.Windows;
using System.Windows.Controls;

namespace FinanzasPersonal.Views.Components
{
    public partial class ModuleStatusIndicator : UserControl
    {
        public static readonly DependencyProperty ModulesProperty =
            DependencyProperty.Register(nameof(Modules), typeof(object), typeof(ModuleStatusIndicator));

        public object Modules
        {
            get => GetValue(ModulesProperty);
            set => SetValue(ModulesProperty, value);
        }

        public static readonly DependencyProperty ProgressTextProperty =
            DependencyProperty.Register(nameof(ProgressText), typeof(string), typeof(ModuleStatusIndicator));

        public string ProgressText
        {
            get => (string)GetValue(ProgressTextProperty);
            set => SetValue(ProgressTextProperty, value);
        }

        public static readonly DependencyProperty OverallProgressProperty =
            DependencyProperty.Register(nameof(OverallProgress), typeof(double), typeof(ModuleStatusIndicator));

        public double OverallProgress
        {
            get => (double)GetValue(OverallProgressProperty);
            set => SetValue(OverallProgressProperty, value);
        }

        public ModuleStatusIndicator()
        {
            InitializeComponent();
            DataContext = new ViewModels.ModuleStatusIndicatorViewModel();
        }

        private void Module_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is int moduleIndex)
            {
                ModuleClicked?.Invoke(moduleIndex);
            }
        }

        public delegate void ModuleClickHandler(int moduleIndex);
        public event ModuleClickHandler? ModuleClicked;
    }
}