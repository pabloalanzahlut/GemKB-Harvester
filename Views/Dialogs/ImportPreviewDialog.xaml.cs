using System.Collections.Generic;
using System.Windows;
using FinanzasPersonal.Models;
using FinanzasPersonal.ViewModels;

namespace FinanzasPersonal.Views.Dialogs
{
    public partial class ImportPreviewDialog : Window
    {
        public List<Transaction> ConfirmedTransactions => ((ImportPreviewViewModel)DataContext).ConfirmedTransactions;

        public ImportPreviewDialog(List<Transaction> transactions)
        {
            InitializeComponent();
            DataContext = new ImportPreviewViewModel(transactions);
        }
    }
}