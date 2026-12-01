using FinanzasPersonal.Models;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace FinanzasPersonal.Views.Dialogs
{
    public partial class ReportPreviewDialog : Window
    {
        public decimal TotalIncome { get; set; }
        public decimal TotalExpenses { get; set; }
        public decimal NetSavings { get; set; }
        public int TransactionCount { get; set; }
        public List<Transaction> Transactions { get; set; } = new();

        public ReportPreviewDialog()
        {
            InitializeComponent();
            DataContext = this;
        }

        public ReportPreviewDialog(FinancialSummary summary, List<Transaction> transactions)
        {
            InitializeComponent();
            DataContext = this;

            TotalIncome = (decimal)summary.MonthlyIncome;
            TotalExpenses = (decimal)summary.MonthlyExpenses;
            NetSavings = (decimal)summary.MonthlySavings;
            TransactionCount = summary.TransactionCount;
            Transactions = transactions;
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }
    }

    public class PositiveNegativeColorConverter : IValueConverter
    {
        public object Convert(object value, System.Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (value is decimal val)
            {
                return val >= 0 ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#10b981"))
                                : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#ef4444"));
            }
            return Brushes.White;
        }

        public object ConvertBack(object value, System.Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            throw new System.NotImplementedException();
        }
    }

    public class IncomeExpenseBrushConverter : IValueConverter
    {
        public object Convert(object value, System.Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (value is bool isIncome)
            {
                return isIncome ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#10b981"))
                                : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#ef4444"));
            }
            return Brushes.White;
        }

        public object ConvertBack(object value, System.Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            throw new System.NotImplementedException();
        }
    }
}
