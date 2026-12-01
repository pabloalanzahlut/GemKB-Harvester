using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Windows.Input;

namespace FinanzasPersonal.ViewModels
{
    public partial class TopActionBarViewModel : BaseViewModel
    {
        [ObservableProperty]
        private bool _diagnosticButtonHighlighted;

        [ObservableProperty]
        private bool _hasUncompletedDiagnostic = true;

        [ObservableProperty]
        private string _lastBackupTime = "Hoy, 14:30";

        public ICommand NewTransactionCommand { get; }
        public ICommand RunDiagnosticCommand { get; }
        public ICommand ExportCommand { get; }
        public ICommand SettingsCommand { get; }
        public ICommand ManualCommand { get; }
        public ICommand ToolsMenuCommand { get; }

        public TopActionBarViewModel()
        {
            NewTransactionCommand = new RelayCommand(ExecuteNewTransaction);
            RunDiagnosticCommand = new RelayCommand(ExecuteRunDiagnostic);
            ExportCommand = new RelayCommand(ExecuteExport);
            SettingsCommand = new RelayCommand(ExecuteSettings);
            ManualCommand = new RelayCommand(ExecuteManual);
            ToolsMenuCommand = new RelayCommand(ExecuteToolsMenu);
        }

        private void ExecuteNewTransaction()
        {
            NavigateTo?.Invoke("AddTransaction");
        }

        private void ExecuteRunDiagnostic()
        {
            NavigateTo?.Invoke("Diagnostic");
        }

        private void ExecuteExport()
        {
            NavigateTo?.Invoke("Export");
        }

        private void ExecuteSettings()
        {
            NavigateTo?.Invoke("Settings");
        }

        private void ExecuteManual()
        {
            NavigateTo?.Invoke("Manual");
        }

        private void ExecuteToolsMenu()
        {
            ToolsMenuOpened?.Invoke();
        }

        public delegate void NavigationHandler(string destination);
        public event NavigationHandler? NavigateTo;

        public delegate void ToolsMenuHandler();
        public event ToolsMenuHandler? ToolsMenuOpened;
    }
}