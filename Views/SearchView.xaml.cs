using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using FinanzasPersonal.Services;

namespace FinanzasPersonal.Views
{
    public partial class SearchView : UserControl
    {
        private readonly SearchService _searchService;

        public SearchView()
        {
            InitializeComponent();
            
            // Initialize services
            var dataService = new SqliteDataService();
            _searchService = new SearchService(dataService);
        }

        private async void Search_Click(object sender, RoutedEventArgs e)
        {
            await PerformSearch();
        }

        private async void SearchBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                await PerformSearch();
            }
        }

        private async System.Threading.Tasks.Task PerformSearch()
        {
            var query = SearchBox.Text;
            if (string.IsNullOrWhiteSpace(query)) return;

            try
            {
                SearchProgress.Visibility = Visibility.Visible;
                StatusText.Text = "Buscando...";
                ResultsList.ItemsSource = null;

                var domain = (DomainFilter.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Todos";
                var from = DateFrom.SelectedDate;
                var to = DateTo.SelectedDate;

                var results = await _searchService.SearchAsync(query, domain, from, to);
                
                ResultsList.ItemsSource = results;
                StatusText.Text = $"Encontrados {results.Count} resultados.";
            }
            catch (Exception ex)
            {
                StatusText.Text = "Error en la búsqueda.";
                MessageBox.Show($"Error: {ex.Message}");
            }
            finally
            {
                SearchProgress.Visibility = Visibility.Collapsed;
            }
        }

        private void OpenFile_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string path && !string.IsNullOrEmpty(path))
            {
                // Try to open file or folder
                try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); } catch { }
            }
        }
    }
}