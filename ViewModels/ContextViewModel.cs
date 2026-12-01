using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FinanzasPersonal.Core.ErrorHandling;
using FinanzasPersonal.Core.Validation;
using FinanzasPersonal.Models;
using FinanzasPersonal.Services;
using Microsoft.Win32;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace FinanzasPersonal.ViewModels
{
    public partial class ContextViewModel : ObservableObject
    {
        private readonly SqliteDataService _dataService;

        [ObservableProperty]
        private ObservableCollection<ContextFile> _contextFiles = new();

        [ObservableProperty]
        private ObservableCollection<ActivityLogEntry> _activityLog = new();

        [ObservableProperty]
        private bool _isDragging = false;

        [ObservableProperty]
        private string _dropZoneText = "Arrastra archivos aquí";

        [ObservableProperty]
        private string _dropZoneSubtext = "(PDF, CSV, TXT, XLSX)";

        [ObservableProperty]
        private int _totalFiles = 0;

        [ObservableProperty]
        private long _totalSize = 0;

        public ContextViewModel()
        {
            _dataService = new SqliteDataService();
            _ = LoadContextFilesAsync();
            AddLogEntry("INFO", "Context Manager iniciado");
        }

        [RelayCommand]
        public async Task LoadContextFilesAsync()
        {
            try
            {
                var files = await _dataService.GetAllContextFilesAsync();
                ContextFiles.Clear();
                foreach (var file in files)
                {
                    ContextFiles.Add(file);
                }

                TotalFiles = ContextFiles.Count;
                TotalSize = ContextFiles.Sum(f => GetFileSize(f.FilePath));

                AddLogEntry("SUCCESS", $"{files.Count()} archivos cargados");
            }
            catch (Exception ex)
            {
                AddLogEntry("ERROR", $"Error al cargar archivos: {ex.Message}");
            }
        }

        [RelayCommand]
        public async Task AddFilesAsync(string[] filePaths)
        {
            if (filePaths == null || filePaths.Length == 0)
                return;

            int successCount = 0;

            foreach (var file in filePaths)
            {
                try
                {
                    // Validación Robusta de Archivos
                    var validation = FileValidator.ValidateFile(file);
                    if (!validation.IsValid)
                    {
                        AddLogEntry("WARNING", $"{Path.GetFileName(file)}: {validation.GetErrorMessage()}");
                        continue;
                    }

                    var ext = Path.GetExtension(file).ToLower();
                    var fileInfo = new FileInfo(file);

                    var contextFile = new ContextFile
                    {
                        FileName = Path.GetFileName(file),
                        FilePath = file,
                        FileType = ext,
                        ExtractedText = ext == ".txt" ? await File.ReadAllTextAsync(file) : "[Binary file]",
                        Checksum = CalculateChecksum(file),
                        AddedDate = DateTime.Now,
                        Description = $"{fileInfo.Length / 1024} KB"
                    };

                    await _dataService.AddContextFileAsync(contextFile);
                    successCount++;
                    AddLogEntry("INFO", $"✓ {Path.GetFileName(file)} guardado");
                }
                catch (Exception ex)
                {
                    ErrorHandler.HandleFileProcessingError(ex, Path.GetFileName(file));
                    AddLogEntry("ERROR", $"✗ {Path.GetFileName(file)}: {ex.Message}");
                }
            }

            if (successCount > 0)
            {
                await LoadContextFilesAsync();
                AddLogEntry("SUCCESS", $"{successCount} archivo(s) procesado(s)");
            }

            IsDragging = false;
            DropZoneText = "Arrastra archivos aquí";
        }

        [RelayCommand]
        public void DragEnter()
        {
            IsDragging = true;
            DropZoneText = "Suelta los archivos aquí";
            AddLogEntry("INFO", "Arrastrando archivos...");
        }

        [RelayCommand]
        public void DragLeave()
        {
            IsDragging = false;
            DropZoneText = "Arrastra archivos aquí";
        }

        [RelayCommand]
        public async Task DeleteFileAsync(ContextFile file)
        {
            if (file == null)
                return;

            var result = MessageBox.Show(
                $"¿Eliminar {file.FileName}?",
                "Confirmar eliminación",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    await _dataService.DeleteContextFileAsync(file.Id);
                    ContextFiles.Remove(file);
                    TotalFiles = ContextFiles.Count;
                    AddLogEntry("SUCCESS", $"{file.FileName} eliminado");
                }
                catch (Exception ex)
                {
                    AddLogEntry("ERROR", $"Error al eliminar: {ex.Message}");
                }
            }
        }

        [RelayCommand]
        public async Task BrowseFilesAsync()
        {
            var openFileDialog = new OpenFileDialog
            {
                Multiselect = true,
                Filter = "Archivos soportados|*.pdf;*.csv;*.txt;*.xlsx;*.xls|Todos los archivos|*.*",
                Title = "Seleccionar archivos de contexto"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                await AddFilesAsync(openFileDialog.FileNames);
            }
        }

        [RelayCommand]
        public void ClearLog()
        {
            ActivityLog.Clear();
            AddLogEntry("INFO", "Registro limpiado");
        }

        public void AddLogEntry(string level, string message)
        {
            var entry = new ActivityLogEntry
            {
                Timestamp = DateTime.Now,
                Level = level,
                Message = message
            };

            // Insert at the beginning
            ActivityLog.Insert(0, entry);

            // Keep only last 50 entries
            while (ActivityLog.Count > 50)
            {
                ActivityLog.RemoveAt(ActivityLog.Count - 1);
            }
        }

        private static string CalculateChecksum(string filePath)
        {
            try
            {
                using var sha256 = System.Security.Cryptography.SHA256.Create();
                using var stream = File.OpenRead(filePath);
                var hash = sha256.ComputeHash(stream);
                return BitConverter.ToString(hash).Replace("-", "").Substring(0, 16);
            }
            catch
            {
                return "SHA256_" + Guid.NewGuid().ToString("N").Substring(0, 16);
            }
        }

        private static long GetFileSize(string filePath)
        {
            try
            {
                if (File.Exists(filePath))
                {
                    return new FileInfo(filePath).Length;
                }
            }
            catch { }
            return 0;
        }
    }

    public partial class ActivityLogEntry : ObservableObject
    {
        [ObservableProperty]
        private DateTime _timestamp;

        [ObservableProperty]
        private string _level = "INFO";

        [ObservableProperty]
        private string _message = "";

        public string FormattedTime => Timestamp.ToString("HH:mm:ss");

        public string LevelColor => Level switch
        {
            "ERROR" => "#ef4444",
            "WARNING" => "#f59e0b",
            "SUCCESS" => "#10b981",
            _ => "#6b7280"
        };
    }
}