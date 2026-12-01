using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Diagnostics;
using System.Threading.Tasks;
using FinanzasPersonal.Core.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;

namespace FinanzasPersonal.Services
{
    public class OllamaAIService : IAIService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<OllamaAIService> _logger;
        private readonly IConfiguration _configuration;
        private readonly IMonitoringService _monitoringService;
        private string _baseUrl;

        public OllamaAIService(HttpClient httpClient, ILogger<OllamaAIService> logger, IMonitoringService monitoringService, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _logger = logger;
            _monitoringService = monitoringService;
            _configuration = configuration;
            _baseUrl = _configuration["Ai:OllamaUrl"]?.Replace("/api/generate", "") ?? "http://localhost:11434";
            _httpClient.Timeout = TimeSpan.FromMinutes(2);
        }

        public async Task<bool> IsOllamaRunningAsync()
        {
            try
            {
                // Usar un timeout corto para la verificación de estado para no bloquear
                using var cts = new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(5));
                var response = await _httpClient.GetAsync($"{_baseUrl}/api/tags", cts.Token);
                return response.IsSuccessStatusCode;
            }
            catch
            {
                // Intentar iniciar Ollama si no responde
                var ollamaPath = _configuration["Ai:OllamaPath"];
                if (!string.IsNullOrEmpty(ollamaPath) && System.IO.File.Exists(ollamaPath))
                {
                    try
                    {
                        _logger.LogInformation("Ollama offline. Intentando iniciar desde: {Path}", ollamaPath);
                        bool isApp = ollamaPath.EndsWith("ollama app.exe", StringComparison.OrdinalIgnoreCase);
                        var arguments = ollamaPath.EndsWith("ollama.exe", StringComparison.OrdinalIgnoreCase) ? "serve" : string.Empty;
                        
                        var psi = new ProcessStartInfo
                        {
                            FileName = ollamaPath,
                            Arguments = arguments,
                            UseShellExecute = isApp,
                            CreateNoWindow = !isApp
                        };
                        Process.Start(psi);
                        
                        // Esperar brevemente a que inicie
                        await Task.Delay(2000);
                        // Reintentar ping
                        try { return (await _httpClient.GetAsync($"{_baseUrl}/api/tags")).IsSuccessStatusCode; } catch { }
                    }
                    catch (Exception ex) { _logger.LogError(ex, "Error al auto-iniciar Ollama"); }
                }
                return false;
            }
        }

        public async Task<string> ProcessPromptAsync(string prompt, string model = "phi3")
        {
            string configuredModel = _configuration["Ai:Model"] ?? model;
            int maxRetries = 3;
            int currentRetry = 0;
            
            while (currentRetry < maxRetries)
            {
                try
                {
                    var requestBody = new
                    {
                        model = configuredModel,
                        prompt = prompt,
                        stream = false
                    };

                    var content = new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");
                    
                    var sw = Stopwatch.StartNew();
                    var response = await _httpClient.PostAsync($"{_baseUrl}/api/generate", content);
                    sw.Stop();

                    _monitoringService.TrackLatency("AI_GENERATE", sw.ElapsedMilliseconds);

                    if (response.IsSuccessStatusCode)
                    {
                        var jsonResponse = await response.Content.ReadAsStringAsync();
                        var result = JsonSerializer.Deserialize<OllamaResponse>(jsonResponse, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                        return result?.Response ?? string.Empty;
                    }
                    
                    return $"Error: {response.StatusCode}";
                }
                catch (TaskCanceledException)
                {
                    _logger.LogWarning("Ollama API request timed out after {Timeout} minutes", _httpClient.Timeout.TotalMinutes);
                    return "Error: AI Service Timed Out. The model is taking too long to respond.";
                }
                catch (Exception ex)
                {
                    currentRetry++;
                    _logger.LogError(ex, "Error calling Ollama API. Retry {Retry}/{Max}", currentRetry, maxRetries);
                    
                    if (currentRetry >= maxRetries)
                        return $"Fallback Error after {maxRetries} retries: {ex.Message}";
                    
                    await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, currentRetry)));
                }
            }
            return "Error: Failed to process prompt.";
        }

        public async Task<string> AnalyzeTransactionAsync(string description, decimal amount)
        {
            var prompt = $"Analyze this financial transaction: '{description}' for amount {amount}. Suggest a category (e.g., Food, Transport, Utilities, Entertainment, Salary). Return ONLY the category name.";
            
            if (await IsOllamaRunningAsync())
            {
                var response = await ProcessPromptAsync(prompt);
                return response.Trim();
            }

            return "Uncategorized (Ollama Offline)";
        }

        /// <summary>
        /// Static helper to check if Ollama is running using default localhost URL
        /// </summary>
        public static async Task<bool> CheckOllamaRunningAsync(string baseUrl = "http://localhost:11434")
        {
            try
            {
                using var client = new HttpClient();
                client.Timeout = TimeSpan.FromSeconds(5);
                var response = await client.GetAsync($"{baseUrl}/api/tags");
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        private class OllamaResponse
        {
            public string model { get; set; } = string.Empty;
            public string created_at { get; set; } = string.Empty;
            public string Response { get; set; } = string.Empty;
            public bool done { get; set; }
        }
    }
}
