using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace FinanzasPersonal.Views.Components
{
    public partial class QuickActionsPanel : UserControl
    {
        public static readonly DependencyProperty NewTransactionCommandProperty =
            DependencyProperty.Register(nameof(NewTransactionCommand), typeof(ICommand), typeof(QuickActionsPanel));

        public static readonly DependencyProperty ImportCsvCommandProperty =
            DependencyProperty.Register(nameof(ImportCsvCommand), typeof(ICommand), typeof(QuickActionsPanel));

        public static readonly DependencyProperty ExportDataCommandProperty =
            DependencyProperty.Register(nameof(ExportDataCommand), typeof(ICommand), typeof(QuickActionsPanel));

        public static readonly DependencyProperty ViewReportCommandProperty =
            DependencyProperty.Register(nameof(ViewReportCommand), typeof(ICommand), typeof(QuickActionsPanel));

        public static readonly DependencyProperty OpenSettingsCommandProperty =
            DependencyProperty.Register(nameof(OpenSettingsCommand), typeof(ICommand), typeof(QuickActionsPanel));

        public static readonly DependencyProperty OpenHelpCommandProperty =
            DependencyProperty.Register(nameof(OpenHelpCommand), typeof(ICommand), typeof(QuickActionsPanel));

        public ICommand NewTransactionCommand
        {
            get => (ICommand)GetValue(NewTransactionCommandProperty);
            set => SetValue(NewTransactionCommandProperty, value);
        }

        public ICommand ImportCsvCommand
        {
            get => (ICommand)GetValue(ImportCsvCommandProperty);
            set => SetValue(ImportCsvCommandProperty, value);
        }

        public ICommand ExportDataCommand
        {
            get => (ICommand)GetValue(ExportDataCommandProperty);
            set => SetValue(ExportDataCommandProperty, value);
        }

        public ICommand ViewReportCommand
        {
            get => (ICommand)GetValue(ViewReportCommandProperty);
            set => SetValue(ViewReportCommandProperty, value);
        }

        public ICommand OpenSettingsCommand
        {
            get => (ICommand)GetValue(OpenSettingsCommandProperty);
            set => SetValue(OpenSettingsCommandProperty, value);
        }

        public ICommand OpenHelpCommand
        {
            get => (ICommand)GetValue(OpenHelpCommandProperty);
            set => SetValue(OpenHelpCommandProperty, value);
        }

        public QuickActionsPanel()
        {
            InitializeComponent();
        }
    }
}
