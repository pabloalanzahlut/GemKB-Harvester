using System;
using System.IO;
using System.Text;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Serilog;
using System.Text.RegularExpressions;
using FinanzasPersonal.Core.Security;
using GemKBHarvester.Core.Prompts;
using OfficeOpenXml;
using System.Diagnostics;

namespace FinanzasPersonal.Services
{
    public interface IFinancialAdvisor
    {
        Task<string> GetAdviceAsync(string userPrompt, string category);
        Task<bool> IsAiOnline();
    }

    public class FinancialAdvisor : IFinancialAdvisor
    {
        private readonly IConfiguration _configuration;
        private readonly IKnowledgeEngine _knowledgeEngine;
        private readonly HttpClient _httpClient;
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, string> _resultsCache = new();
        private const int MaxCacheSize = 50;

        public FinancialAdvisor(IConfiguration configuration, IKnowledgeEngine knowledgeEngine)
        {
            _configuration = configuration;
            _knowledgeEngine = knowledgeEngine;
            _httpClient = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
        }

        public async Task<bool> IsAiOnline()
        {
            try
            {
                var ollamaUrl = _configuration.GetSection("Ai")["OllamaUrl"];
                if (string.IsNullOrEmpty(ollamaUrl)) return false;
                // Ping basic endpoint
                var response = await _httpClient.GetAsync(ollamaUrl.Replace("/generate", "/tags"));
                return response.IsSuccessStatusCode;
            }
            catch
            {
                // Auto-start logic fallback for Advisor
                var ollamaPath = _configuration["Ai:OllamaPath"];
                if (!string.IsNullOrEmpty(ollamaPath) && File.Exists(ollamaPath))
                {
                    try
                    {
                        Log.Information("Advisor: Ollama offline. Auto-starting...");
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
                        
                        // Wait loop
                        for (int i = 0; i < 3; i++)
                        {
                            await Task.Delay(1500);
                            try { if ((await _httpClient.GetAsync(_configuration["Ai:OllamaUrl"]!.Replace("/generate", "/tags"))).IsSuccessStatusCode) return true; } catch { }
                        }
                    }
                    catch (Exception ex) { Log.Error(ex, "Advisor: Failed to auto-start Ollama"); }
                }
                return false;
            }
        }

        public async Task<string> GetAdviceAsync(string userPrompt, string category)
        {
            // Security: Input Validation
            if (string.IsNullOrWhiteSpace(userPrompt)) return "Por favor ingrese una consulta válida.";
            if (userPrompt.Length > 2000) return "La consulta es demasiado larga.";

            // Sensitivity Analysis: Redact PII before processing
            string sanitizedPrompt = RedactSensitiveData(InputSanitizer.SanitizeText(userPrompt));

            // Performance: Check Cache
            if (_resultsCache.TryGetValue(sanitizedPrompt, out var cachedResponse))
            {
                Log.Information("Cache HIT for query: {Prompt}", sanitizedPrompt.Substring(0, Math.Min(20, sanitizedPrompt.Length)));
                return cachedResponse;
            }

            string response = string.Empty;
            bool aiSuccess = false;

            if (await IsAiOnline())
            {
                Log.Information("Ollama is ONLINE. Querying AI...");
                response = await QueryOllama(sanitizedPrompt);
                if (!response.StartsWith("Error"))
                {
                    aiSuccess = true;
                }
            }
            
            if (!aiSuccess)
            {
                Log.Warning("Ollama no disponible. Cambiando a modo Base de Conocimiento (Fallback).");
                
                // 1. Búsqueda en Base de Conocimiento (RAG Local)
                var kbResponse = await _knowledgeEngine.QueryAsync(sanitizedPrompt, category);
                
                // 2. Aplicar Reglas Heurísticas Locales (Sin IA)
                var heuristicResponse = ApplyLocalHeuristics(sanitizedPrompt);
                
                response = $"{kbResponse}\n\n--- 🛡️ MODO OFFLINE (REGLAS LOCALES) ---\n{heuristicResponse}";
            }

            // Performance: Update Cache (Simple LRU-like management)
            if (_resultsCache.Count >= MaxCacheSize)
            {
                // Clear cache if it gets too big (simplest "replacement policy")
                _resultsCache.Clear();
            }
            _resultsCache.TryAdd(sanitizedPrompt, response);
            return response;
        }

        private string ApplyLocalHeuristics(string prompt)
        {
            var sb = new StringBuilder();
            var lowerPrompt = prompt.ToLower();

            // Regla 1: Tasa de Ahorro
            var minSavings = _configuration.GetValue<decimal>("Financial:MinSavingsRatePercent", 10);
            if (lowerPrompt.Contains("ahorro") || lowerPrompt.Contains("saving"))
            {
                sb.AppendLine($"✅ Regla de Ahorro: Tu objetivo mínimo configurado es {minSavings}%.");
                sb.AppendLine("   - Si estás por debajo, revisa gastos hormiga y suscripciones.");
                sb.AppendLine("   - Si estás por encima, considera aumentar tu inversión en ETFs/Indexados.");
            }

            // Regla 2: Deuda
            var maxDebt = _configuration.GetValue<decimal>("Financial:CriticalDebtThresholdPercent", 50);
            if (lowerPrompt.Contains("deuda") || lowerPrompt.Contains("préstamo"))
            {
                sb.AppendLine($"⚠️ Regla de Deuda: No permitas que tu deuda supere el {maxDebt}% de tus ingresos anuales.");
                sb.AppendLine("   - Prioriza pagar deudas con interés > 5% antes de invertir.");
            }

            if (sb.Length == 0) sb.AppendLine("El sistema está operando con reglas de seguridad básicas. Prioriza la protección del capital.");
            
            return sb.ToString();
        }

        private async Task<string> QueryOllama(string prompt)
        {
            try
            {
                var url = _configuration.GetSection("Ai")["OllamaUrl"];
                var model = _configuration.GetSection("Ai")["Model"] ?? "phi3";

                var contextData = await LoadCumulativeContextAsync();
                var fullSystemPrompt = $"{SystemPrompts.LocalAdvisor}\n\n=== DATOS ACUMULATIVOS CARGADOS ===\n{contextData}";

                var requestBody = new
                {
                    model = model,
                    prompt = prompt,
                    system = fullSystemPrompt,
                    stream = false
                };

                var response = await _httpClient.PostAsJsonAsync(url, requestBody);
                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync();
                    using var doc = JsonDocument.Parse(content);
                    return doc.RootElement.GetProperty("response").GetString() ?? "Error al procesar respuesta de IA.";
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error querying Ollama");
            }

            return "Error al conectar con la IA local. Verifique que Ollama esté en ejecución.";
        }

        private string RedactSensitiveData(string input)
        {
            if (string.IsNullOrEmpty(input)) return input;

            // Redact Credit Card Numbers (Simple pattern: groups of digits)
            // Matches sequences like: 1234-5678-9012-3456 or 1234 5678 9012 3456
            string ccPattern = @"\b(?:\d{4}[ -]?){3}\d{4}\b";
            input = Regex.Replace(input, ccPattern, "[TARJETA_OCULTA]");

            // Redact Emails
            string emailPattern = @"[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}";
            input = Regex.Replace(input, emailPattern, "[EMAIL_OCULTO]");

            return input;
        }

        private async Task<string> LoadCumulativeContextAsync()
        {
            var sb = new StringBuilder();
            var relativePath = _configuration["Financial:ContextPath"] ?? "context";
            var contextPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, relativePath);

            if (!Directory.Exists(contextPath)) return string.Empty;

            var filesToLoad = new[]
            {
                "FASE 1 ANALISIS.xlsx", "FASE 2 ANALISIS.xlsx",
                "FASE 3 ANALISIS.xlsx", "FASE 4 ANALISIS.xlsx",
                "finanzas_context.json", "negocios_context.json",
                "VISION FASES GEMINI.txt", "VISION FASES COPILOT.txt", "VISION FASES DEEPSEEK.txt"
            };

            foreach (var fileName in filesToLoad)
            {
                var filePath = Path.Combine(contextPath, fileName);
                if (File.Exists(filePath))
                {
                    sb.AppendLine($"\n--- INICIO ARCHIVO: {fileName} ---");
                    try
                    {
                        if (fileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
                        {
                            sb.AppendLine(ReadExcelContent(filePath));
                        }
                        else if (fileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                        {
                            sb.AppendLine($"[DATOS ESTRUCTURADOS ({fileName})]:\n" + await File.ReadAllTextAsync(filePath));
                        }
                        else
                        {
                            sb.AppendLine(await File.ReadAllTextAsync(filePath));
                        }
                    }
                    catch (Exception ex)
                    {
                        sb.AppendLine($"[Error leyendo archivo: {ex.Message}]");
                    }
                    sb.AppendLine($"--- FIN ARCHIVO: {fileName} ---");
                }
                else
                {
                    Log.Warning("Context file missing during load: {FileName}", fileName);
                }
            }
            return sb.ToString();
        }

        private string ReadExcelContent(string filePath)
        {
            using var package = new ExcelPackage(new FileInfo(filePath));
            var sb = new StringBuilder();
            foreach (var sheet in package.Workbook.Worksheets)
            {
                if (sheet.Dimension == null) continue;
                sb.AppendLine($"[Hoja: {sheet.Name}]");
                
                int rows = sheet.Dimension.Rows;
                int cols = sheet.Dimension.Columns;
                
                // Leer contenido limitado para no saturar el contexto
                for (int r = 1; r <= Math.Min(rows, 200); r++)
                {
                    for (int c = 1; c <= Math.Min(cols, 20); c++)
                    {
                        sb.Append(sheet.Cells[r, c].Text + "\t");
                    }
                    sb.AppendLine();
                }
            }
            return sb.ToString();
        }
    }
}
