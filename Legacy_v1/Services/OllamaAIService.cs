using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using GemKBHarvester.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace GemKBHarvester.Services
{
    public class OllamaAIService : IAIService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<OllamaAIService> _logger;
        private readonly string _baseUrl = "http://localhost:11434";

        public OllamaAIService(HttpClient httpClient, ILogger<OllamaAIService> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
            _httpClient.Timeout = TimeSpan.FromMinutes(2);
        }

        public async Task<bool> IsOllamaRunningAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync($"{_baseUrl}/api/tags");
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        public async Task<string> ProcessPromptAsync(string prompt, string model = "llama3")
        {
            try
            {
                var requestBody = new
                {
                    model = model,
                    prompt = prompt,
                    stream = false
                };

                var content = new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");
                var response = await _httpClient.PostAsync($"{_baseUrl}/api/generate", content);

                if (response.IsSuccessStatusCode)
                {
                    var jsonResponse = await response.Content.ReadAsStringAsync();
                    var result = JsonSerializer.Deserialize<OllamaResponse>(jsonResponse, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    return result?.Response ?? string.Empty;
                }
                
                return $"Error: {response.StatusCode}";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calling Ollama API");
                return $"Fallback Error: {ex.Message}";
            }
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

        private class OllamaResponse
        {
            public string model { get; set; } = string.Empty;
            public string created_at { get; set; } = string.Empty;
            public string Response { get; set; } = string.Empty;
            public bool done { get; set; }
        }
    }
}
