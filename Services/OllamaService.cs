using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace FinanzasPersonal.Services
{
    public static class OllamaService
    {
        private const string BaseUrl = "http://localhost:11434";
        private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromMinutes(5) };

        public static async Task<string> GenerateAsync(string prompt, string model = "phi3")
        {
            var payload = new
            {
                model,
                prompt,
                stream = false
            };

            var json = JsonSerializer.Serialize(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            try
            {
                var response = await Client.PostAsync($"{BaseUrl}/api/generate", content);
                var result = await response.Content.ReadAsStringAsync();

                using var doc = JsonDocument.Parse(result);
                return doc.RootElement.GetProperty("response").GetString() ?? "Sin respuesta.";
            }
            catch (Exception ex)
            {
                return $"⚠️ Error al conectar con Ollama: {ex.Message}. Asegúrate de que Ollama esté ejecutándose ('ollama serve').";
            }
        }
    }
}