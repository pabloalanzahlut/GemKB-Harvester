using CommunityToolkit.Mvvm.ComponentModel;
using FinanzasPersonal.Models;
using FinanzasPersonal.Services;
using FinanzasPersonal.Core.Interfaces;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;

namespace FinanzasPersonal.ViewModels
{
    public partial class TransactionsViewModel : ObservableObject
    {
        private readonly IAlertService _alertService;

        [ObservableProperty]
        private ObservableCollection<Transaction> _transactions = new();

        [ObservableProperty]
        private Transaction _selectedTransaction;

        [ObservableProperty]
        private bool _isLoading;

        [ObservableProperty]
        private string _statusMessage;

        [ObservableProperty]
        private List<FinancialAlert> _activeAlerts = new();

        [ObservableProperty]
        private int _unreadAlertCount;

        // Constructor para Dependency Injection
        public TransactionsViewModel(IAlertService alertService)
        {
            _alertService = alertService;
            _selectedTransaction = new Transaction();
            _alertService.OnAlertTriggered += OnAlertTriggered;
            _alertService.OnAlertsChanged += OnAlertsChanged;
        }

        // Constructor por defecto para compatibilidad
        public TransactionsViewModel()
        {
            _alertService = new AlertService();
            _selectedTransaction = new Transaction();
            _alertService.OnAlertTriggered += OnAlertTriggered;
            _alertService.OnAlertsChanged += OnAlertsChanged;
        }

        public async Task LoadDataAsync()
        {
            try
            {
                IsLoading = true;
                StatusMessage = "Cargando transacciones...";

                var all = await TransactionPersistence.LoadTransactionsAsync();
                Transactions = new ObservableCollection<Transaction>(all);
                
                SubscribeToTransactionChanges();

                await EvaluateAlertsAsync();

                StatusMessage = $"{Transactions.Count} transacciones cargadas";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error al cargar: {ex.Message}";
                Debug.WriteLine($"Error al cargar transacciones: {ex.Message}");
            }
            finally
            {
                IsLoading = false;
            }
        }

        private void SubscribeToTransactionChanges()
        {
            foreach (var transaction in Transactions)
            {
                transaction.PropertyChanged += OnTransactionPropertyChanged;
            }

            Transactions.CollectionChanged += (s, e) =>
            {
                if (e.NewItems != null)
                {
                    foreach (Transaction item in e.NewItems)
                    {
                        item.PropertyChanged += OnTransactionPropertyChanged;
                    }
                }
                if (e.OldItems != null)
                {
                    foreach (Transaction item in e.OldItems)
                    {
                        item.PropertyChanged -= OnTransactionPropertyChanged;
                    }
                }
            };
        }

        private async void OnTransactionPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (sender is Transaction transaction)
            {
                await Task.Delay(50);
                await SaveTransactionsAsync();
                await EvaluateAlertsAsync();
            }
        }

        public async Task AddTransactionAsync(Transaction transaction)
        {
            try
            {
                transaction.Id = Transactions.Count > 0 ? Transactions.Max(t => t.Id) + 1 : 1;
                transaction.PropertyChanged += OnTransactionPropertyChanged;
                Transactions.Add(transaction);
                
                await SaveTransactionsAsync();
                await EvaluateAlertsAsync();
                
                StatusMessage = "Transacción añadida";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error al añadir: {ex.Message}";
            }
        }

        public async Task UpdateTransactionAsync(Transaction transaction)
        {
            try
            {
                var index = Transactions.FindIndex(t => t.Id == transaction.Id);
                if (index >= 0)
                {
                    Transactions[index] = transaction;
                    await SaveTransactionsAsync();
                    await EvaluateAlertsAsync();
                    StatusMessage = "Transacción actualizada";
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error al actualizar: {ex.Message}";
            }
        }

        public async Task DeleteTransactionAsync(int transactionId)
        {
            try
            {
                var transaction = Transactions.FirstOrDefault(t => t.Id == transactionId);
                if (transaction != null)
                {
                    transaction.PropertyChanged -= OnTransactionPropertyChanged;
                    Transactions.Remove(transaction);
                    await SaveTransactionsAsync();
                    await EvaluateAlertsAsync();
                    StatusMessage = "Transacción eliminada";
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error al eliminar: {ex.Message}";
            }
        }

        private async Task SaveTransactionsAsync()
        {
            try
            {
                var list = new List<Transaction>(Transactions);
                await TransactionPersistence.SaveTransactionsAsync(list);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error al guardar transacciones: {ex.Message}");
            }
        }

        private async Task EvaluateAlertsAsync()
        {
            try
            {
                var transactionList = new List<Transaction>(Transactions);
                var triggeredAlerts = await _alertService.EvaluateRulesAsync(transactionList);
                ActiveAlerts = await _alertService.GetActiveAlertsAsync();
                UnreadAlertCount = ActiveAlerts.Count(a => !a.IsRead);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error al evaluar alertas: {ex.Message}");
            }
        }

        private void OnAlertTriggered(FinancialAlert alert)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                StatusMessage = $"⚠️ {alert.Title}";
            });
        }

        private void OnAlertsChanged()
        {
            Application.Current.Dispatcher.Invoke(async () =>
            {
                ActiveAlerts = await _alertService.GetActiveAlertsAsync();
                UnreadAlertCount = ActiveAlerts.Count(a => !a.IsRead);
            });
        }

        public async Task<List<AlertRule>> GetAlertRulesAsync()
        {
            return await _alertService.GetRulesAsync();
        }

        public async Task SaveAlertRuleAsync(AlertRule rule)
        {
            await _alertService.SaveRuleAsync(rule);
        }

        public async Task DeleteAlertRuleAsync(int ruleId)
        {
            await _alertService.DeleteRuleAsync(ruleId);
        }

        public async Task DismissAlertAsync(Guid alertId)
        {
            await _alertService.DismissAlertAsync(alertId);
        }

        public async Task ClearAllAlertsAsync()
        {
            await _alertService.ClearAllAlertsAsync();
        }
    }
}
