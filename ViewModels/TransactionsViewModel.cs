using CommunityToolkit.Mvvm.ComponentModel;
using FinanzasPersonal.Models;
using FinanzasPersonal.Services;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace FinanzasPersonal.ViewModels
{
    public partial class TransactionsViewModel : ObservableObject
    {
        [ObservableProperty]
        private List<Transaction> _transactions = new();

        public TransactionsViewModel()
        {
        }

        public async Task LoadDataAsync()
        {
            try
            {
                Transactions = await TransactionPersistence.LoadTransactionsAsync();
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Error al cargar las transacciones: {ex.Message}", "Error de Datos", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
                Transactions = new List<Transaction>(); // Asegura que la lista no sea nula
            }
        }
    }
}