using FinanzasPersonal.Core;
using FinanzasPersonal.Models;
using FinanzasPersonal.Services;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Data;

namespace FinanzasPersonal.ViewModels
{
    /// <summary>
    /// ViewModel para la vista de transacciones. Gestiona la carga,
    /// el filtrado y la presentación de grandes volúmenes de datos de forma eficiente.
    /// </summary>
    public class TransactionsViewModel : ViewModelBase
    {
        private readonly ITransactionService _transactionService;
        private ObservableCollection<Transaction> _transactions;
        private string _filterText;
        private DateTime? _startDate;
        private DateTime? _endDate;
        private string _selectedType;

        public ICommand ClearFiltersCommand { get; }

        public ICollectionView TransactionsView { get; private set; }

        public ObservableCollection<Transaction> Transactions
        {
            get => _transactions;
            set => SetProperty(ref _transactions, value);
        }

        public string FilterText
        {
            get => _filterText;
            set
            {
                if (SetProperty(ref _filterText, value))
                {
                    TransactionsView?.Refresh(); // Refresca la vista para aplicar el filtro
                }
            }
        }

        public DateTime? StartDate
        {
            get => _startDate;
            set { if (SetProperty(ref _startDate, value)) TransactionsView?.Refresh(); }
        }

        public DateTime? EndDate
        {
            get => _endDate;
            set { if (SetProperty(ref _endDate, value)) TransactionsView?.Refresh(); }
        }

        public string SelectedType
        {
            get => _selectedType;
            set { if (SetProperty(ref _selectedType, value)) TransactionsView?.Refresh(); }
        }

        public ObservableCollection<string> TransactionTypes { get; }

        public TransactionsViewModel(ITransactionService transactionService)
        {
            _transactionService = transactionService;
            Transactions = new ObservableCollection<Transaction>();
            TransactionTypes = new ObservableCollection<string> { "Todos", "Ingreso", "Gasto" };
            ClearFiltersCommand = new RelayCommand(OnClearFilters);
        }

        private void OnClearFilters()
        {
            FilterText = string.Empty;
            StartDate = null;
            EndDate = null;
            SelectedType = "Todos";
        }

        public async Task LoadTransactionsAsync()
        {
            IsLoading = true;
            var transactionData = await _transactionService.GetAllTransactionsAsync(); // Asume que este método existe
            Transactions = new ObservableCollection<Transaction>(transactionData);
            
            TransactionsView = CollectionViewSource.GetDefaultView(Transactions);
            TransactionsView.Filter = item =>
            {
                if (string.IsNullOrWhiteSpace(FilterText)) return true;
                if (item is not Transaction transaction) return false;

                bool textMatch = string.IsNullOrWhiteSpace(FilterText) || 
                                 transaction.Description.Contains(FilterText, StringComparison.OrdinalIgnoreCase) ||
                                 transaction.Category.Contains(FilterText, StringComparison.OrdinalIgnoreCase);

                bool dateMatch = (!StartDate.HasValue || transaction.Date.Date >= StartDate.Value.Date) &&
                                 (!EndDate.HasValue || transaction.Date.Date <= EndDate.Value.Date);

                bool typeMatch = string.IsNullOrWhiteSpace(SelectedType) || SelectedType == "Todos" || transaction.Type.ToString() == SelectedType;

                return textMatch && dateMatch && typeMatch;
            };
            IsLoading = false;
        }
    }
}