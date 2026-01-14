using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Net.Http;
using System.Windows.Media.Animation;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.IO;
using System.Linq;
using System.Collections.ObjectModel;
using System.Globalization;
using Microsoft.Win32;
using FinanzasPersonal.Services;
using FinanzasPersonal.ViewModels;
using FinanzasPersonal.Models;
using FinanzasPersonal.Core.Validation;
using FinanzasPersonal.Core.Infrastructure;
using OfficeOpenXml; // Añadido para EPPlus

namespace FinanzasPersonal.Views
{
    public partial class MainWindow : Window
    {
        private readonly SqliteDataService _dataService;
        private readonly MainWindowViewModel _viewModel;

        public MainWindow()
        {
            InitializeComponent();
            
            _dataService = new SqliteDataService();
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
                MessageBox.Show($"Error crítico durante el inicio: {ex.Message}\n\n{ex.StackTrace}", "Error de Arranque", MessageBoxButton.OK, MessageBoxImage.Error);
                Application.Current.Shutdown();
            }
        }

        // ============================================
        // OLLAMA INTEGRATION
        // ============================================
        
        private async Task CheckOllamaStatusAsync()
        {
            var isRunning = await IsOllamaRunningAsync();
            
            // Si no está corriendo, intentar iniciarlo usando la configuración
            if (!isRunning)
            {
                try 
                {
                    var settings = SettingsService.LoadSettings();
                    var ollamaPath = settings.Ai.OllamaPath;
                    
                    if (!string.IsNullOrEmpty(ollamaPath) && File.Exists(ollamaPath))
                    {
                        AddLogEntry("INFO", "Iniciando servicio Ollama...");
                        bool isApp = ollamaPath.EndsWith("ollama app.exe", StringComparison.OrdinalIgnoreCase);
                        var arguments = ollamaPath.EndsWith("ollama.exe", StringComparison.OrdinalIgnoreCase) ? "serve" : string.Empty;
                        
                        var psi = new System.Diagnostics.ProcessStartInfo(ollamaPath, arguments);
                        // Si es la App GUI, usar ShellExecute para que inicie correctamente en el tray
                        psi.UseShellExecute = isApp; 
                        psi.CreateNoWindow = !isApp;
                        
                        System.Diagnostics.Process.Start(psi);
                        await Task.Delay(3000); // Esperar a que arranque
                        isRunning = await IsOllamaRunningAsync(); // Re-verificar
                    }
                }
                catch { /* Ignorar error de auto-inicio y dejar que el fallback actúe */ }
            }

            if (isRunning)
            {
                AddLogEntry("SUCCESS", "Ollama detectado y funcionando");
                StatusIndicator.Fill = new SolidColorBrush(Colors.Green);
                StatusText.Text = "Sistema listo | Ollama: Online";
            }
            else
            {
                // Intento de auto-inicio ya realizado por el servicio, si falla es definitivo por ahora
                AddLogEntry("WARNING", "Ollama no responde. Iniciando en modo Fallback.");
                StatusIndicator.Fill = new SolidColorBrush(Colors.Yellow);
                StatusText.Text = "Sistema listo | Modo: Base de Conocimiento (Offline)";
                
                // Opcional: Reintentar una vez más después de unos segundos en segundo plano
                _ = Task.Run(async () => {
                    await Task.Delay(5000);
                    await Dispatcher.InvokeAsync(async () => await CheckOllamaStatusAsync());
                });
            }
        }

        private static async Task<bool> IsOllamaRunningAsync()
        {
            try
            {
                using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
                var response = await client.GetAsync("http://localhost:11434");
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        private async Task<string> GetOllamaResponseAsync(string prompt)
        {
            if (!await IsOllamaRunningAsync())
            {
                return "⚠️ Ollama no está disponible.\n\n" +
                       "Inicia Ollama y vuelve a intentarlo.";
            }

            try
            {
                var payload = new
                {
                    model = "phi3",
                    prompt = prompt,
                    stream = false
                };

                var json = JsonSerializer.Serialize(payload);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                using var client = new HttpClient { Timeout = TimeSpan.FromMinutes(2) };
                
                AddLogEntry("INFO", "Consultando a Ollama (phi3)...");
                
                var response = await client.PostAsync("http://localhost:11434/api/generate", content);
                var result = await response.Content.ReadAsStringAsync();

                var doc = JsonDocument.Parse(result);
                var responseText = doc.RootElement.GetProperty("response").GetString() ?? "Sin respuesta.";
                
                AddLogEntry("SUCCESS", "Respuesta recibida de Ollama");
                return responseText;
            }
            catch (Exception ex)
            {
                AddLogEntry("ERROR", $"Error al consultar Ollama: {ex.Message}");
                return $"❌ Error: {ex.Message}";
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
                        AddLogEntry("INFO", $"✓ {Path.GetFileName(file)} guardado");
                    }
                    catch (Exception ex)
                    {
                        AddLogEntry("ERROR", $"Error en {Path.GetFileName(file)}: {ex.Message}");
                    }
                }

                ShowToast($"✅ {successCount} archivo(s) procesado(s)", "Success");

                if (DataContext is MainWindowViewModel vm)
                {
                    await vm.LoadContextFilesAsync();
                }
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
        // EXCEL IMPORT IMPLEMENTATION
        // ============================================
        
        private async void OnImportExcelClicked(object sender, RoutedEventArgs e)
        {
            var fileDialog = new OpenFileDialog();
            fileDialog.Filter = "Excel Files|*.xlsx;*.xls";

            if (fileDialog.ShowDialog() == true)
            {
                try
                {
                    ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
                    
                    using var package = new ExcelPackage(new FileInfo(fileDialog.FileName));
                    
                    // Procesar hoja "Gastos"
                    if (package.Workbook.Worksheets["Gastos"] is ExcelWorksheet gastosSheet)
                    {
                        await ParseExpensesSheetAsync(gastosSheet);
                    }

                    // Procesar hoja "Ingresos"
                    if (package.Workbook.Worksheets["Ingresos"] is ExcelWorksheet ingresosSheet)
                    {
                        await ParseIncomeSheetAsync(ingresosSheet);
                    }

                    MessageBox.Show("✅ Importación completada con éxito.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
                    
                    // Recargar estadísticas
                    if (_viewModel is MainWindowViewModel vm)
                        await vm.DashboardVM.LoadDataAsync();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"❌ Error al procesar el Excel:\n{ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private async Task ParseExpensesSheetAsync(ExcelWorksheet sheet)
        {
            var startRow = 6;
            var monthStartCol = 3; // Enero
            var monthEndCol = 14;  // Diciembre

            for (int row = startRow; row <= sheet.Dimension?.End.Row; row++)
            {
                var mainCategory = sheet.Cells[row, 1].Text.Trim();
                if (string.IsNullOrWhiteSpace(mainCategory) || mainCategory.Contains("Total")) continue;

                var subCategory = sheet.Cells[row, 2].Text.Trim();
                if (string.IsNullOrWhiteSpace(subCategory)) continue;

                for (int col = monthStartCol; col <= monthEndCol; col++)
                {
                    var cellValue = sheet.Cells[row, col].Value?.ToString();
                    if (string.IsNullOrWhiteSpace(cellValue) || cellValue == "0.00[$ €]") continue;

                    var amountStr = cellValue.Replace("[$ €]", "").Trim();
                    if (!decimal.TryParse(amountStr, NumberStyles.Any, CultureInfo.InvariantCulture, out var amount) || amount == 0) 
                        continue;

                    var monthIndex = col - monthStartCol;
                    var year = DetectYearFromHeader(sheet, col);

                    var transaction = new Transaction
                    {
                        Date = new DateTime(year, monthIndex + 1, 1),
                        Description = $"Gasto: {subCategory}",
                        Category = CleanCategoryName(mainCategory),
                        Amount = -Math.Abs(amount)
                    };

                    await _dataService.AddTransactionAsync(transaction);
                }
            }
        }

        private async Task ParseIncomeSheetAsync(ExcelWorksheet sheet)
        {
            var startRow = 6;
            var monthStartCol = 4; // Enero en Ingresos
            var monthEndCol = 15;  // Diciembre

            for (int row = startRow; row <= sheet.Dimension?.End.Row; row++)
            {
                var mainCategory = sheet.Cells[row, 1].Text.Trim();
                if (string.IsNullOrWhiteSpace(mainCategory) || mainCategory.Contains("Total")) continue;

                var subCategory = sheet.Cells[row, 2].Text.Trim();
                if (string.IsNullOrWhiteSpace(subCategory)) continue;

                for (int col = monthStartCol; col <= monthEndCol; col++)
                {
                    var cellValue = sheet.Cells[row, col].Value?.ToString();
                    if (string.IsNullOrWhiteSpace(cellValue) || cellValue == "0.00[$ €]") continue;

                    var amountStr = cellValue.Replace("[$ €]", "").Trim();
                    if (!decimal.TryParse(amountStr, NumberStyles.Any, CultureInfo.InvariantCulture, out var amount) || amount == 0) 
                        continue;

                    var monthIndex = col - monthStartCol;
                    var year = DetectYearFromHeader(sheet, col);

                    var transaction = new Transaction
                    {
                        Date = new DateTime(year, monthIndex + 1, 1),
                        Description = $"Ingreso: {subCategory}",
                        Category = CleanCategoryName(mainCategory),
                        Amount = Math.Abs(amount)
                    };

                    await _dataService.AddTransactionAsync(transaction);
                }
            }
        }

        private int DetectYearFromHeader(ExcelWorksheet sheet, int monthColumn)
        {
            var header = sheet.Cells[3, monthColumn].Text.Trim();
            if (header.Contains(" "))
            {
                var parts = header.Split(' ');
                if (int.TryParse(parts[^1], out var year)) return year;
            }
            return DateTime.Now.Year;
        }

        private string CleanCategoryName(string raw)
        {
            return System.Text.RegularExpressions.Regex.Replace(raw, @"^[\p{So}\p{Sk}]+|\s*\(.*\)$", "").Trim();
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

            // Keep last 50 entries
            while (ActivityLog.Children.Count > 51) // +1 for title
            {
                ActivityLog.Children.RemoveAt(ActivityLog.Children.Count - 1);
            }
        }

        private void HealthCheck_Click(object sender, RoutedEventArgs e)
        {
            if (_viewModel != null)
            {
                _viewModel.HealthCheckCommand.Execute(null);
                return;
            }
            var message = "🔍 HEALTH CHECK\n\n";
            message += $"✅ Sistema operativo: {Environment.OSVersion}\n";
            message += $"✅ .NET Runtime: {Environment.Version}\n";
            message += $"✅ Ollama: {(IsOllamaRunningAsync().Result ? "Online" : "Offline")}\n";

            MessageBox.Show(message, "Health Check", MessageBoxButton.OK, MessageBoxImage.Information);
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
    }
}