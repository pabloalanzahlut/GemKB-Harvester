using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using FinanzasPersonal.Models;
using Serilog;
using System.Text.RegularExpressions;

namespace FinanzasPersonal.Services
{
    /// <summary>
    /// Motor de conocimiento local con scoring avanzado basado en los 12 módulos Wealth OS
    /// Implementa RAG (Retrieval-Augmented Generation) local con relevancia semántica
    /// </summary>
    public interface IKnowledgeEngine
    {
        Task<string> QueryAsync(string query, string category);
        Task ReloadBasesAsync();
        Task<IEnumerable<KnowledgeResult>> QueryWithScoringAsync(string query, string category, int topN = 5);
        Task<string> QueryByModuleAsync(string query, int moduleNumber);
    }

    /// <summary>
    /// Resultado de búsqueda con puntuación y metadata del módulo
    /// </summary>
    public class KnowledgeResult
    {
        public LocalKnowledgeEntry Entry { get; set; } = new();
        public double Score { get; set; }
        public List<string> MatchedKeywords { get; set; } = new();
        public List<int> RelevantModules { get; set; } = new();
        public string RelevanceLevel { get; set; } = "Baja";
    }

    public class KnowledgeEngine : IKnowledgeEngine
    {
        private readonly IConfiguration _configuration;
        private readonly Dictionary<string, List<LocalKnowledgeEntry>> _knowledgeBases;
        private readonly string _basePath;
        
        // Diccionario de palabras clave por módulo Wealth OS para scoring semántico
        private readonly Dictionary<int, string[]> _moduleKeywords = new()
        {
            [1] = new[] { "diagnóstico", "patrimonio", "activos", "pasivos", "deuda", "net worth", "ingresos", "gastos", "ratio" },
            [2] = new[] { "cash flow", "ahorro", "saving", "presupuesto", "budget", "automatización", "zero-based", "gastos hormiga" },
            [3] = new[] { "riesgo", "risk", "psicología", "comportamiento", "tolerancia", "sesgos", "fomo", "conducta" },
            [4] = new[] { "hábitos", "5 am", "disciplina", "celular", "morning routine", "manifestación", "productividad", "focus" },
            [5] = new[] { "inversión", "dca", "dollar cost average", "mvp", "margen seguridad", "interés compuesto", "compound" },
            [6] = new[] { "fire", "etfs", "inmuebles", "dropshipping", "kdp", "saas", "ingresos pasivos", "vehículos", "business" },
            [7] = new[] { "asignación", "diversificación", "portfolio", "cartera", "asset allocation", "renta variable", "bonos", "oro" },
            [8] = new[] { "rebalanceo", "monitoreo", "rebalancing", "revisión", "checklist", "desviación", "±5%" },
            [9] = new[] { "resiliencia", "stress test", "emergencia", "fondo emergencia", "12 meses", "antifrágil", "monte carlo" },
            [10] = new[] { "legal", "fiscal", "tax", "impuestos", "mifid", "gdpr", "jurisdicción", "compliance", "herencia" },
            [11] = new[] { "kpi", "métricas", "sharpe", "drawdown", "family office", "reporte", "seguimiento", "indicadores" },
            [12] = new[] { "legado", "holding", "estructura", "protección", "blindaje", "herencia", "seguros", "sucesión" }
        };

        // Pesos de importancia por módulo para scoring
        private readonly Dictionary<int, double> _moduleWeights = new()
        {
            [1] = 1.0,  // Diagnóstico - Base fundamental
            [2] = 1.0,  // Cash Flow - Crítico para FIRE
            [3] = 0.8,  // Psicología - Conducta
            [4] = 0.7,  // Hábitos - Disciplina
            [5] = 1.0,  // Inversión - Core FIRE
            [6] = 0.9,  // Vehículos - Ejecución
            [7] = 0.9,  // Asignación - Diversificación
            [8] = 0.7,  // Rebalanceo - Mantenimiento
            [9] = 0.9,  // Resiliencia - Protección
            [10] = 0.6, // Legal - Cumplimiento
            [11] = 0.8, // KPIs - Seguimiento
            [12] = 0.6  // Legado - Largo plazo
        };

        public KnowledgeEngine(IConfiguration configuration)
        {
            _configuration = configuration;
            _knowledgeBases = new Dictionary<string, List<LocalKnowledgeEntry>>();
            _basePath = AppDomain.CurrentDomain.BaseDirectory;
            
            InitializeBases();
        }

        private void InitializeBases()
        {
            var kbSettings = _configuration.GetSection("Paths:KnowledgeBases");
            foreach (var child in kbSettings.GetChildren())
            {
                _knowledgeBases[child.Key] = new List<LocalKnowledgeEntry>();
            }
        }

        public async Task ReloadBasesAsync()
        {
            var kbSettings = _configuration.GetSection("Paths:KnowledgeBases");
            int totalEntries = 0;

            foreach (var child in kbSettings.GetChildren())
            {
                string? relativePath = child.Value;
                if (string.IsNullOrEmpty(relativePath)) continue;
                string fullPath = Path.Combine(_basePath, relativePath);

                if (Directory.Exists(fullPath))
                {
                    var files = Directory.GetFiles(fullPath, "*.json");
                    var entries = new List<LocalKnowledgeEntry>();

                    foreach (var file in files)
                    {
                        try
                        {
                            string content = await File.ReadAllTextAsync(file);
                            var data = JsonSerializer.Deserialize<List<LocalKnowledgeEntry>>(content);
                            if (data != null) 
                            {
                                entries.AddRange(data);
                                // Asignar módulos a entradas si no tienen tags
                                foreach (var entry in data.Where(e => string.IsNullOrEmpty(e.Tags)))
                                {
                                    var detectedModules = DetectModules(entry.Content);
                                    entry.Tags = string.Join(", ", detectedModules.Select(m => $"M{m}"));
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            Log.Error(ex, $"Error loading KB file: {file}");
                        }
                    }
                    _knowledgeBases[child.Key] = entries;
                    totalEntries += entries.Count;
                    Log.Information($"Loaded {entries.Count} entries for KB category: {child.Key}");
                }
            }

            Log.Information($"Total Knowledge Base entries loaded: {totalEntries}");
        }

        /// <summary>
        /// Query básica mantenida para compatibilidad
        /// </summary>
        public async Task<string> QueryAsync(string query, string category)
        {
            var results = await QueryWithScoringAsync(query, category, 3);
            
            if (!results.Any())
            {
                return "🔍 No encontré información específica en la base de conocimiento local para esta consulta.\n\n" +
                       "💡 Sugerencia: Intenta usar términos relacionados con los 12 módulos Wealth OS:\n" +
                       "   • M1: Diagnóstico | M2: Cash Flow | M5: FIRE | M7: Cartera\n" +
                       "   • M9: Resiliencia | M11: KPIs | M3: Psicología";
            }

            var sb = new StringBuilder();
            sb.AppendLine("📚 BASE DE CONOCIMIENTO LOCAL (Scoring Avanzado Wealth OS)");
            sb.AppendLine();

            foreach (var result in results)
            {
                var modulesStr = result.RelevantModules.Any() 
                    ? string.Join(", ", result.RelevantModules.Select(m => $"M{m}"))
                    : "General";

                sb.AppendLine($"┌─ Relevancia: {result.RelevanceLevel} (Score: {result.Score:F1}) [{modulesStr}]");
                sb.AppendLine($"│ {result.Entry.Content.Trim()}");
                
                if (result.MatchedKeywords.Any())
                {
                    sb.AppendLine($"│ 🔑 Keywords: {string.Join(", ", result.MatchedKeywords.Take(5))}");
                }
                
                sb.AppendLine("└");
                sb.AppendLine();
            }

            sb.AppendLine($"📊 Total resultados: {results.Count()} | Categoría: {category}");
            return sb.ToString();
        }

        /// <summary>
        /// Query avanzada con scoring basado en los 12 módulos Wealth OS
        /// </summary>
        public async Task<IEnumerable<KnowledgeResult>> QueryWithScoringAsync(string query, string category, int topN = 5)
        {
            if (!_knowledgeBases.ContainsKey(category) || !_knowledgeBases[category].Any())
            {
                await ReloadBasesAsync();
            }

            if (!_knowledgeBases.ContainsKey(category) || !_knowledgeBases[category].Any())
            {
                return Enumerable.Empty<KnowledgeResult>();
            }

            var queryLower = query.ToLower();
            var queryKeywords = queryLower.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            
            // Detectar módulos relevantes en la consulta
            var relevantModules = DetectModules(query);

            var results = new List<KnowledgeResult>();

            foreach (var entry in _knowledgeBases[category])
            {
                var contentLower = entry.Content.ToLower();
                
                // Parsear tags string a lista de módulos
                var entryModules = ParseTagsToModules(entry.Tags);
                
                // 1. Scoring por coincidencia de keywords básicas
                var matchedKeywords = new List<string>();
                double keywordScore = 0;
                
                foreach (var keyword in queryKeywords)
                {
                    if (contentLower.Contains(keyword))
                    {
                        matchedKeywords.Add(keyword);
                        keywordScore += 1.0;
                        
                        // Bonus si aparece en título
                        if (!string.IsNullOrEmpty(entry.Title) && entry.Title.ToLower().Contains(keyword))
                            keywordScore += 2.0;
                    }
                }

                // 2. Scoring por relevancia de módulos (pesos aplicados)
                double moduleScore = 0;
                var matchedModules = new List<int>();
                
                foreach (var module in relevantModules)
                {
                    if (entryModules.Contains(module))
                    {
                        moduleScore += _moduleWeights[module] * 3.0; // Bonus por coincidencia de módulo
                        matchedModules.Add(module);
                    }
                }

                // 3. Scoring por cercanía semántica (palabras relacionadas del mismo módulo)
                double semanticScore = 0;
                foreach (var module in relevantModules)
                {
                    var moduleWords = _moduleKeywords[module];
                    foreach (var word in moduleWords)
                    {
                        if (contentLower.Contains(word) && !matchedKeywords.Contains(word))
                        {
                            semanticScore += 0.5 * _moduleWeights[module];
                        }
                    }
                }

                // 4. Bonus por calidad de entrada
                double qualityBonus = 0;
                if (!string.IsNullOrEmpty(entry.Title)) qualityBonus += 0.5;
                if (!string.IsNullOrEmpty(entry.Tags)) qualityBonus += 0.5;
                if (entry.Content.Length > 100) qualityBonus += 0.5; // Contenido sustancial

                // Calcular score total
                var totalScore = keywordScore + moduleScore + semanticScore + qualityBonus;

                if (totalScore > 0)
                {
                    results.Add(new KnowledgeResult
                    {
                        Entry = entry,
                        Score = totalScore,
                        MatchedKeywords = matchedKeywords,
                        RelevantModules = matchedModules.Any() ? matchedModules : entryModules,
                        RelevanceLevel = totalScore > 10 ? "⭐⭐⭐ EXCELENTE" : 
                                        totalScore > 5 ? "⭐⭐ ALTA" : 
                                        totalScore > 2 ? "⭐ MEDIA" : "📋 Baja"
                    });
                }
            }

            // Ordenar por score y tomar top N
            return results
                .OrderByDescending(r => r.Score)
                .Take(topN)
                .ToList();
        }

        /// <summary>
        /// Query específica por módulo Wealth OS
        /// </summary>
        public async Task<string> QueryByModuleAsync(string query, int moduleNumber)
        {
            if (moduleNumber < 1 || moduleNumber > 12)
                return "❌ Módulo inválido. Debe ser entre 1 y 12.";

            var moduleKeywords = _moduleKeywords[moduleNumber];
            var enhancedQuery = $"{query} {string.Join(" ", moduleKeywords)}";
            
            var results = await QueryWithScoringAsync(enhancedQuery, "general", 5);
            
            // Filtrar solo resultados que tengan el módulo específico
            var filteredResults = results.Where(r => r.RelevantModules.Contains(moduleNumber));

            var sb = new StringBuilder();
            sb.AppendLine($"📚 RESULTADOS MÓDULO {moduleNumber}: {_moduleKeywords[moduleNumber][0].ToUpperInvariant()}");
            sb.AppendLine();

            if (!filteredResults.Any())
            {
                sb.AppendLine("⚠️ No se encontraron entradas específicas para este módulo.");
                sb.AppendLine("Mostrando resultados generales relacionados:");
                sb.AppendLine();
                
                foreach (var result in results.Take(3))
                {
                    sb.AppendLine($"• {result.Entry.Content.Substring(0, Math.Min(200, result.Entry.Content.Length))}...");
                }
            }
            else
            {
                foreach (var result in filteredResults)
                {
                    sb.AppendLine($"┌─ Score: {result.Score:F1} | Keywords: {string.Join(", ", result.MatchedKeywords.Take(3))}");
                    sb.AppendLine($"│ {result.Entry.Content.Trim()}");
                    sb.AppendLine("└");
                    sb.AppendLine();
                }
            }

            return sb.ToString();
        }

        #region Helper Methods

        /// <summary>
        /// Detecta módulos Wealth OS relevantes en un texto
        /// </summary>
        private List<int> DetectModules(string text)
        {
            var textLower = text.ToLower();
            var detected = new List<int>();

            foreach (var module in _moduleKeywords)
            {
                var matchCount = module.Value.Count(keyword => textLower.Contains(keyword));
                if (matchCount > 0)
                {
                    detected.Add(module.Key);
                }
            }

            return detected;
        }

        /// <summary>
        /// Extrae número de módulo de un tag (ej: "Modulo1" o "M5" → 1, 5)
        /// </summary>
        private int? ExtractModuleNumber(string tag)
        {
            var match = Regex.Match(tag.ToLower(), @"(?:modulo|m)(\d+)");
            if (match.Success && int.TryParse(match.Groups[1].Value, out int module))
            {
                return module >= 1 && module <= 12 ? module : (int?)null;
            }
            return null;
        }

        /// <summary>
        /// Parsea string de tags a lista de números de módulo
        /// </summary>
        private List<int> ParseTagsToModules(string? tags)
        {
            if (string.IsNullOrEmpty(tags))
                return new List<int>();

            return tags.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(t => ExtractModuleNumber(t.Trim()))
                .Where(m => m.HasValue)
                .Select(m => m.Value)
                .ToList();
        }

        #endregion
    }
}
