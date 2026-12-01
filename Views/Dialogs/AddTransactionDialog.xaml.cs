using System;
using System.Windows;
using FinanzasPersonal.Services;
using FinanzasPersonal.Models;
using System.Collections.Generic;
using System.Linq;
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
        public string SubCategory => SubCategoryComboBox.SelectedItem?.ToString() ?? string.Empty;

        public AddTransactionDialog()
        {
            InitializeComponent();
            DateInput.SelectedDate = DateTime.Now;
            CategoryComboBox.SelectedIndex = 0;
            CategoryComboBox.SelectionChanged += CategoryComboBox_SelectionChanged;
            // Initialize subcategories for the default category
            InitializeSubCategoriesForSelectedCategory();
        }

        private void CategoryComboBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            InitializeSubCategoriesForSelectedCategory();
        }

        private void InitializeSubCategoriesForSelectedCategory()
        {
            var main = (CategoryComboBox.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content.ToString() ?? string.Empty;
            var subs = CategoryService.GetSubCategories(main, isIncome: false);
            SubCategoryComboBox.Items.Clear();
            foreach (var s in subs)
            {
                SubCategoryComboBox.Items.Add(s);
            }
            SubCategoryComboBox.SelectedIndex = 0;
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
