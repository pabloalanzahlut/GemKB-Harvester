using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace FinanzasPersonal.Views.Dialogs
{
    public partial class AddTransactionDialog : Window
    {
        public DateTime Date => DateInput.SelectedDate ?? DateTime.Now;
        public string Description => DescriptionTextBox.Text.Trim();
        public string Category => (CategoryComboBox.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "Otros";
        public decimal Amount => decimal.TryParse(AmountTextBox.Text.Replace(",", "."), out var amount) ? Math.Abs(amount) : 0m;
        public bool IsIncome => false;

        public AddTransactionDialog()
        {
            InitializeComponent();
            DateInput.SelectedDate = DateTime.Now;
            CategoryComboBox.SelectedIndex = 0;
        }

        private void OnSaveClicked(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(Description))
            {
                MessageBox.Show("La descripción no puede estar vacía.", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (Amount == 0)
            {
                MessageBox.Show("Ingresa un monto válido distinto de cero.", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DialogResult = true;
            Close();
        }

        private void OnCancelClicked(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void AmountInput_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            foreach (char c in e.Text)
            {
                if (!char.IsDigit(c) && c != '.' && c != ',')
                {
                    e.Handled = true;
                    break;
                }
            }
        }
    }
}