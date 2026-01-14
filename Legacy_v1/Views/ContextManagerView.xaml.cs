using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using GemKBHarvester.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;

namespace GemKBHarvester.Views
{
    public partial class ContextManagerView : UserControl
    {
        private readonly IFileManagementService? _fileService;
        private readonly IExtractionService? _extractionService;
        private readonly ObservableCollection<ContextFileItem> _files = new();

        public ContextManagerView()
        {
            InitializeComponent();
            
            // Resolve services from DI
            _fileService = App.ServiceProvider?.GetService<IFileManagementService>();
            _extractionService = App.ServiceProvider?.GetService<IExtractionService>();
            
            FileListView.ItemsSource = _files;
            LoadExistingFiles();
        }

        private void LoadExistingFiles()
        {
            try
            {
                _files.Clear();
                var contextDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "context");
                if (Directory.Exists(contextDir))
                {
                    foreach (var file in Directory.GetFiles(contextDir, "*.txt"))
                    {
                        var info = new FileInfo(file);
                        _files.Add(new ContextFileItem
                        {
                            FileName = Path.GetFileName(file),
                            FileSize = $"{info.Length / 1024} KB"
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                // Silently fail or log if needed
                System.Diagnostics.Debug.WriteLine($"Error loading files: {ex.Message}");
            }
        }

        private void OnDragOver(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
                e.Effects = DragDropEffects.Copy;
            else
                e.Effects = DragDropEffects.None;
            e.Handled = true;
        }

        private async void OnDrop(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                foreach (var file in files)
                {
                    await ProcessFileAsync(file);
                }
            }
        }

        private async void OnBrowseClicked(object sender, RoutedEventArgs e)
        {
            var openFileDialog = new OpenFileDialog
            {
                Filter = "Documents (*.pdf;*.txt;*.csv)|*.pdf;*.txt;*.csv|All files (*.*)|*.*",
                Multiselect = true
            };

            if (openFileDialog.ShowDialog() == true)
            {
                foreach (var file in openFileDialog.FileNames)
                {
                    await ProcessFileAsync(file);
                }
            }
        }

        private async Task ProcessFileAsync(string filePath)
        {
            if (_extractionService == null || _fileService == null) return;

            try
            {
                // 1. Check if extraction is possible
                if (!_extractionService.CanHandle(filePath))
                {
                    MessageBox.Show($"File extension not supported: {Path.GetExtension(filePath)}", "Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // 2. Extract Text
                var text = await _extractionService.ExtractTextAsync(filePath);
                if (string.IsNullOrEmpty(text))
                {
                    MessageBox.Show("Could not extract text from file.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // 3. Compute Hash for Integrity (SHA256)
                var hash = _fileService.ComputeHash(filePath);
                
                // 4. Save to context/
                var contextDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "context");
                Directory.CreateDirectory(contextDir);
                
                var safeFileName = Path.GetFileNameWithoutExtension(filePath);
                var destinationFileName = $"{safeFileName}_{hash.Substring(0, 8)}.txt";
                var destinationPath = Path.Combine(contextDir, destinationFileName);
                
                await File.WriteAllTextAsync(destinationPath, text);

                // 5. Update UI
                var info = new FileInfo(destinationPath);
                _files.Add(new ContextFileItem
                {
                    FileName = destinationFileName,
                    FileSize = $"{info.Length / 1024} KB"
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error processing file: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    public class ContextFileItem
    {
        public string FileName { get; set; } = string.Empty;
        public string FileSize { get; set; } = string.Empty;
    }
}
