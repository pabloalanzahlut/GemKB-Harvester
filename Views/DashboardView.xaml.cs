using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace FinanzasPersonal.Views
{
    /// <summary>
    /// Lógica de interacción para DashboardView.xaml
    /// Dashboard dedicado con métricas financieras, gráficos y transacciones recientes.
    /// Extraído de MainWindow.xaml para mejor mantenibilidad y reusabilidad.
    /// </summary>
    public partial class DashboardView : UserControl
    {
        public DashboardView()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Constructor con ViewModel inyección
        /// </summary>
        public DashboardView(object viewModel) : this()
        {
            DataContext = viewModel;
        }

        private void TransactionsGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (sender is DataGrid grid && grid.SelectedItem != null)
            {
                var selectedTransaction = grid.SelectedItem;
                System.Diagnostics.Debug.WriteLine($"Transacción seleccionada: {selectedTransaction}");
            }
        }

        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            System.Diagnostics.Debug.WriteLine("DashboardView cargado correctamente");
        }

        private void OnHeaderClick(object sender, RoutedEventArgs e)
        {
            if (sender is DataGridColumnHeader header)
            {
                var sortMemberPath = header.Column.SortMemberPath;
                if (!string.IsNullOrEmpty(sortMemberPath))
                {
                    if (DataContext is ViewModels.DashboardViewModel vm)
                    {
                        vm.SortCommand?.Execute(sortMemberPath);
                    }
                }
            }
        }
    }

    /// <summary>
    /// Converter para mostrar texto de ingreso/gasto
    /// </summary>
    public class IncomeExpenseConverter : System.Windows.Data.IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (value is bool isIncome)
            {
                return isIncome ? "INGRESO" : "GASTO";
            }
            return "N/A";
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    /// <summary>
    /// Converter para color del monto según sea ingreso o gasto
    /// </summary>
    public class AmountSignConverter : System.Windows.Data.IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (values.Length < 2) return Brushes.White;

            if (decimal.TryParse(values[0]?.ToString(), out decimal amount)
                && bool.TryParse(values[1]?.ToString(), out bool isIncome))
            {
                var color = isIncome
                    ? (Color)ColorConverter.ConvertFromString("#10b981")
                    : (Color)ColorConverter.ConvertFromString("#ef4444");
                return new SolidColorBrush(color);
            }
            return Brushes.White;
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, System.Globalization.CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
