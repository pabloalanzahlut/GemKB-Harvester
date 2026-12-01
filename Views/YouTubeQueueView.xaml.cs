using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using FinanzasPersonal.ViewModels;

namespace FinanzasPersonal.Views
{
    public partial class YouTubeQueueView : UserControl
    {
        private YouTubeViewModel _viewModel;

        public YouTubeQueueView()
        {
            InitializeComponent();
            _viewModel = new YouTubeViewModel();
            DataContext = _viewModel;
            
            // Subscribe to DataContext changes
            DataContextChanged += OnDataContextChanged;
            
            // Focus the user control to capture keyboard events
            Focusable = true;
            Loaded += (s, e) => Focus();
        }

        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (e.NewValue is YouTubeViewModel vm)
            {
                _viewModel = vm;
            }
        }

        // ============================================
        // F-02: Drag & Drop Zone with Visual Feedback
        // ============================================
        
        private void OnDragOver(object sender, DragEventArgs e)
        {
            e.Handled = true;
            
            if (e.Data.GetDataPresent(DataFormats.FileDrop) || e.Data.GetDataPresent(DataFormats.Text))
            {
                // Validate content
                if (e.Data.GetDataPresent(DataFormats.FileDrop))
                {
                    string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                    bool hasValidFiles = files.Any(f => IsValidFile(f));
                    
                    if (hasValidFiles)
                    {
                        e.Effects = DragDropEffects.Copy;
                        _viewModel?.SetDragDropState("Valid", "Suelta para agregar archivos válidos");
                    }
                    else
                    {
                        e.Effects = DragDropEffects.None;
                        _viewModel?.SetDragDropState("Invalid", "Solo archivos .vtt, .srt o URLs de YouTube");
                    }
                }
                else if (e.Data.GetDataPresent(DataFormats.Text))
                {
                    string text = (string)e.Data.GetData(DataFormats.Text);
                    if (IsValidUrlOrFile(text))
                    {
                        e.Effects = DragDropEffects.Copy;
                        _viewModel?.SetDragDropState("Valid", "Suelta para agregar");
                    }
                    else
                    {
                        e.Effects = DragDropEffects.None;
                        _viewModel?.SetDragDropState("Invalid", "URL no válida");
                    }
                }
                else
                {
                    e.Effects = DragDropEffects.None;
                    _viewModel?.SetDragDropState("Dragging", "Arrastra aquí...");
                }
            }
            else
            {
                e.Effects = DragDropEffects.None;
                _viewModel?.SetDragDropState("Dragging", "Arrastra aquí...");
            }
            
            // Start pulse animation
            StartPulseAnimation();
        }

        private void OnDragLeave(object sender, DragEventArgs e)
        {
            e.Handled = true;
            _viewModel?.SetDragDropState("Normal", "");
            StopPulseAnimation();
        }

        private async void OnDrop(object sender, DragEventArgs e)
        {
            e.Handled = true;
            _viewModel?.SetDragDropState("Normal", "");
            StopPulseAnimation();
            
            try
            {
                // Handle file drops
                if (e.Data.GetDataPresent(DataFormats.FileDrop))
                {
                    string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                    int validCount = 0;
                    
                    foreach (var file in files)
                    {
                        if (IsValidFile(file))
                        {
                            await _viewModel?.ProcessDroppedFileAsync(file);
                            validCount++;
                        }
                    }
                    
                    if (validCount > 0)
                    {
                        _viewModel?.ShowToast($"{validCount} archivo(s) agregado(s)", "Success");
                    }
                }
                // Handle text/URL drops
                else if (e.Data.GetDataPresent(DataFormats.Text))
                {
                    string text = (string)e.Data.GetData(DataFormats.Text);
                    if (IsValidUrlOrFile(text))
                    {
                        await _viewModel?.ProcessDroppedUrlAsync(text);
                        _viewModel?.ShowToast("URL agregada a la cola", "Success");
                    }
                }
                // Handle Unicode text
                else if (e.Data.GetDataPresent(DataFormats.UnicodeText))
                {
                    string text = (string)e.Data.GetData(DataFormats.UnicodeText);
                    if (IsValidUrlOrFile(text))
                    {
                        await _viewModel?.ProcessDroppedUrlAsync(text);
                        _viewModel?.ShowToast("URL agregada a la cola", "Success");
                    }
                }
            }
            catch (Exception ex)
            {
                _viewModel?.ShowToast($"Error: {ex.Message}", "Error");
            }
        }

        // ============================================
        // F-02: Clipboard Fallback (Ctrl+V)
        // ============================================
        
        private async void OnPreviewKeyDown(object sender, KeyEventArgs e)
        {
            // Check for Ctrl+V
            if (e.Key == Key.V && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            {
                e.Handled = true;
                
                try
                {
                    if (Clipboard.ContainsText())
                    {
                        string clipboardText = Clipboard.GetText();
                        
                        // Check if it's a valid YouTube URL or subtitle file path
                        if (IsValidUrlOrFile(clipboardText))
                        {
                            await _viewModel?.ProcessDroppedUrlAsync(clipboardText);
                            _viewModel?.ShowToast("URL pegada desde portapapeles", "Success");
                        }
                        else
                        {
                            _viewModel?.ShowToast("El portapapeles no contiene una URL válida", "Warning");
                        }
                    }
                    else if (Clipboard.ContainsFileDropList())
                    {
                        var files = Clipboard.GetFileDropList();
                        int validCount = 0;
                        
                        foreach (var file in files.Cast<string>())
                        {
                            if (IsValidFile(file))
                            {
                                await _viewModel?.ProcessDroppedFileAsync(file);
                                validCount++;
                            }
                        }
                        
                        if (validCount > 0)
                        {
                            _viewModel?.ShowToast($"{validCount} archivo(s) pegado(s)", "Success");
                        }
                    }
                }
                catch (Exception ex)
                {
                    _viewModel?.ShowToast($"Error al pegar: {ex.Message}", "Error");
                }
            }
        }

        // ============================================
        // F-03: Selection Controls
        // ============================================
        
        private void OnSelectAllChecked(object sender, RoutedEventArgs e)
        {
            _viewModel?.SelectAllItems(true);
        }

        private void OnSelectAllUnchecked(object sender, RoutedEventArgs e)
        {
            _viewModel?.SelectAllItems(false);
        }

        // ============================================
        // Validation Helpers
        // ============================================
        
        private bool IsValidFile(string filePath)
        {
            if (string.IsNullOrEmpty(filePath)) return false;
            
            string ext = Path.GetExtension(filePath).ToLower();
            return ext == ".vtt" || ext == ".srt" || IsYouTubeUrl(filePath);
        }

        private bool IsValidUrlOrFile(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return false;
            
            // Check if it's a file path
            if (File.Exists(text))
            {
                return IsValidFile(text);
            }
            
            // Check if it's a YouTube URL
            return IsYouTubeUrl(text);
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
        // Animation Helpers
        // ============================================
        
        private void StartPulseAnimation()
        {
            if (FindName("PulseAnimation") is Storyboard storyboard)
            {
                storyboard.Begin();
            }
        }

        private void StopPulseAnimation()
        {
            if (FindName("PulseAnimation") is Storyboard storyboard)
            {
                storyboard.Stop();
            }
        }
    }
}
