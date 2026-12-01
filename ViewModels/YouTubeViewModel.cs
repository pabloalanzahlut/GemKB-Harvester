using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FinanzasPersonal.Models;
using FinanzasPersonal.Services;
using FinanzasPersonal.Views.Components;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace FinanzasPersonal.ViewModels
{
    public partial class YouTubeViewModel : ObservableObject
    {
        private readonly SqliteDataService _dataService;
        private readonly YouTubeAutoTranscriptService _fetcher;
        private readonly YouTubeTranscriptionService _processor;
        private readonly DispatcherTimer _refreshTimer;

        // F-02: Drag & Drop State
        [ObservableProperty]
        private string _dragDropState = "Normal";
        
        [ObservableProperty]
        private string _dragDropMessage = "";
        
        [ObservableProperty]
        private Brush _dragDropMessageColor = Brushes.White;

        // Basic Properties
        [ObservableProperty]
        private string _urlInput = "";

        [ObservableProperty]
        private ObservableCollection<YouTubeQueueItem> _queueItems = new();

        [ObservableProperty]
        private bool _isProcessing = false;

        [ObservableProperty]
        private string _statusMessage = "Cola lista";

        [ObservableProperty]
        private int _totalItems = 0;

        [ObservableProperty]
        private int _completedItems = 0;

        [ObservableProperty]
        private int _pendingItems = 0;

        // F-03: Selection Properties
        [ObservableProperty]
        private bool _selectAllChecked = false;
        
        [ObservableProperty]
        private bool _hasSelectedItems = false;
        
        [ObservableProperty]
        private string _selectedCountText = "";

        public YouTubeViewModel()
        {
            _dataService = new SqliteDataService();
            _fetcher = new YouTubeAutoTranscriptService();
            _processor = new YouTubeTranscriptionService(_dataService);

            // Timer to refresh UI
            _refreshTimer = new DispatcherTimer();
            _refreshTimer.Interval = TimeSpan.FromSeconds(2);
            _refreshTimer.Tick += async (s, e) => await RefreshQueueAsync();
            _refreshTimer.Start();

            _ = LoadQueueAsync();
        }

        // ============================================
        // F-02: Drag & Drop Methods
        // ============================================
        
        public void SetDragDropState(string state, string message)
        {
            DragDropState = state;
            DragDropMessage = message;
            DragDropMessageColor = state switch
            {
                "Valid" => Brushes.LimeGreen,
                "Invalid" => Brushes.IndianRed,
                "Dragging" => Brushes.Orange,
                _ => Brushes.White
            };
        }

        public async Task ProcessDroppedFileAsync(string filePath)
        {
            try
            {
                string ext = Path.GetExtension(filePath).ToLower();
                
                if (ext == ".vtt" || ext == ".srt")
                {
                    // Process subtitle file
                    string content = await File.ReadAllTextAsync(filePath);
                    var item = new YouTubeQueueItem
                    {
                        VideoUrl = filePath,
                        Title = Path.GetFileNameWithoutExtension(filePath),
                        Status = "Pending",
                        Progress = 0,
                        AddedDate = DateTime.Now
                    };
                    
                    await _dataService.AddYouTubeQueueItemAsync(item);
                    QueueItems.Add(item);
                    UpdateStats();
                }
                else if (IsYouTubeUrl(filePath))
                {
                    // It's a YouTube URL
                    await ProcessDroppedUrlAsync(filePath);
                }
            }
            catch (Exception ex)
            {
                ShowToast($"Error procesando archivo: {ex.Message}", "Error");
            }
        }

        public async Task ProcessDroppedUrlAsync(string url)
        {
            try
            {
                var item = new YouTubeQueueItem
                {
                    VideoUrl = url.Trim(),
                    Title = "Cargando...",
                    Status = "Pending",
                    Progress = 0,
                    AddedDate = DateTime.Now
                };

                await _dataService.AddYouTubeQueueItemAsync(item);
                QueueItems.Add(item);
                
                UpdateStats();
                StatusMessage = $"✅ URL agregada a la cola";
            }
            catch (Exception ex)
            {
                StatusMessage = $"❌ Error: {ex.Message}";
            }
        }

        private bool IsYouTubeUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return false;
            
            string lowerUrl = url.ToLower().Trim();
            return lowerUrl.Contains("youtube.com/watch") || 
                   lowerUrl.Contains("youtu.be/") ||
                   lowerUrl.Contains("youtube.com/shorts/");
        }

        // ============================================
        // F-03: Selection Methods
        // ============================================
        
        public void SelectAllItems(bool select)
        {
            foreach (var item in QueueItems)
            {
                item.IsSelected = select;
            }
            UpdateSelectionStats();
        }

        [RelayCommand]
        private void SelectNone()
        {
            SelectAllItems(false);
            SelectAllChecked = false;
        }

        [RelayCommand]
        private async Task ProcessSelectedAsync()
        {
            var selectedItems = QueueItems.Where(i => i.IsSelected && i.Status == "Pending").ToList();
            
            if (selectedItems.Count == 0)
            {
                ShowToast("No hay items seleccionados pendientes", "Warning");
                return;
            }

            IsProcessing = true;
            StatusMessage = $"▶️ Procesando {selectedItems.Count} items seleccionados...";

            try
            {
                foreach (var item in selectedItems)
                {
                    if (!IsProcessing) break;

                    item.Status = "Processing";
                    await _dataService.UpdateYouTubeQueueItemAsync(item);

                    try
                    {
                        var transcriptionResult = await _fetcher.GetTranscriptAsync(item.VideoUrl);
                        
                        if (transcriptionResult?.Success == true)
                        {
                            if (!string.IsNullOrEmpty(transcriptionResult.Title))
                            {
                                item.Title = transcriptionResult.Title;
                            }

                            var video = new YouTubeVideo
                            {
                                Url = item.VideoUrl,
                                Title = item.Title,
                                Transcription = transcriptionResult.Transcript,
                                ProcessedDate = DateTime.Now
                            };

                            await _dataService.AddYouTubeVideoAsync(video);
                            
                            item.Status = "Completed";
                            item.Progress = 100;
                            item.Log = $"Transcripción completada ({transcriptionResult.Transcript.Length} caracteres)";
                            item.IsSelected = false;
                        }
                        else
                        {
                            item.Status = "Error";
                            item.Log = $"Error: {transcriptionResult?.Error ?? "Desconocido"}";
                        }
                    }
                    catch (Exception ex)
                    {
                        item.Status = "Error";
                        item.Log = $"Error: {ex.Message}";
                    }

                    await _dataService.UpdateYouTubeQueueItemAsync(item);
                    UpdateStats();
                }

                ShowToast($"{selectedItems.Count} items procesados", "Success");
                SelectAllChecked = false;
            }
            catch (Exception ex)
            {
                ShowToast($"Error en procesamiento: {ex.Message}", "Error");
            }
            finally
            {
                IsProcessing = false;
                StatusMessage = "✅ Procesamiento completado";
                UpdateSelectionStats();
            }
        }

        [RelayCommand]
        private async Task DeleteSelectedAsync()
        {
            var selectedItems = QueueItems.Where(i => i.IsSelected).ToList();
            
            if (selectedItems.Count == 0)
            {
                ShowToast("No hay items seleccionados", "Warning");
                return;
            }

            var result = MessageBox.Show(
                $"¿Eliminar {selectedItems.Count} items seleccionados?",
                "Confirmar",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    foreach (var item in selectedItems)
                    {
                        await _dataService.DeleteYouTubeQueueItemAsync(item.Id);
                        QueueItems.Remove(item);
                    }
                    
                    ShowToast($"{selectedItems.Count} items eliminados", "Success");
                    SelectAllChecked = false;
                    UpdateStats();
                }
                catch (Exception ex)
                {
                    ShowToast($"Error al eliminar: {ex.Message}", "Error");
                }
            }
        }

        [RelayCommand]
        private void CopySelectedUrls()
        {
            var selectedUrls = QueueItems.Where(i => i.IsSelected).Select(i => i.VideoUrl).ToList();
            
            if (selectedUrls.Count == 0)
            {
                ShowToast("No hay items seleccionados", "Warning");
                return;
            }

            try
            {
                Clipboard.SetText(string.Join(Environment.NewLine, selectedUrls));
                ShowToast($"{selectedUrls.Count} URLs copiadas al portapapeles", "Success");
            }
            catch (Exception ex)
            {
                ShowToast($"Error al copiar: {ex.Message}", "Error");
            }
        }

        private void UpdateSelectionStats()
        {
            var selectedCount = QueueItems.Count(i => i.IsSelected);
            HasSelectedItems = selectedCount > 0;
            SelectedCountText = selectedCount > 0 ? $"{selectedCount} seleccionado(s)" : "";
            
            // Update select all checkbox state
            if (selectedCount == 0)
            {
                SelectAllChecked = false;
            }
            else if (selectedCount == QueueItems.Count && QueueItems.Count > 0)
            {
                SelectAllChecked = true;
            }
        }

        // ============================================
        // F-04: Toast Notification Helper
        // ============================================
        
        public void ShowToast(string message, string type)
        {
            ToastNotification.ToastType toastType = type switch
            {
                "Success" => ToastNotification.ToastType.Success,
                "Error" => ToastNotification.ToastType.Error,
                "Warning" => ToastNotification.ToastType.Warning,
                _ => ToastNotification.ToastType.Info
            };
            
            string title = type switch
            {
                "Success" => "Éxito",
                "Error" => "Error",
                "Warning" => "Advertencia",
                _ => "Información"
            };
            
            // Show using static method or through Application.Current.MainWindow
            Application.Current.Dispatcher.Invoke(() =>
            {
                ToastManager.ShowInfo(title, message, 3);
            });
        }

        // ============================================
        // Existing Methods
        // ============================================
        
        [RelayCommand]
        private async Task AddToQueueAsync()
        {
            if (string.IsNullOrWhiteSpace(UrlInput))
            {
                StatusMessage = "⚠️ Ingresa una URL válida";
                return;
            }

            try
            {
                await ProcessDroppedUrlAsync(UrlInput);
                UrlInput = "";
            }
            catch (Exception ex)
            {
                StatusMessage = $"❌ Error: {ex.Message}";
            }
        }

        [RelayCommand]
        private async Task StartProcessingAsync()
        {
            if (IsProcessing)
                return;

            IsProcessing = true;
            StatusMessage = "▶️ Procesando cola...";

            try
            {
                var pendingItems = await _dataService.GetPendingYouTubeQueueItemsAsync();
                
                foreach (var item in pendingItems)
                {
                    if (!IsProcessing)
                        break;

                    item.Status = "Processing";
                    await _dataService.UpdateYouTubeQueueItemAsync(item);

                    try
                    {
                        var transcriptionResult = await _fetcher.GetTranscriptAsync(item.VideoUrl);
                        
                        if (transcriptionResult?.Success == true)
                        {
                            if (!string.IsNullOrEmpty(transcriptionResult.Title))
                            {
                                item.Title = transcriptionResult.Title;
                            }

                            var video = new YouTubeVideo
                            {
                                Url = item.VideoUrl,
                                Title = item.Title,
                                Transcription = transcriptionResult.Transcript,
                                ProcessedDate = DateTime.Now
                            };

                            await _dataService.AddYouTubeVideoAsync(video);
                            
                            item.Status = "Completed";
                            item.Progress = 100;
                            item.Log = $"Transcripción completada ({transcriptionResult.Transcript.Length} caracteres)";
                        }
                        else
                        {
                            item.Status = "Error";
                            item.Log = $"No se pudo obtener transcripción: {transcriptionResult?.Error ?? "Unknown error"}";
                        }
                    }
                    catch (Exception ex)
                    {
                        item.Status = "Error";
                        item.Log = $"Error: {ex.Message}";
                    }

                    await _dataService.UpdateYouTubeQueueItemAsync(item);
                    UpdateStats();
                }

                StatusMessage = "✅ Procesamiento completado";
            }
            catch (Exception ex)
            {
                StatusMessage = $"❌ Error en procesamiento: {ex.Message}";
            }
            finally
            {
                IsProcessing = false;
            }
        }

        [RelayCommand]
        private void PauseProcessing()
        {
            IsProcessing = false;
            StatusMessage = "⏸️ Procesamiento pausado";
        }

        [RelayCommand]
        private async Task ClearQueueAsync()
        {
            var result = MessageBox.Show(
                "¿Eliminar todos los items de la cola?",
                "Confirmar",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    await _dataService.ClearYouTubeQueueAsync();
                    QueueItems.Clear();
                    StatusMessage = "🧹 Cola limpiada";
                    UpdateStats();
                    SelectAllChecked = false;
                }
                catch (Exception ex)
                {
                    StatusMessage = $"❌ Error al limpiar: {ex.Message}";
                }
            }
        }

        [RelayCommand]
        private async Task RemoveItemAsync(YouTubeQueueItem item)
        {
            if (item == null)
                return;

            try
            {
                await _dataService.DeleteYouTubeQueueItemAsync(item.Id);
                QueueItems.Remove(item);
                StatusMessage = $"🗑️ Item eliminado";
                UpdateStats();
                UpdateSelectionStats();
            }
            catch (Exception ex)
            {
                StatusMessage = $"❌ Error al eliminar: {ex.Message}";
            }
        }

        private async Task LoadQueueAsync()
        {
            try
            {
                var items = await _dataService.GetAllYouTubeQueueItemsAsync();
                QueueItems.Clear();
                
                int counter = 1;
                foreach (var item in items)
                {
                    item.DisplayNumber = counter++;
                    item.PropertyChanged += (s, e) =>
                    {
                        if (e.PropertyName == nameof(YouTubeQueueItem.IsSelected))
                        {
                            UpdateSelectionStats();
                        }
                    };
                    QueueItems.Add(item);
                }
                
                UpdateStats();
            }
            catch (Exception ex)
            {
                StatusMessage = $"❌ Error al cargar cola: {ex.Message}";
            }
        }

        private async Task RefreshQueueAsync()
        {
            try
            {
                var items = await _dataService.GetAllYouTubeQueueItemsAsync();
                
                // Update existing items
                foreach (var item in items)
                {
                    var existing = QueueItems.FirstOrDefault(i => i.Id == item.Id);
                    if (existing != null)
                    {
                        existing.Status = item.Status;
                        existing.Progress = item.Progress;
                        existing.Log = item.Log;
                        existing.Title = item.Title;
                    }
                    else
                    {
                        item.DisplayNumber = QueueItems.Count + 1;
                        item.PropertyChanged += (s, e) =>
                        {
                            if (e.PropertyName == nameof(YouTubeQueueItem.IsSelected))
                            {
                                UpdateSelectionStats();
                            }
                        };
                        QueueItems.Add(item);
                    }
                }

                // Remove items that no longer exist
                var toRemove = QueueItems.Where(i => !items.Any(item => item.Id == i.Id)).ToList();
                foreach (var item in toRemove)
                {
                    QueueItems.Remove(item);
                }

                UpdateStats();
                UpdateSelectionStats();
            }
            catch { }
        }

        private void UpdateStats()
        {
            TotalItems = QueueItems.Count;
            CompletedItems = QueueItems.Count(i => i.Status == "Completed");
            PendingItems = QueueItems.Count(i => i.Status == "Pending" || i.Status == "Processing");
        }
    }

    // F-03: Extended Queue Item with Selection Support
    public partial class YouTubeQueueItem : ObservableObject
    {
        [ObservableProperty]
        private int _id;
        
        [ObservableProperty]
        private string _videoUrl = "";
        
        [ObservableProperty]
        private string _title = "";
        
        [ObservableProperty]
        private string _status = "Pending";
        
        [ObservableProperty]
        private int _progress = 0;
        
        [ObservableProperty]
        private string _log = "";
        
        [ObservableProperty]
        private DateTime _addedDate = DateTime.Now;
        
        // F-03: Selection Support
        [ObservableProperty]
        private bool _isSelected = false;
        
        // F-03: Display Number
        [ObservableProperty]
        private int _displayNumber = 0;
    }
}
