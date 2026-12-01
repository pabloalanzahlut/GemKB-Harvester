using FinanzasPersonal.Services;
using FinanzasPersonal.Core;
using System.Windows.Input;

namespace FinanzasPersonal.ViewModels
{
    /// <summary>
    /// ViewModel principal que orquesta las vistas y la navegación de la aplicación.
    /// Centraliza la lógica de la ventana principal, logrando una arquitectura MVVM pura.
    /// </summary>
    public class MainWindowViewModel : ViewModelBase
    {
        private object _currentView;
        public object CurrentView
        {
            get => _currentView;
            set => SetProperty(ref _currentView, value);
        }

        private string _systemMode = "PROD"; // Default
        public string SystemMode
        {
            get => _systemMode;
            set => SetProperty(ref _systemMode, value);
        }

        public ICommand ShowDashboardCommand { get; }
        public ICommand ShowTransactionsCommand { get; }
        // ... otros comandos para el resto de las vistas

        public DashboardViewModel DashboardVM { get; }
        public TransactionsViewModel TransactionsVM { get; }

        public MainWindowViewModel(ITransactionService transactionService, IAssetLiabilityService assetLiabilityService)
        {
            // 1. Instanciar todos los ViewModels secundarios
            DashboardVM = new DashboardViewModel(transactionService, assetLiabilityService);
            TransactionsVM = new TransactionsViewModel(transactionService);

            // 2. Establecer la vista inicial
            CurrentView = DashboardVM;

            // Cargar modo desde metadatos (simulado por ahora)
            // SystemMode = metadataService.GetMode(); 

            // 3. Cablear los comandos de navegación
            ShowDashboardCommand = new RelayCommand(() => CurrentView = DashboardVM);
            ShowTransactionsCommand = new RelayCommand(async () =>
            {
                CurrentView = TransactionsVM;
                // Carga los datos de transacciones solo la primera vez que se accede
                if (TransactionsVM.Transactions.Count == 0)
                {
                    await TransactionsVM.LoadTransactionsAsync();
                }
            });
        }
    }
}