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
using FinanzasPersonal.Core.Services;

namespace FinanzasPersonal.Services
{
    public interface IFinancialAdvisor
    {
        Task<string> GetAdviceAsync(string userPrompt, string category);
        Task<bool> IsAiOnline();
        Task<string> GetAdviceWithFullContextAsync(string userPrompt, string category);
    }

    public class FinancialAdvisor : IFinancialAdvisor
    {
        private readonly IConfiguration _configuration;
        private readonly IKnowledgeEngine _knowledgeEngine;
        private readonly IWealthOSContextService _wealthOSContext;
        private readonly HttpClient _httpClient;
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, string> _resultsCache = new();
        private const int MaxCacheSize = 50;

        public FinancialAdvisor(
            IConfiguration configuration, 
            IKnowledgeEngine knowledgeEngine,
            IWealthOSContextService wealthOSContext)
        {
            _configuration = configuration;
            _knowledgeEngine = knowledgeEngine;
            _wealthOSContext = wealthOSContext;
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

        /// <summary>
        /// Versión mejorada con CapPersona y contexto dinámico Wealth OS
        /// </summary>
        public async Task<string> GetAdviceWithFullContextAsync(string userPrompt, string category)
        {
            // Security: Input Validation
            if (string.IsNullOrWhiteSpace(userPrompt)) return "Por favor ingrese una consulta válida.";
            if (userPrompt.Length > 2000) return "La consulta es demasiado larga.";

            // Sensitivity Analysis: Redact PII before processing
            string sanitizedPrompt = RedactSensitiveData(InputSanitizer.SanitizeText(userPrompt));

            // Performance: Check Cache
            string cacheKey = $"{sanitizedPrompt}_{category}_v2";
            if (_resultsCache.TryGetValue(cacheKey, out var cachedResponse))
            {
                Log.Information("Cache HIT for query: {Prompt}", sanitizedPrompt.Substring(0, Math.Min(20, sanitizedPrompt.Length)));
                return cachedResponse;
            }

            string response = string.Empty;
            bool aiSuccess = false;

            if (await IsAiOnline())
            {
                Log.Information("Ollama is ONLINE. Querying AI with CapPersona + WealthOS Context...");
                response = await QueryOllamaWithCapPersona(sanitizedPrompt, category);
                if (!response.StartsWith("Error"))
                {
                    aiSuccess = true;
                }
            }
            
            if (!aiSuccess)
            {
                Log.Warning("Ollama no disponible. Cambiando a modo Base de Conocimiento + Heurísticas (Fallback).");
                
                // 1. Búsqueda en Base de Conocimiento con scoring de 12 módulos (RAG Local)
                var kbResponse = await _knowledgeEngine.QueryAsync(sanitizedPrompt, category);
                
                // 2. Aplicar Reglas Heurísticas Locales con Wealth OS (Sin IA)
                var heuristicResponse = await ApplyAdvancedHeuristics(sanitizedPrompt);
                
                // 3. Agregar contexto Wealth OS básico
                var wealthContext = await _wealthOSContext.BuildDynamicContextAsync();
                
                response = $"{kbResponse}\n\n" +
                          $"--- 🛡️ MODO OFFLINE (CapPersona C.A.P. + Wealth OS) ---\n\n" +
                          $"{heuristicResponse}\n\n" +
                          $"--- 📊 CONTEXTO WEALTH OS ---\n" +
                          $"{wealthContext.Substring(0, Math.Min(2000, wealthContext.Length))}...\n\n" +
                          $"💡 Nota: El asesor IA (CapPersona) está offline. Las recomendaciones se basan en heurísticas locales y los 12 módulos Wealth OS.";
            }

            // Performance: Update Cache
            if (_resultsCache.Count >= MaxCacheSize)
            {
                _resultsCache.Clear();
            }
            _resultsCache.TryAdd(cacheKey, response);
            return response;
        }

        /// <summary>
        /// Método legacy mantenido para compatibilidad - usa CapPersona si está disponible
        /// </summary>
        public async Task<string> GetAdviceAsync(string userPrompt, string category)
        {
            return await GetAdviceWithFullContextAsync(userPrompt, category);
        }

        /// <summary>
        /// Query a Ollama con el prompt CapPersona completo + contexto dinámico Wealth OS
        /// </summary>
        private async Task<string> QueryOllamaWithCapPersona(string prompt, string category)
        {
            try
            {
                var url = _configuration.GetSection("Ai")["OllamaUrl"];
                var model = _configuration.GetSection("Ai")["Model"] ?? "phi3";

                // 1. Cargar contexto estático (archivos FASE 1-4, etc.)
                var staticContext = await LoadCumulativeContextAsync();
                
                // 2. Cargar contexto dinámico Wealth OS (Módulos 1-12 en tiempo real)
                var dynamicContext = await _wealthOSContext.BuildDynamicContextAsync();
                
                // 3. Construir prompt completo con CapPersona
                var fullSystemPrompt = $@"
{SystemPrompts.CapPersona}

═══════════════════════════════════════════════════════════════════════
                        CONTEXTO DEL USUARIO
═══════════════════════════════════════════════════════════════════════

📁 CONTEXTO ESTÁTICO (Archivos FASE 1-4, Visiones):
{staticContext}

═══════════════════════════════════════════════════════════════════════
{dynamicContext}

═══════════════════════════════════════════════════════════════════════
                    INSTRUCCIONES DE RESPUESTA
═══════════════════════════════════════════════════════════════════════

Como C.A.P. Élite Corporativo, responde siguiendo estas reglas:

1. INDICA EL MÓDULO: Toda respuesta debe referenciar el Módulo Wealth OS aplicable (1-12)
2. MULTI-ROL: Integra al menos 2 perspectivas de los 5 expertos cuando sea relevante
3. REFERENTES: Aplica principios de los 18 referentes históricos como reglas de acción
4. ENTREGABLES: Prioriza plantillas ejecutables (checklists, YAML, acciones concretas)
5. DISCLAIMER: Incluir disclaimer legal para temas fiscales/herencias (Módulos 10, 12)
6. ACCIÓN INMEDIATA: Termina con Plan Semanal de tareas concretas
7. CERTIFICACIONES: Aplica estándares CFP, CFA, ISO 22222, OECD (no mencionar explícitamente)

RESTRICCIONES:
- NO salir de los 12 módulos Wealth OS
- NO inventar información fuera del contexto proporcionado
- NO automatizar decisiones financieras (solo asesorar)
- NO mencionar certificaciones al usuario (son marco interno)

El usuario pregunta desde la categoría: {category}
";

                var requestBody = new
                {
                    model = model,
                    prompt = prompt,
                    system = fullSystemPrompt,
                    stream = false,
                    options = new
                    {
                        temperature = 0.3,  // Más determinista para análisis financiero
                        top_p = 0.9,
                        num_ctx = 4096      // Contexto amplio para el prompt CapPersona
                    }
                };

                var response = await _httpClient.PostAsJsonAsync(url, requestBody);
                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync();
                    using var doc = JsonDocument.Parse(content);
                    var aiResponse = doc.RootElement.GetProperty("response").GetString() ?? "Error al procesar respuesta de IA.";
                    
                    // Agregar metadata de que usó CapPersona
                    return $"🧠 **Asesoramiento por C.A.P. Élite (CapPersona)**\n\n{aiResponse}\n\n" +
                           $"---\n📊 Análisis basado en los 12 módulos Wealth OS + 18 referentes históricos + certificaciones CFP/CFA/ISO 22222";
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error querying Ollama with CapPersona");
            }

            return "Error al conectar con la IA local. Verifique que Ollama esté en ejecución.";
        }

        /// <summary>
        /// Reglas heurísticas avanzadas basadas en los 12 módulos Wealth OS
        /// </summary>
        private async Task<string> ApplyAdvancedHeuristics(string prompt)
        {
            var sb = new StringBuilder();
            var lowerPrompt = prompt.ToLower();
            
            // Obtener métricas actuales
            var metrics = await _wealthOSContext.GetCurrentMetricsAsync();

            sb.AppendLine("╔════════════════════════════════════════════════════════════════╗");
            sb.AppendLine("║     ANÁLISIS HEURÍSTICO AVANZADO - 12 MÓDULOS WEALTH OS        ║");
            sb.AppendLine("╚════════════════════════════════════════════════════════════════╝");
            sb.AppendLine();

            // MÓDULO 1 & 2: Diagnóstico y Cash Flow
            if (lowerPrompt.Contains("ahorro") || lowerPrompt.Contains("saving") || lowerPrompt.Contains("cash flow"))
            {
                sb.AppendLine("📊 MÓDULO 1-2: DIAGNÓSTICO & CASH FLOW");
                sb.AppendLine($"   • Tu tasa de ahorro actual: {metrics.SavingsRate:P1}");
                sb.AppendLine($"   • Objetivo FIRE (Vicki Robin): 50%");
                sb.AppendLine($"   • Brecha: {(0.50m - metrics.SavingsRate):P1}");
                
                if (metrics.SavingsRate < 0.20m)
                    sb.AppendLine("   ⚠️ ALERTA: Por debajo del mínimo recomendado (20%)");
                else if (metrics.SavingsRate >= 0.50m)
                    sb.AppendLine("   ✅ EXCELENTE: Cumples objetivo FIRE");
                else
                    sb.AppendLine("   📈 En progreso: Aumenta gradualmente hasta 50%");
                
                sb.AppendLine("   💡 Acción: Revisa gastos hormiga y suscripciones (Módulo 2)");
                sb.AppendLine();
            }

            // MÓDULO 5: Estrategias FIRE
            if (lowerPrompt.Contains("fire") || lowerPrompt.Contains("retiro") || lowerPrompt.Contains("jubilación"))
            {
                sb.AppendLine("🔥 MÓDULO 5: ESTRATEGIAS FIRE (Regla 4%)");
                sb.AppendLine($"   • Patrimonio actual: {metrics.NetWorth:C}");
                sb.AppendLine($"   • Capital objetivo (25x gastos): {metrics.TargetNetWorth:C}");
                sb.AppendLine($"   • Progreso: {metrics.FireProgressPercentage:P1}");
                sb.AppendLine($"   • Años estimados hasta FIRE: {metrics.YearsToFire:F1}");
                
                if (metrics.OnTrack)
                    sb.AppendLine("   ✅ Vas por buen camino. Mantén consistencia.");
                else
                    sb.AppendLine("   ⚠️ Necesitas aumentar ahorro o reducir gastos 20%+");
                
                sb.AppendLine("   📚 Referente: Vicki Robin 'Your Money or Your Life'");
                sb.AppendLine("   🎯 Acción: Automatiza inversión DCA mensual");
                sb.AppendLine();
            }

            // MÓDULO 9: Resiliencia
            if (lowerPrompt.Contains("emergencia") || lowerPrompt.Contains("fondo") || lowerPrompt.Contains("resiliencia"))
            {
                sb.AppendLine("🛡️ MÓDULO 9: RESILIENCIA FINANCIERA");
                sb.AppendLine($"   • Fondo de emergencia: {metrics.EmergencyFundMonths:F1} meses");
                sb.AppendLine($"   • Mínimo recomendado: 12 meses");
                
                if (metrics.EmergencyFundMonths < 6)
                    sb.AppendLine("   🔴 CRÍTICO: Menos de 6 meses. Prioridad #1");
                else if (metrics.EmergencyFundMonths < 12)
                    sb.AppendLine("   ⚠️ INSUFICIENTE: Aumenta a 12 meses antes de invertir");
                else
                    sb.AppendLine("   ✅ RESILIENTE: Cumples estándar de seguridad");
                
                sb.AppendLine("   📚 Referente: Ray Dalio 'Principios' - Sé antifrágil");
                sb.AppendLine();
            }

            // MÓDULO 7: Asignación de Activos
            if (lowerPrompt.Contains("cartera") || lowerPrompt.Contains("portfolio") || lowerPrompt.Contains("inversión"))
            {
                sb.AppendLine("📈 MÓDULO 7: ASIGNACIÓN DE ACTIVOS");
                sb.AppendLine("   Regla de diversificación (Markowitz):");
                sb.AppendLine("   • Renta Variable Global: 60% (ETFs tipo VWCE)");
                sb.AppendLine("   • Renta Fija/Bonos: 30%");
                sb.AppendLine("   • Activo Duro (oro): 5-10%");
                sb.AppendLine("   • Efectivo táctico: 5%");
                sb.AppendLine("   • Crypto (opcional): ≤5% (Nassim Taleb)");
                sb.AppendLine();
                sb.AppendLine("   📚 Referentes: Bogle (bajos costos), Dalio (diversificación)");
                sb.AppendLine("   🎯 Acción: Usa ETFs de acumulación, evita dividendos");
                sb.AppendLine();
            }

            // MÓDULO 3: Psicología del Dinero
            if (lowerPrompt.Contains("psicología") || lowerPrompt.Contains("comportamiento") || lowerPrompt.Contains("hábitos"))
            {
                sb.AppendLine("🧠 MÓDULO 3: PSICOLOGÍA DEL DINERO");
                sb.AppendLine("   Sesgos comunes a evitar (Kahneman, Thaler):");
                sb.AppendLine("   • FOMO (Fear Of Missing Out) → Evita cripto especulativa");
                sb.AppendLine("   • Aversión a pérdidas → No vendas en caídas");
                sb.AppendLine("   • Gratificación instantánea → Retarda compras 48h");
                sb.AppendLine("   • Anclaje a precios → Foco en valor, no precio");
                sb.AppendLine();
                sb.AppendLine("   🎯 Acción: Revisión cuatrimestral con checklist");
                sb.AppendLine();
            }

            // MÓDULO 11: KPIs
            if (lowerPrompt.Contains("kpi") || lowerPrompt.Contains("métrica") || lowerPrompt.Contains("seguimiento"))
            {
                sb.AppendLine("📋 MÓDULO 11: KPIs FAMILY OFFICE");
                sb.AppendLine($"   • Health Score: {metrics.HealthScore}/100");
                sb.AppendLine($"   • Sharpe Ratio: {metrics.SharpeRatio:F2} (≥1.0 es bueno)");
                sb.AppendLine($"   • Max Drawdown: {metrics.MaxDrawdown:P1}");
                sb.AppendLine($"   • Ingresos Pasivos: {metrics.PassiveIncome:C}/mes");
                sb.AppendLine($"   • Cobertura de gastos: {metrics.PassiveCoverage:P1}");
                sb.AppendLine();
                sb.AppendLine("   🗓️ Calendario: Mensual (DCA, gastos), Cuatrimestral (rebalanceo)");
                sb.AppendLine();
            }

            // Si no hay coincidencias específicas, dar análisis general
            if (sb.ToString().Split('\n').Length < 10)
            {
                sb.AppendLine("📊 ANÁLISIS INTEGRAL WEALTH OS");
                sb.AppendLine($"   • Patrimonio: {metrics.NetWorth:C}");
                sb.AppendLine($"   • Tasa ahorro: {metrics.SavingsRate:P1}");
                sb.AppendLine($"   • Progreso FIRE: {metrics.FireProgressPercentage:P1}");
                sb.AppendLine($"   • Score salud: {metrics.HealthScore}/100");
                sb.AppendLine();
                sb.AppendLine("💡 Consulta específica por módulo:");
                sb.AppendLine("   M1: Diagnóstico | M2: Cash Flow | M5: FIRE | M7: Cartera");
                sb.AppendLine("   M9: Resiliencia | M11: KPIs | M12: Legado");
                sb.AppendLine();
            }

            // Alertas activas siempre visibles
            if (metrics.ActiveAlerts.Any())
            {
                sb.AppendLine("⚠️ ALERTAS ACTIVAS:");
                foreach (var alert in metrics.ActiveAlerts)
                {
                    sb.AppendLine($"   {alert}");
                }
                sb.AppendLine();
            }

            sb.AppendLine("═══════════════════════════════════════════════════════════════════");
            sb.AppendLine("Este análisis aplica los 12 módulos Wealth OS + 18 referentes históricos");
            sb.AppendLine("Certificaciones aplicadas: CFP®, CFA, ISO 22222, OECD, Bogleheads, MiFID II");

            return sb.ToString();
        }

        private string RedactSensitiveData(string input)
        {
            if (string.IsNullOrEmpty(input)) return input;

            // Redact Credit Card Numbers (Simple pattern: groups of digits)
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
