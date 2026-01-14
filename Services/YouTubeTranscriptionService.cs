using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Services
{
    public class YouTubeTranscriptionService
    {
        private readonly HttpClient _httpClient;
        private readonly string _outputFolder;
        private readonly SqliteDataService _dataService;

        public YouTubeTranscriptionService(SqliteDataService dataService)
        {
            _httpClient = new HttpClient();
            _dataService = dataService;
            
            var appData = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "FinanzasPersonal"
            );
            _outputFolder = Path.Combine(appData, "transcriptions");
            Directory.CreateDirectory(_outputFolder);
        }

        // =============================================
        // FETCH TRANSCRIPT FROM YOUTUBE
        // =============================================

        public async Task<TranscriptionResult> FetchTranscriptAsync(string videoUrl)
        {
            try
            {
                // Extract video ID
                var videoId = ExtractVideoId(videoUrl);
                if (string.IsNullOrEmpty(videoId))
                {
                    return new TranscriptionResult
                    {
                        Success = false,
                        Error = "URL de YouTube inválida"
                    };
                }

                // Try to get transcript using youtube-transcript-api
                var transcript = await GetTranscriptViaApiAsync(videoId);
                
                if (string.IsNullOrEmpty(transcript))
                {
                    return new TranscriptionResult
                    {
                        Success = false,
                        Error = "No se pudo obtener la transcripción. El video podría no tener subtítulos."
                    };
                }

                var result = new TranscriptionResult
                {
                    Success = true,
                    VideoId = videoId,
                    Transcript = transcript,
                    Title = $"Video_{videoId}"
                };

                return result;
            }
            catch (Exception ex)
            {
                return new TranscriptionResult
                {
                    Success = false,
                    Error = $"Error: {ex.Message}"
                };
            }
        }

        public string ExtractVideoId(string url)
        {
            // Support multiple YouTube URL formats
            var patterns = new[]
            {
                @"(?:youtube\.com\/watch\?v=|youtu\.be\/)([a-zA-Z0-9_-]{11})",
                @"youtube\.com\/embed\/([a-zA-Z0-9_-]{11})",
                @"youtube\.com\/v\/([a-zA-Z0-9_-]{11})"
            };

            foreach (var pattern in patterns)
            {
                var match = Regex.Match(url, pattern);
                if (match.Success)
                    return match.Groups[1].Value;
            }

            return string.Empty;
        }

        private Task<string> GetTranscriptViaApiAsync(string videoId)
        {
            try
            {
                // Try YouTube Transcript API endpoint (simplified version)
                // In production, you'd use yt-dlp or youtube-transcript-api Python package
                
                var url = $"https://www.youtube.com/watch?v={videoId}";
                
                // In Phase 2, we'll integrate with Python script
                
                var instructions = $@"📹 Video: {videoId}

⚠️ INSTRUCCIONES PARA OBTENER TRANSCRIPCIÓN:

1. Abre el video en YouTube: {url}
2. Haz clic en los 3 puntos (⋮) debajo del video
3. Selecciona 'Mostrar transcripción'
4. Copia todo el texto
5. Pégalo en el campo de texto de esta aplicación
6. Haz clic en 'Process with SynthLearn'

ALTERNATIVA AUTOMÁTICA (Requiere Python):
1. Instala: pip install youtube-transcript-api
2. Ejecuta: youtube-transcript-api {videoId} --format text
3. Copia el resultado aquí

La integración automática completa se implementará en Fase 2.
";
                return Task.FromResult(instructions);
            }
            catch
            {
                return Task.FromResult(string.Empty);
            }
        }

        // =============================================
        // PROCESS WITH SYNTHLEARN (OLLAMA)
        // =============================================

        public async Task<string> ProcessWithSynthLearnAsync(string rawTranscript, string videoTitle)
        {
            if (!await IsOllamaRunningAsync())
            {
                return "⚠️ Ollama no está disponible. Inicia Ollama y vuelve a intentarlo.";
            }

            try
            {
                var prompt = $@"
# TAREA: Procesar transcripción de YouTube para Knowledge Base

## Transcripción Original:
{rawTranscript}

## INSTRUCCIONES:
1. Elimina timestamps, ""filler words"" (um, uh, like), y repeticiones
2. Organiza el contenido en secciones lógicas
3. Extrae los conceptos clave y lecciones principales
4. Identifica el dominio (Finanzas/Inversiones/Negocios)
5. Resume en formato estructurado para IA

## FORMATO DE SALIDA:
```
TÍTULO: {videoTitle}
DOMINIO: [Finanzas/Inversiones/Negocios]

RESUMEN:
[Resumen de 2-3 párrafos]

CONCEPTOS CLAVE:
- Concepto 1: Explicación
- Concepto 2: Explicación
...

LECCIONES PRINCIPALES:
1. Lección 1
2. Lección 2
...

APLICACIÓN PRÁCTICA:
[Cómo aplicar este conocimiento]
```

Procesa ahora:
";

                var response = await CallOllamaAsync(prompt);
                return response;
            }
            catch (Exception ex)
            {
                return $"❌ Error procesando con SynthLearn: {ex.Message}";
            }
        }

        private async Task<bool> IsOllamaRunningAsync()
        {
            try
            {
                using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
                var response = await client.GetAsync("http://localhost:11434");
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        private async Task<string> CallOllamaAsync(string prompt)
        {
            var payload = new
            {
                model = "phi3",
                prompt = prompt,
                stream = false
            };

            var json = JsonSerializer.Serialize(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            using var client = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
            var response = await client.PostAsync("http://localhost:11434/api/generate", content);
            var result = await response.Content.ReadAsStringAsync();

            var doc = JsonDocument.Parse(result);
            return doc.RootElement.GetProperty("response").GetString() ?? "Sin respuesta.";
        }

        // =============================================
        // SAVE TO KNOWLEDGE BASE
        // =============================================

        public async Task<SaveResult> SaveToKnowledgeBaseAsync(string processedContent, string videoId, string domain)
        {
            try
            {
                // Save to file
                var fileName = $"{domain}_{videoId}_{DateTime.Now:yyyyMMdd_HHmmss}.txt";
                var filePath = Path.Combine(_outputFolder, fileName);
                await File.WriteAllTextAsync(filePath, processedContent);

                // Split into chunks for better retrieval
                var chunks = SplitIntoChunks(processedContent, 500);

                foreach (var (chunk, index) in chunks)
                {
                    var entry = new KnowledgeEntry
                    {
                        KbId = $"{videoId}_{index}",
                        Domain = domain,
                        Content = chunk,
                        Source = $"YouTube: {videoId}",
                        CreatedAt = DateTime.Now
                    };

                    await _dataService.AddKnowledgeEntryAsync(entry);
                }

                return new SaveResult
                {
                    Success = true,
                    Message = $"✅ Guardado exitosamente: {chunks.Count} chunks en dominio '{domain}'",
                    FilePath = filePath
                };
            }
            catch (Exception ex)
            {
                return new SaveResult
                {
                    Success = false,
                    Message = $"❌ Error al guardar: {ex.Message}"
                };
            }
        }

        private List<(string chunk, int index)> SplitIntoChunks(string text, int wordsPerChunk)
        {
            var words = text.Split(new[] { ' ', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            var chunks = new List<(string, int)>();

            for (int i = 0; i < words.Length; i += wordsPerChunk)
            {
                var chunk = string.Join(" ", words.Skip(i).Take(wordsPerChunk));
                chunks.Add((chunk, i / wordsPerChunk));
            }

            return chunks;
        }

        private string DetectDomain(string content)
        {
            var contentLower = content.ToLower();

            var finanzasKeywords = new[] { "ahorro", "presupuesto", "deuda", "crédito", "gastos" };
            var inversionesKeywords = new[] { "bolsa", "dividendos", "etf", "acciones", "bonos", "inversión" };
            var negociosKeywords = new[] { "emprendimiento", "marketing", "ventas", "negocio", "empresa" };

            var finanzasScore = finanzasKeywords.Count(k => contentLower.Contains(k));
            var inversionesScore = inversionesKeywords.Count(k => contentLower.Contains(k));
            var negociosScore = negociosKeywords.Count(k => contentLower.Contains(k));

            if (inversionesScore > finanzasScore && inversionesScore > negociosScore)
                return "Inversiones";
            if (negociosScore > finanzasScore && negociosScore > inversionesScore)
                return "Negocios";

            return "Finanzas";
        }
    }
}