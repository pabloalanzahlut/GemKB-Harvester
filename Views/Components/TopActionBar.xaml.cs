using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace FinanzasPersonal.Views.Components
{
    public partial class TopActionBar : UserControl
    {
        public static readonly DependencyProperty NewTransactionCommandProperty =
            DependencyProperty.Register(nameof(NewTransactionCommand), typeof(ICommand), typeof(TopActionBar));

        public ICommand NewTransactionCommand
        {
            get => (ICommand)GetValue(NewTransactionCommandProperty);
            set => SetValue(NewTransactionCommandProperty, value);
        }

        public static readonly DependencyProperty RunDiagnosticCommandProperty =
            DependencyProperty.Register(nameof(RunDiagnosticCommand), typeof(ICommand), typeof(TopActionBar));

        public ICommand RunDiagnosticCommand
        {
            get => (ICommand)GetValue(RunDiagnosticCommandProperty);
            set => SetValue(RunDiagnosticCommandProperty, value);
        }

        public static readonly DependencyProperty ToolsCommandProperty =
            DependencyProperty.Register(nameof(ToolsCommand), typeof(ICommand), typeof(TopActionBar));

        public ICommand ToolsCommand
        {
            get => (ICommand)GetValue(ToolsCommandProperty);
            set => SetValue(ToolsCommandProperty, value);
        }

        public static readonly DependencyProperty DiagnosticHighlightedProperty =
            DependencyProperty.Register(nameof(DiagnosticHighlighted), typeof(bool), typeof(TopActionBar));

        public bool DiagnosticHighlighted
        {
            get => (bool)GetValue(DiagnosticHighlightedProperty);
            set => SetValue(DiagnosticHighlightedProperty, value);
        }

        public static readonly DependencyProperty LastBackupProperty =
            DependencyProperty.Register(nameof(LastBackup), typeof(string), typeof(TopActionBar));

        public string LastBackup
        {
            get => (string)GetValue(LastBackupProperty);
            set => SetValue(LastBackupProperty, value);
        }

        public TopActionBar()
        {
            InitializeComponent();
            DataContext = new ViewModels.TopActionBarViewModel();
        }

        private void NewTransaction_Click(object sender, RoutedEventArgs e)
        {
            NewTransactionCommand?.Execute(null);
        }

        private void RunDiagnostic_Click(object sender, RoutedEventArgs e)
        {
            RunDiagnosticCommand?.Execute(null);
        }

        private void Tools_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.ContextMenu != null)
            {
                button.ContextMenu.PlacementTarget = button;
                button.ContextMenu.IsOpen = true;
            }
        }
    }
}