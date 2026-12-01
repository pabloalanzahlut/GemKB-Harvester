using KdpMasterSuite.Core.Interfaces;
using KdpMasterSuite.Core.Models.Transcriptions;
using KdpMasterSuite.Core.Utilities;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace KdpMasterSuite.Services.Transcriptions
{
    /// <summary>
    /// Servicio de generación de módulos con IA (PRO mode) y fallback a DEMO
    /// - Sin API key → datos sintéticos (LiteModuleGenerator)
    /// - Con API key → endpoint configurable (Gemini/OpenAI)
    /// - Timeout 30s + CancellationToken
    /// - Fallback automático si falla PRO → DEMO
    /// - Circuit Breaker: 5 fallos → pausa 5 minutos
    /// </summary>
    public sealed class AiModuleGenerationService : IModuleGenerationService
    {
        private readonly LiteModuleGenerator _liteGenerator;
        private readonly CircuitBreaker _circuitBreaker;
        private readonly ILogger<AiModuleGenerationService> _logger;
        private readonly HttpClient _httpClient;
        private readonly string? _apiKey;
        private readonly string? _apiEndpoint;
        private readonly string? _aiProvider;

        public AiModuleGenerationService(
            LiteModuleGenerator liteGenerator,
            CircuitBreaker circuitBreaker,
            ILogger<AiModuleGenerationService> logger,
            string? apiKey = null,
            string? apiEndpoint = null,
            string? aiProvider = "gemini")
        {
            _liteGenerator = liteGenerator ?? throw new ArgumentNullException(nameof(liteGenerator));
            _circuitBreaker = circuitBreaker ?? throw new ArgumentNullException(nameof(circuitBreaker));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _apiKey = apiKey;
            _apiEndpoint = apiEndpoint;
            _aiProvider = aiProvider?.ToLowerInvariant() ?? "gemini";

            // Configurar HttpClient con timeout
            _httpClient = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(30)
            };
            
            // Suscribirse a eventos del circuit breaker para logging
            _circuitBreaker.StateChanged += (s, e) =>
            {
                _logger.LogInformation("Circuit Breaker cambió de {OldState} a {NewState}", 
                    e.OldState, e.NewState);
            };
        }

        /// <summary>
        /// Genera módulos usando IA si está disponible, o fallback a DEMO
        /// </summary>
        public async Task<ModuleGenerationResult> GenerateModulesAsync(
            string cleanedText,
            ModuleGenerationConfig config,
            CancellationToken cancellationToken = default)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            
            try
            {
                // Verificar si debemos usar modo PRO
                if (ShouldUseProMode(config))
                {
                    _logger.LogInformation("Intentando generación con IA ({Provider})", _aiProvider);
                    
                    try
                    {
                        // Usar circuit breaker para proteger la llamada a IA
                        var aiResult = await _circuitBreaker.ExecuteAsync(
                            async () => await GenerateWithAiAsync(cleanedText, config, cancellationToken),
                            cancellationToken);
                        
                        sw.Stop();
                        
                        if (aiResult.Modules.Count > 0)
                        {
                            _logger.LogInformation("Generación IA exitosa: {Count} módulos", aiResult.Modules.Count);
                            return aiResult with { 
                                ProcessingTime = sw.Elapsed,
                                GenerationMode = "PRO"
                            };
                        }
                    }
                    catch (CircuitBreakerOpenException)
                    {
                        _logger.LogWarning("Circuit Breaker está ABIERTO, usando fallback DEMO inmediatamente");
                        // Continuar a fallback sin reintentar
                    }
                    catch (OperationCanceledException)
                    {
                        _logger.LogWarning("Timeout en llamada IA después de 30s");
                        throw; // Re-lanzar para manejo externo
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Fallo en generación IA, activando fallback a DEMO");
                        // Continuar a fallback
                    }
                }

                // Fallback a modo DEMO (LiteModuleGenerator)
                _logger.LogInformation("Usando modo DEMO (sin IA)");
                
                var demoModules = await _liteGenerator.GenerateModulesAsync(
                    cleanedText, 
                    config, 
                    cancellationToken);
                
                sw.Stop();
                
                return new ModuleGenerationResult
                {
                    Modules = demoModules,
                    UsedAi = false,
                    ProcessingTime = sw.Elapsed,
                    GenerationMode = config.EnableAi && !string.IsNullOrEmpty(_apiKey) ? "DEMO_FALLBACK" : "DEMO"
                };
            }
            catch (Exception ex)
            {
                sw.Stop();
                _logger.LogError(ex, "Error en generación de módulos");
                
                // Último fallback: crear módulo único simple
                var fallbackModules = new List<ModuleMetadata>
                {
                    ModuleMetadata.CreateFallback(0, cleanedText, config.Language)
                };
                
                return ModuleGenerationResult.CreateError(
                    $"Error: {ex.Message}. Se creó módulo fallback.", 
                    "DEMO") 
                    with { 
                        Modules = fallbackModules,
                        ProcessingTime = sw.Elapsed
                    };
            }
        }

        /// <summary>
        /// Determina si debe usar modo PRO basado en configuración
        /// </summary>
        private bool ShouldUseProMode(ModuleGenerationConfig config)
        {
            if (!config.EnableAi)
                return false;
                
            if (string.IsNullOrEmpty(_apiKey))
            {
                _logger.LogDebug("Modo PRO desactivado: sin API key");
                return false;
            }
            
            if (string.IsNullOrEmpty(_apiEndpoint))
            {
                _logger.LogDebug("Modo PRO desactivado: sin endpoint configurado");
                return false;
            }
            
            return true;
        }

        /// <summary>
        /// Genera módulos usando API de IA
        /// </summary>
        private async Task<ModuleGenerationResult> GenerateWithAiAsync(
            string cleanedText,
            ModuleGenerationConfig config,
            CancellationToken cancellationToken)
        {
            var prompt = BuildPrompt(cleanedText, config);
            
            try
            {
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                cts.CancelAfter(TimeSpan.FromSeconds(30)); // Timeout de 30s
                
                string response;
                
                if (_aiProvider == "gemini")
                {
                    response = await CallGeminiApiAsync(prompt, cts.Token);
                }
                else if (_aiProvider == "openai")
                {
                    response = await CallOpenAiApiAsync(prompt, cts.Token);
                }
                else
                {
                    throw new NotSupportedException($"Proveedor IA no soportado: {_aiProvider}");
                }
                
                var modules = ParseAiResponse(response, config);
                
                return new ModuleGenerationResult
                {
                    Modules = modules,
                    UsedAi = true,
                    GenerationMode = "PRO"
                };
            }
            catch (TaskCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw new OperationCanceledException("La operación fue cancelada por el usuario");
            }
            catch (TaskCanceledException)
            {
                throw new TimeoutException("Timeout de 30s excedido al llamar a la API de IA");
            }
        }

        /// <summary>
        /// Construye el prompt para la IA
        /// </summary>
        private string BuildPrompt(string cleanedText, ModuleGenerationConfig config)
        {
            var maxTokens = config.MaxModules * 500; // Estimación
            var truncatedText = cleanedText[..Math.Min(cleanedText.Length, 8000)];

            return string.Format(@"
Actúa como un experto en pedagogía y diseño instruccional.

TAREA: Analiza la siguiente transcripción de video y divídela en módulos educativos coherentes.

CONTENIDO:
{0}

REQUISITOS:
- Genera entre 1 y {1} módulos
- Cada módulo debe tener: título descriptivo, objetivos claros, 2-5 keywords
- Respetar límites naturales (no partir oraciones)
- Idioma: {2}

FORMATO DE RESPUESTA (JSON):
{{
  ""modules"": [
    {{
      ""moduleIndex"": 0,
      ""title"": ""Título descriptivo"",
      ""objectives"": [""Objetivo 1"", ""Objetivo 2""],
      ""keywords"": [""keyword1"", ""keyword2"", ""keyword3""],
      ""startChar"": 0,
      ""endChar"": 500
    }}
  ]
}}

Responde SOLO con el JSON, sin texto adicional.
", truncatedText, config.MaxModules, config.Language);
        }

        /// <summary>
        /// Llama a Gemini API
        /// </summary>
        private async Task<string> CallGeminiApiAsync(string prompt, CancellationToken cancellationToken)
        {
            // Gemini API v1beta
            var url = $"{_apiEndpoint}?key={_apiKey}";
            
            var requestBody = new
            {
                contents = new[]
                {
                    new
                    {
                        parts = new[]
                        {
                            new { text = prompt }
                        }
                    }
                },
                generationConfig = new
                {
                    temperature = 0.3,
                    maxOutputTokens = 2048,
                    topP = 0.8,
                    topK = 40
                }
            };
            
            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            
            _httpClient.DefaultRequestHeaders.Clear();
            
            var response = await _httpClient.PostAsync(url, content, cancellationToken);
            response.EnsureSuccessStatusCode();
            
            var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
            
            // Parsear respuesta de Gemini
            using var doc = JsonDocument.Parse(responseJson);
            var candidates = doc.RootElement.GetProperty("candidates");
            var firstCandidate = candidates[0];
            var text = firstCandidate.GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString();
            
            return text ?? throw new InvalidOperationException("Respuesta vacía de Gemini");
        }

        /// <summary>
        /// Llama a OpenAI API
        /// </summary>
        private async Task<string> CallOpenAiApiAsync(string prompt, CancellationToken cancellationToken)
        {
            _httpClient.DefaultRequestHeaders.Authorization = 
                new AuthenticationHeaderValue("Bearer", _apiKey);
            
            var requestBody = new
            {
                model = "gpt-3.5-turbo",
                messages = new[]
                {
                    new { role = "system", content = "Eres un experto en diseño instruccional." },
                    new { role = "user", content = prompt }
                },
                temperature = 0.3,
                max_tokens = 2048
            };
            
            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            
            var response = await _httpClient.PostAsync(_apiEndpoint!, content, cancellationToken);
            response.EnsureSuccessStatusCode();
            
            var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
            
            // Parsear respuesta de OpenAI
            using var doc = JsonDocument.Parse(responseJson);
            var choices = doc.RootElement.GetProperty("choices");
            var message = choices[0].GetProperty("message").GetProperty("content").GetString();
            
            return message ?? throw new InvalidOperationException("Respuesta vacía de OpenAI");
        }

        /// <summary>
        /// Parsea la respuesta de la IA a objetos ModuleMetadata
        /// </summary>
        private List<ModuleMetadata> ParseAiResponse(string response, ModuleGenerationConfig config)
        {
            try
            {
                // Limpiar respuesta (eliminar markdown code blocks si existen)
                var cleaned = response.Trim();
                if (cleaned.StartsWith("```json"))
                    cleaned = cleaned[7..];
                if (cleaned.StartsWith("```"))
                    cleaned = cleaned[3..];
                if (cleaned.EndsWith("```"))
                    cleaned = cleaned[..^3];
                cleaned = cleaned.Trim();
                
                using var doc = JsonDocument.Parse(cleaned);
                var modules = new List<ModuleMetadata>();
                
                if (doc.RootElement.TryGetProperty("modules", out var modulesElement))
                {
                    foreach (var moduleElement in modulesElement.EnumerateArray())
                    {
                        var module = new ModuleMetadata
                        {
                            ModuleIndex = moduleElement.GetProperty("moduleIndex").GetInt32(),
                            Title = moduleElement.GetProperty("title").GetString() ?? $"Módulo {modules.Count + 1}",
                            Language = config.Language,
                            GenerationMode = "PRO",
                            QualityScore = 0.92, // Alta calidad por IA
                            Prerequisites = modules.Count > 0 ? new List<string> { $"Módulo {modules.Count}" } : new List<string>()
                        };
                        
                        // Extraer objetivos
                        if (moduleElement.TryGetProperty("objectives", out var objectivesElement))
                        {
                            module = module with
                            {
                                Objectives = objectivesElement.EnumerateArray()
                                    .Select(o => o.GetString() ?? "")
                                    .Where(s => !string.IsNullOrEmpty(s))
                                    .ToList()
                            };
                        }
                        
                        // Extraer keywords
                        if (moduleElement.TryGetProperty("keywords", out var keywordsElement))
                        {
                            module = module with
                            {
                                Keywords = keywordsElement.EnumerateArray()
                                    .Select(k => k.GetString() ?? "")
                                    .Where(s => !string.IsNullOrEmpty(s))
                                    .Take(5) // Máximo 5 keywords
                                    .ToList()
                            };
                        }
                        
                        modules.Add(module);
                    }
                }
                
                return modules;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error parseando respuesta de IA: {Response}", response[..Math.Min(200, response.Length)]);
                throw new InvalidOperationException("No se pudo parsear la respuesta de la IA", ex);
            }
        }

        public void Dispose()
        {
            _httpClient?.Dispose();
        }
    }
}
