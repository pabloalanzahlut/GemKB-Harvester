using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FinanzasPersonal.Models;
using FinanzasPersonal.Services;
using System;
using System.Collections.ObjectModel;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;

namespace FinanzasPersonal.ViewModels
{
    public partial class AdvisorViewModel : ObservableObject
    {
        private readonly SqliteDataService _dataService;

        [ObservableProperty]
        private string _inputText = "";

        [ObservableProperty]
        private string _selectedDomain = "Finanzas";

        [ObservableProperty]
        private ObservableCollection<ChatMessage> _chatHistory = new();

        [ObservableProperty]
        private bool _isAnalyzing = false;

        [ObservableProperty]
        private string _statusMessage = "Sistema listo";

        public string[] AvailableDomains => new[] { "Finanzas", "Inversiones", "Negocios" };

        public AdvisorViewModel()
        {
            _dataService = new SqliteDataService();
            AddWelcomeMessage();
        }

        private void AddWelcomeMessage()
        {
            ChatHistory.Add(new ChatMessage
            {
                Text = "¡Bienvenido al AI Advisor de Finanzas Personales!\n\nPuedo ayudarte con:\n• Análisis de tus transacciones\n• Recomendaciones de ahorro\n• Estrategias FIRE\n• Optimización de gastos\n\n¿En qué puedo ayudarte hoy?",
                IsUser = false,
                Timestamp = DateTime.Now
            });
        }

        [RelayCommand]
        private async Task SendMessage()
        {
            if (string.IsNullOrWhiteSpace(InputText))
                return;

            var userMessage = InputText.Trim();
            InputText = "";

            // Add user message
            ChatHistory.Add(new ChatMessage
            {
                Text = userMessage,
                IsUser = true,
                Timestamp = DateTime.Now
            });

            IsAnalyzing = true;
            StatusMessage = "🔄 Analizando...";

            try
            {
                // Search in Knowledge Base
                var kbResults = await _dataService.SearchKnowledgeAsync(userMessage, SelectedDomain);
                var context = string.Join("\n\n", kbResults.Select(r => r.Content));

                var masterPrompt = $@"
# Asesor Financiero Personal FIRE

## Contexto de Knowledge Base:
{context}

## Pregunta del usuario ({SelectedDomain}):
{userMessage}

## Instrucciones:
1. Responde basándote SOLO en el contexto proporcionado
2. Si no tienes información suficiente, dilo claramente
3. Sé específico y práctico
4. Responde en español

Responde ahora:
";

                var response = await GetOllamaResponseAsync(masterPrompt);

                ChatHistory.Add(new ChatMessage
                {
                    Text = response,
                    IsUser = false,
                    Timestamp = DateTime.Now
                });

                StatusMessage = "✅ Respuesta recibida";
            }
            catch (Exception ex)
            {
                ChatHistory.Add(new ChatMessage
                {
                    Text = $"❌ Error: {ex.Message}",
                    IsUser = false,
                    Timestamp = DateTime.Now,
                    IsError = true
                });
                StatusMessage = "❌ Error al consultar IA";
            }
            finally
            {
                IsAnalyzing = false;
            }
        }

        private async Task<string> GetOllamaResponseAsync(string prompt)
        {
            if (!await IsOllamaRunningAsync())
            {
                return "⚠️ Ollama no está disponible.\n\nInicia Ollama y vuelve a intentarlo.";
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
                var content = new System.Net.Http.StringContent(json, System.Text.Encoding.UTF8, "application/json");

                using var client = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromMinutes(2) };

                var response = await client.PostAsync("http://localhost:11434/api/generate", content);
                var result = await response.Content.ReadAsStringAsync();

                var doc = JsonDocument.Parse(result);
                var responseText = doc.RootElement.GetProperty("response").GetString() ?? "Sin respuesta.";

                return responseText;
            }
            catch (Exception ex)
            {
                return $"❌ Error al consultar Ollama: {ex.Message}";
            }
        }

        private static async Task<bool> IsOllamaRunningAsync()
        {
            try
            {
                using var client = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(5) };
                var response = await client.GetAsync("http://localhost:11434");
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        [RelayCommand]
        private void ClearChat()
        {
            ChatHistory.Clear();
            AddWelcomeMessage();
            StatusMessage = "Chat limpiado";
        }
    }

    public partial class ChatMessage : ObservableObject
    {
        [ObservableProperty]
        private string _text = "";

        [ObservableProperty]
        private bool _isUser = false;

        [ObservableProperty]
        private DateTime _timestamp;

        [ObservableProperty]
        private bool _isError = false;

        public Brush BackgroundColor => IsUser ?
            new SolidColorBrush((Color)ColorConverter.ConvertFromString("#6366f1")) :
            new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2D2D44"));

        public Brush TextColor => IsError ?
            new SolidColorBrush((Color)ColorConverter.ConvertFromString("#ef4444")) :
            Brushes.White;

        public HorizontalAlignment Alignment => IsUser ?
            HorizontalAlignment.Right :
            HorizontalAlignment.Left;

        public Thickness Margin => IsUser ?
            new Thickness(50, 5, 0, 5) :
            new Thickness(0, 5, 50, 5);
    }
}