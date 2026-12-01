using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Diagnostics;

namespace FinanzasPersonal.Services
{
    /// <summary>
    /// Servicio estático para comunicación con Ollama
    /// Soporta prompts del sistema (CapPersona) y parámetros avanzados
    /// </summary>
    public static class OllamaService
    {
        private const string BaseUrl = "http://localhost:11434";
        private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromMinutes(5) };

        /// <summary>
        /// Genera respuesta con prompt simple (legacy)
        /// </summary>
        public static async Task<string> GenerateAsync(string prompt, string model = "phi3")
        {
            return await GenerateWithSystemPromptAsync(prompt, null, model);
        }

        /// <summary>
        /// Genera respuesta con prompt del sistema (CapPersona, Wealth OS)
        /// </summary>
        public static async Task<string> GenerateWithSystemPromptAsync(
            string prompt, 
            string? systemPrompt = null, 
            string model = "phi3",
            double temperature = 0.3,
            int numCtx = 4096)
        {
            var payload = new
            {
                model,
                prompt,
                system = systemPrompt,
                stream = false,
                options = new
                {
                    temperature,
                    num_ctx = numCtx,
                    top_p = 0.9,
                    top_k = 40
                }
            };

            var json = JsonSerializer.Serialize(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var sw = Stopwatch.StartNew();
            try
            {
                var response = await Client.PostAsync($"{BaseUrl}/api/generate", content);
                sw.Stop();
                
                var result = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return $"⚠️ Error HTTP {response.StatusCode}: {result}";
                }

                using var doc = JsonDocument.Parse(result);
                var aiResponse = doc.RootElement.GetProperty("response").GetString() ?? "Sin respuesta.";
                
                // Agregar metadata si usa system prompt
                if (!string.IsNullOrEmpty(systemPrompt))
                {
                    return $"{aiResponse}\n\n---\n🧠 Generado con CapPersona C.A.P. | Tiempo: {sw.Elapsed.TotalSeconds:F1}s";
                }
                
                return aiResponse;
            }
            catch (TaskCanceledException)
            {
                return "⚠️ Tiempo de espera agotado. El modelo está tardando demasiado.";
            }
            catch (Exception ex)
            {
                return $"⚠️ Error al conectar con Ollama: {ex.Message}. Asegúrate de que Ollama esté ejecutándose ('ollama serve').";
            }
        }

        /// <summary>
        /// Verifica si Ollama está ejecutándose
        /// </summary>
        public static async Task<bool> IsOllamaRunningAsync()
        {
            try
            {
                using var cts = new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(5));
                var response = await Client.GetAsync($"{BaseUrl}/api/tags", cts.Token);
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Obtiene lista de modelos disponibles
        /// </summary>
        public static async Task<string[]> GetAvailableModelsAsync()
        {
            try
            {
                var response = await Client.GetAsync($"{BaseUrl}/api/tags");
                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadAsStringAsync();
                    using var doc = JsonDocument.Parse(result);
                    var models = doc.RootElement.GetProperty("models");
                    var modelList = new System.Collections.Generic.List<string>();
                    
                    foreach (var model in models.EnumerateArray())
                    {
                        var name = model.GetProperty("name").GetString();
                        if (!string.IsNullOrEmpty(name))
                            modelList.Add(name);
                    }
                    
                    return modelList.ToArray();
                }
            }
            catch { }
            
            return new[] { "phi3" }; // Default fallback
        }
    }
}