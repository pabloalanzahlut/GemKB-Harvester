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
    /// <summary>
    /// Servicio de transcripción de YouTube que automatiza la obtención y procesamiento
    /// de transcripciones de videos de YouTube para construir la base de conocimiento.
    /// </summary>
    /// <remarks>
    /// Utiliza YouTubeAutoFetchService para obtener las transcripciones reales y 
    /// proporciona funcionalidades adicionales de procesamiento y almacenamiento.
    /// </remarks>
    public class YouTubeTranscriptionService
    {
        /// <summary>
        /// Obtiene la carpeta donde se guardan las transcripciones procesadas.
        /// </summary>
        public string OutputFolder => _outputFolder;

        private readonly HttpClient _httpClient;
        private readonly string _outputFolder;
        private readonly SqliteDataService _dataService;
        private readonly YouTubeAutoFetchService _autoFetchService;

        /// <summary>
        /// Inicializa una nueva instancia del servicio de transcripción.
        /// </summary>
        /// <param name="dataService">Instancia del servicio de datos SQLite.</param>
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
            _autoFetchService = new YouTubeAutoFetchService();
        }

        // =============================================
        // FETCH TRANSCRIPT FROM YOUTUBE
        // =============================================

        public async Task<TranscriptionResult> FetchTranscriptAsync(string videoUrl)
        {
            try
            {
                // Extract video ID
                // Use AutoFetchService to get transcript
                var fetchResult = await _autoFetchService.FetchTranscriptAsync(videoUrl);

                if (fetchResult.Success)
                {
                    return new TranscriptionResult
                    {
                        Success = true,
                        VideoId = fetchResult.VideoId,
                        Transcript = fetchResult.Transcript,
                        Title = fetchResult.Title
                    };
                }
                else
                {
                    var errorMsg = fetchResult.Error;
                    if (fetchResult.RequiresInstallation) errorMsg += "\n\n" + fetchResult.InstallInstructions;

                    return new TranscriptionResult
                    {
                        Success = false,
                        Error = errorMsg
                    };
                }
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