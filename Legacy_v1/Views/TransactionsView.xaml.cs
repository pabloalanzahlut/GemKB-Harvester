using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using GemKBHarvester.Core.Interfaces;
using GemKBHarvester.Core.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;

namespace GemKBHarvester.Views
{
    public partial class TransactionsView : UserControl
    {
        private readonly IFinancialTransactionService? _transactionService;
        private readonly ObservableCollection<FinancialTransaction> _transactions = new();

        public TransactionsView()
        {
            InitializeComponent();
            _transactionService = App.ServiceProvider?.GetService<IFinancialTransactionService>();
            TransactionsGrid.ItemsSource = _transactions;
            LoadTransactions();
        }

        private async void LoadTransactions()
        {
            if (_transactionService == null) return;
            var data = await _transactionService.GetAllAsync();
            _transactions.Clear();
            foreach (var t in data) _transactions.Add(t);
        }

        private async void OnImportCsvClicked(object sender, RoutedEventArgs e)
        {
            var openFileDialog = new OpenFileDialog
            {
                Filter = "CSV Files (*.csv)|*.csv|All files (*.*)|*.*"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                try
                {
                    var lines = await File.ReadAllLinesAsync(openFileDialog.FileName);
                    int importedCount = 0;
                    
                    // Simple CSV Parse (Header: Date,Category,Description,Amount)
                    // Format example: 2023-12-01,Food,Restaurant Dinner,-45.50
                    foreach (var line in lines.Skip(1)) // Skip header
                    {
                        var parts = line.Split(',');
                        if (parts.Length >= 4)
                        {
                            if (DateTime.TryParse(parts[0], out DateTime date) && 
                                decimal.TryParse(parts[3], out decimal amount))
                            {
                                var transaction = new FinancialTransaction
                                {
                                    Date = date,
                                    Category = parts[1],
                                    Description = parts[2],
                                    Amount = amount,
                                    IsVerified = true
                                };
                                
                                if (_transactionService != null)
                                {
                                    await _transactionService.AddAsync(transaction);
                                    _transactions.Insert(0, transaction);
                                    importedCount++;
                                }
                            }
                        }
                    }

                    MessageBox.Show($"Successfully imported {importedCount} transactions.", "Import Success", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error importing CSV: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }
}
