using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FinanzasPersonal.Models;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;

namespace FinanzasPersonal.ViewModels
{
    public partial class ImportPreviewViewModel : ObservableObject
    {
        [ObservableProperty]
        private ObservableCollection<Transaction> _transactions;

        public List<Transaction> ConfirmedTransactions { get; private set; } = new();

        public ImportPreviewViewModel(List<Transaction> transactions)
        {
            _transactions = new ObservableCollection<Transaction>(transactions);
        }

        [RelayCommand]
        private void Confirm(Window window)
        {
            ConfirmedTransactions = Transactions.ToList();
            window.DialogResult = true;
            window.Close();
        }

        [RelayCommand]
        private void Cancel(Window window)
        {
            window.DialogResult = false;
            window.Close();
        }
        
        [RelayCommand]
        private void RemoveTransaction(Transaction tx)
        {
            if (tx != null) Transactions.Remove(tx);
        }
    }
}