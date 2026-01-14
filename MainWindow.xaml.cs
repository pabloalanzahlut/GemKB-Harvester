using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Data;
using System.Globalization;
using FinanzasPersonal.Services;
using FinanzasPersonal.Core.ViewModels;
using FinanzasPersonal.ViewModels;
using FinanzasPersonal.Models;
using FinanzasPersonal.Core.Validation;

namespace FinanzasPersonal.Views
{
    public partial class MainWindow : Window
    {
        private readonly SqliteDataService _dataService;
        private readonly YouTubeTranscriptionService _youtubeService;
        private readonly MainWindowViewModel _viewModel;

        public MainWindow()
        {
            InitializeComponent();
            
            _dataService = new SqliteDataService();
            _youtubeService = new YouTubeTranscriptionService(_dataService);
            _viewModel = new MainWindowViewModel();
            
            DataContext = _viewModel;
            
            Loaded += MainWindow_Loaded;
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                AddLogEntry("INFO", "Sistema iniciado correctamente");
                await CheckOllamaStatusAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error crítico durante el inicio: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ============================================
        // OLLAMA INTEGRATION
        // ============================================
        
        private async Task CheckOllamaStatusAsync()
        {
            var isRunning = await OllamaAIService.IsOllamaRunningAsync();
            if (isRunning)
            {
                AddLogEntry("SUCCESS", "Ollama detectado y funcionando");
                StatusIndicator.Fill = new SolidColorBrush(Colors.Green);
                StatusText.Text = "Sistema listo | Ollama: Online";
            }
            else
            {
                AddLogEntry("WARNING", "Ollama no detectado");
                StatusIndicator.Fill = new SolidColorBrush(Colors.Orange);
                StatusText.Text = "Sistema listo | Ollama: Offline";
            }
        }

        // ============================================
        // CONTEXT MANAGER
        // ============================================
        
        private void Context_DragOver(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
                e.Effects = DragDropEffects.Copy;
            else
                e.Effects = DragDropEffects.None;
        }

        private async void Context_Drop(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(DataFormats.FileDrop))
                return;

            try
            {
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                int successCount = 0;

                foreach (var file in files)
                {
                    try
                    {
                        // Validación Robusta de Archivos
                        var validation = FileValidator.ValidateFile(file);
                        if (!validation.IsValid)
                        {
                            AddLogEntry("WARNING", $"{Path.GetFileName(file)}: {validation.GetErrorMessage().Replace("\n", " ")}");
                            continue;
                        }

                        var integrity = FileValidator.ValidateIntegrity(file);
                        if (!integrity.IsValid)
                        {
                            AddLogEntry("ERROR", $"{Path.GetFileName(file)}: {integrity.GetErrorMessage()}");
                            continue;
                        }

                        var ext = Path.GetExtension(file).ToLower();

                        var contextFile = new ContextFile
                        {
                            FileName = Path.GetFileName(file),
                            FilePath = file,
                            FileType = ext,
                            ExtractedText = ext == ".txt" ? await File.ReadAllTextAsync(file) : "[Binary file]",
                            Checksum = "SHA256_" + Guid.NewGuid().ToString("N").Substring(0, 16),
                            AddedDate = DateTime.Now
                        };

                        await _dataService.AddContextFileAsync(contextFile);
                        successCount++;
                        AddLogEntry("SUCCESS", $"✓ {Path.GetFileName(file)} guardado");
                    }
                    catch (Exception ex)
                    {
                        AddLogEntry("ERROR", $"Error en {Path.GetFileName(file)}: {ex.Message}");
                    }
                }

                ShowToast($"✅ {successCount} archivo(s) procesado(s)", "Success");

                await _viewModel.LoadContextFilesAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error procesando archivos: {ex.Message}", "Error", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ============================================
        // AI ADVISOR
        // ============================================
        
        private async void Analyze_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string prompt = AdvisorInput.Text;

                if (string.IsNullOrWhiteSpace(prompt))
                {
                    MessageBox.Show("Por favor ingrese una pregunta.", "Validación",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                AddChatBubble(prompt, true);
                AdvisorInput.Text = "";

                var domainItem = DomainSelector.SelectedItem as ComboBoxItem;
                string domain = domainItem?.Content.ToString()?.Split(' ').LastOrDefault() ?? "Finanzas";

                // Search in Knowledge Base
                var kbResults = await _dataService.SearchKnowledgeAsync(prompt, domain);
                var context = string.Join("\n\n", kbResults.Select(r => r.Content));

                var masterPrompt = $@"
# Asesor Financiero Personal FIRE

## Contexto de Knowledge Base:
{context}

## Pregunta del usuario ({domain}):
{prompt}

## Instrucciones:
1. Responde basándote SOLO en el contexto proporcionado
2. Si no tienes información suficiente, dilo claramente
3. Sé específico y práctico
4. Responde en español

Responde ahora:
";

                var responseBubble = AddChatBubble("🔄 Analizando...", false);

                var response = await OllamaService.GenerateAsync(masterPrompt, "phi3");
                responseBubble.Text = response;

                ChatScroll.ScrollToEnd();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error inesperado en el Asesor IA: {ex.Message}\n\n{ex.StackTrace}", "Error Crítico", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private TextBlock AddChatBubble(string text, bool isUser)
        {
            var border = new Border
            {
                Background = new SolidColorBrush(isUser ? 
                    (Color)ColorConverter.ConvertFromString("#6366f1") : 
                    (Color)ColorConverter.ConvertFromString("#2D2D44")),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(15),
                Margin = new Thickness(isUser ? 50 : 0, 5, isUser ? 0 : 50, 5),
                HorizontalAlignment = isUser ? HorizontalAlignment.Right : HorizontalAlignment.Left
            };

            var textBlock = new TextBlock
            {
                Text = text,
                Foreground = Brushes.White,
                TextWrapping = TextWrapping.Wrap,
                FontSize = 14
            };

            border.Child = textBlock;
            ChatHistoryPanel.Children.Add(border);
            return textBlock;
        }

        // ============================================
        // YOUTUBE TRANSCRIPTION
        // ============================================

        private async void FetchTranscript_Click(object sender, RoutedEventArgs e)
        {
            var url = YouTubeUrlBox.Text;
            
            if (string.IsNullOrWhiteSpace(url))
            {
                MessageBox.Show("Ingrese una URL de YouTube", "Validación", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            AddLogEntry("INFO", "Obteniendo transcripción...");
            FetchButton.IsEnabled = false;

            try
            {
                var result = await _youtubeService.FetchTranscriptAsync(url);

                if (result.Success)
                {
                    TranscriptTextBox.Text = result.Transcript;
                    AddLogEntry("SUCCESS", "Transcripción obtenida");
                }
                else
                {
                    MessageBox.Show(result.Error, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    AddLogEntry("ERROR", result.Error);
                }
            }
            finally
            {
                FetchButton.IsEnabled = true;
            }
        }

        private async void ProcessTranscript_Click(object sender, RoutedEventArgs e)
        {
            var rawText = TranscriptTextBox.Text;
            
            if (string.IsNullOrWhiteSpace(rawText))
            {
                MessageBox.Show("No hay transcripción para procesar", "Validación", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            AddLogEntry("INFO", "Procesando con SynthLearn...");
            ProcessButton.IsEnabled = false;

            try
            {
                var processed = await _youtubeService.ProcessWithSynthLearnAsync(rawText, "Video");
                ProcessedTextBox.Text = processed;
                AddLogEntry("SUCCESS", "Procesamiento completado");
            }
            catch (Exception ex)
            {
                AddLogEntry("ERROR", $"Error: {ex.Message}");
            }
            finally
            {
                ProcessButton.IsEnabled = true;
            }
        }

        private async void SaveToKB_Click(object sender, RoutedEventArgs e)
        {
            var content = ProcessedTextBox.Text;
            
            if (string.IsNullOrWhiteSpace(content))
            {
                MessageBox.Show("No hay contenido procesado", "Validación", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var domainItem = DomainComboBox.SelectedItem as ComboBoxItem;
            var domain = domainItem?.Content.ToString() ?? "Finanzas";

            AddLogEntry("INFO", "Guardando en Knowledge Base...");

            try
            {
                var videoId = YouTubeUrlBox.Text.Split('=').LastOrDefault() ?? Guid.NewGuid().ToString("N").Substring(0, 11);
                var result = await _youtubeService.SaveToKnowledgeBaseAsync(content, videoId, domain);

                MessageBox.Show(result.Message, "Resultado", MessageBoxButton.OK, 
                    result.Success ? MessageBoxImage.Information : MessageBoxImage.Error);

                if (result.Success)
                {
                    AddLogEntry("SUCCESS", result.Message);
                    TranscriptTextBox.Clear();
                    ProcessedTextBox.Clear();
                    YouTubeUrlBox.Clear();
                }
            }
            catch (Exception ex)
            {
                AddLogEntry("ERROR", $"Error: {ex.Message}");
            }
        }

        // ============================================
        // UTILITIES
        // ============================================
        
        private void AddLogEntry(string level, string message)
        {
            var timestamp = DateTime.Now.ToString("HH:mm:ss");
            var color = level switch
            {
                "ERROR" => "#ef4444",
                "WARNING" => "#f59e0b",
                "SUCCESS" => "#10b981",
                _ => "#6b7280"
            };

            var panel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 2, 0, 2)
            };

            panel.Children.Add(new TextBlock
            {
                Text = timestamp,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#8b8ea8")),
                FontSize = 11,
                Margin = new Thickness(0, 0, 10, 0)
            });

            panel.Children.Add(new TextBlock
            {
                Text = level,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color)),
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 10, 0)
            });

            panel.Children.Add(new TextBlock
            {
                Text = message,
                Foreground = Brushes.White,
                FontSize = 11,
                TextWrapping = TextWrapping.Wrap
            });

            ActivityLog.Children.Insert(1, panel);

            while (ActivityLog.Children.Count > 51)
            {
                ActivityLog.Children.RemoveAt(ActivityLog.Children.Count - 1);
            }
        }

        private void ShowToast(string message, string type = "Info")
        {
            var border = new Border
            {
                Background = type == "Success" ? (Brush)FindResource("SuccessBrush") : 
                             type == "Warning" ? (Brush)FindResource("PrimaryBrush") : 
                             (Brush)FindResource("SurfaceBrush"),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(15, 10, 15, 10),
                Margin = new Thickness(0, 0, 0, 10),
                Opacity = 0,
                BorderBrush = (Brush)FindResource("BorderBrush"),
                BorderThickness = new Thickness(1)
            };

            var text = new TextBlock
            {
                Text = message,
                Foreground = Brushes.White,
                FontWeight = FontWeights.SemiBold
            };

            border.Child = text;
            ToastArea.Children.Add(border);

            // Animation
            var fadeIn = new DoubleAnimation(0, 1, TimeSpan.FromSeconds(0.3));
            var fadeOut = new DoubleAnimation(1, 0, TimeSpan.FromSeconds(0.3));
            fadeOut.BeginTime = TimeSpan.FromSeconds(3);

            fadeOut.Completed += (s, e) => ToastArea.Children.Remove(border);

            border.BeginAnimation(UIElement.OpacityProperty, fadeIn);
            border.BeginAnimation(UIElement.OpacityProperty, fadeOut);
        }

        // Handlers for XAML Click events that delegate to ViewModel
        private void NewTransaction_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.NewTransactionCommand.Execute(null);
        }

        private async void RefreshTransactions_Click(object sender, RoutedEventArgs e)
        {
            await _viewModel.TransactionsVM.LoadDataAsync();
        }
    }

    // ============================================
    // CONVERTER FOR BOOL TO TYPE
    // ============================================
    public class BoolToTypeConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isIncome)
                return isIncome ? "Ingreso" : "Gasto";
            return "Desconocido";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}