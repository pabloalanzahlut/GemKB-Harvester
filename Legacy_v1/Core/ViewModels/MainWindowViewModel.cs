using System;
using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.ComponentModel;

namespace GemKBHarvester.Core.ViewModels
{
    public class TransactionItem : ObservableObject
    {
        private string _description = string.Empty;
        private decimal _amount;
        private string _date = string.Empty;
        private string _category = string.Empty;

        public string Description
        {
            get => _description;
            set => SetProperty(ref _description, value);
        }

        public decimal Amount
        {
            get => _amount;
            set => SetProperty(ref _amount, value);
        }

        public string Date
        {
            get => _date;
            set => SetProperty(ref _date, value);
        }

        public string Category
        {
            get => _category;
            set => SetProperty(ref _category, value);
        }
    }

    public class ContextFileItem
    {
        public string FileName { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
    }

    public partial class MainWindowViewModel : BaseViewModel
    {
        private string _statusText = "Ready";
        private bool _isSystemHealthy = true;
        private string _healthStatusMessage = "System Healthy";

        public MainWindowViewModel()
        {
            Transactions = new ObservableCollection<TransactionItem>();
            ContextFiles = new ObservableCollection<ContextFileItem>();

            LoadDataCommand = new RelayCommand(LoadData);
            AddTransactionCommand = new RelayCommand(AddTransaction);
            ImportCsvCommand = new RelayCommand(ImportCsv);
            AnalyzeContextCommand = new RelayCommand(AnalyzeContext);
            ExecutePanicCommand = new RelayCommand(ExecutePanic);
            ExecuteHealthCheckCommand = new RelayCommand(ExecuteHealthCheck);

            // Load initial data
            LoadData();
        }

        public ObservableCollection<TransactionItem> Transactions { get; }
        public ObservableCollection<ContextFileItem> ContextFiles { get; }

        public string StatusText
        {
            get => _statusText;
            set => SetProperty(ref _statusText, value);
        }

        public bool IsSystemHealthy
        {
            get => _isSystemHealthy;
            set => SetProperty(ref _isSystemHealthy, value);
        }

        public string HealthStatusMessage
        {
            get => _healthStatusMessage;
            set => SetProperty(ref _healthStatusMessage, value);
        }

        public ICommand LoadDataCommand { get; }
        public ICommand AddTransactionCommand { get; }
        public ICommand ImportCsvCommand { get; }
        public ICommand AnalyzeContextCommand { get; }
        public ICommand ExecutePanicCommand { get; }
        public ICommand ExecuteHealthCheckCommand { get; }

        private void LoadData()
        {
            StatusText = "Loading data...";
            // Simulate loading from DB
            Transactions.Add(new TransactionItem { Description = "Initial Balance", Amount = 1000, Date = DateTime.Now.AddDays(-1).ToShortDateString(), Category = "Income" });
            StatusText = "Ready";
        }

        private void AddTransaction()
        {
            try 
            {
                Transactions.Add(new TransactionItem { Description = "New Expense", Amount = 123.45m, Date = DateTime.Now.ToShortDateString(), Category = "General" });
                StatusText = "New transaction added.";
                // System.Windows.MessageBox.Show("Transaction Added!\nA new row should appear.");
            }
            catch (Exception ex)
            {
                // System.Windows.MessageBox.Show($"Error: {ex.Message}");
            }
        }

        private void ImportCsv() 
        {
            StatusText = "Importing CSV...";
            // System.Windows.MessageBox.Show("Import CSV clicked - Logic not implemented yet.");
        }

        private void AnalyzeContext() 
        {
            StatusText = "Analyzing context files...";
            // System.Windows.MessageBox.Show("Analyze Context clicked - Logic not implemented yet.");
        }

        private void ExecutePanic() => StatusText = "Panic mode executed!";

        private void ExecuteHealthCheck()
        {
            StatusText = "Checking system health...";
            IsSystemHealthy = true;
            HealthStatusMessage = "System Healthy";
            // System.Windows.MessageBox.Show("Health Check executed - System is Healthy.");
        }
    }
}