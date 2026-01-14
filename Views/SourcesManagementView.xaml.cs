using System;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using FinanzasPersonal.Services;
using FinanzasPersonal.Models;
using System.IO;

namespace FinanzasPersonal.Views
{
    public partial class SourcesManagementView : UserControl
    {
        private readonly SourcesService _sourcesService;

        public SourcesManagementView()
        {
            InitializeComponent();
            
            // Initialize services (In a real app, use DI)
            var dataService = new SqliteDataService();
            _sourcesService = new SourcesService(dataService);

            Loaded += async (s, e) => await RefreshList();
        }

        private async System.Threading.Tasks.Task RefreshList()
        {
            SourcesGrid.ItemsSource = await _sourcesService.GetAllSourcesAsync();
        }

        private async void AddSource_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(SourceNameBox.Text) || string.IsNullOrWhiteSpace(SourceValueBox.Text))
                {
                    MessageBox.Show("Por favor complete todos los campos.", "Validación", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var newItem = new SourceItem
                {
                    Name = SourceNameBox.Text,
                    Type = (SourceTypeCombo.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "Folder",
                    Value = SourceValueBox.Text,
                    IsActive = true,
                    LastChecked = DateTime.Now
                };

                await _sourcesService.AddSourceAsync(newItem);
                SourceNameBox.Clear();
                SourceValueBox.Clear();
                await RefreshList();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al agregar la fuente: {ex.Message}\n\n{ex.StackTrace}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void ToggleActive_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (sender is Button btn && btn.DataContext is SourceItem item)
                {
                    await _sourcesService.ToggleSourceActiveAsync(item);
                    await RefreshList();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al cambiar el estado: {ex.Message}\n\n{ex.StackTrace}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void DeleteSource_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (sender is Button btn && btn.DataContext is SourceItem item)
                {
                    if (MessageBox.Show($"¿Eliminar fuente '{item.Name}'?", "Confirmar", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                    {
                        await _sourcesService.DeleteSourceAsync(item);
                        await RefreshList();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al eliminar la fuente: {ex.Message}\n\n{ex.StackTrace}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void ImportCsv_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dialog = new OpenFileDialog { Filter = "CSV Files (*.csv)|*.csv" };
                if (dialog.ShowDialog() == true)
                {
                    await _sourcesService.ImportFromCsvAsync(dialog.FileName);
                    await RefreshList();
                    MessageBox.Show("Fuentes importadas correctamente.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex) { MessageBox.Show($"Error al importar CSV: {ex.Message}\n\n{ex.StackTrace}", "Error", MessageBoxButton.OK, MessageBoxImage.Error); }
        }

        private async void ExportCsv_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dialog = new SaveFileDialog { Filter = "CSV Files (*.csv)|*.csv", FileName = "sources_config.csv" };
                if (dialog.ShowDialog() == true)
                {
                    await _sourcesService.ExportToCsvAsync(dialog.FileName);
                    MessageBox.Show("Configuración exportada.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex) { MessageBox.Show($"Error al exportar CSV: {ex.Message}\n\n{ex.StackTrace}", "Error", MessageBoxButton.OK, MessageBoxImage.Error); }
        }

        private async void GenerateReport_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var report = await _sourcesService.GenerateSelectionReportAsync();
                var tempFile = Path.GetTempFileName() + ".txt";
                await File.WriteAllTextAsync(tempFile, report);
                var process = new System.Diagnostics.ProcessStartInfo(tempFile) { UseShellExecute = true };
                System.Diagnostics.Process.Start(process);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al generar el reporte: {ex.Message}\n\n{ex.StackTrace}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}