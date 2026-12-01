using KdpMasterSuite.Core.Models.Transcriptions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace KdpMasterSuite.Services.Transcriptions
{
    /// <summary>
    /// Servicio de generación de módulos con heurísticas LITE (sin IA)
    /// - Segmentación inteligente respetando límites de oraciones
    /// - Umbral configurable (default 1500 palabras)
    /// - Máximo 10 módulos por video
    /// - QualityScore basado en coherencia
    /// </summary>
    public sealed class LiteModuleGenerator
    {
        // Stop words en español para extracción de keywords
        private static readonly HashSet<string> SpanishStopWords = new(StringComparer.OrdinalIgnoreCase)
        {
            "el", "la", "los", "las", "un", "una", "unos", "unas",
            "de", "del", "al", "y", "o", "pero", "a", "ante", "bajo",
            "con", "contra", "desde", "durante", "en", "entre", "hacia",
            "hasta", "mediante", "para", "por", "según", "sin", "sobre",
            "tras", "que", "como", "cuando", "donde", "cuyo", "cuya",
            "cuyos", "cuyas", "es", "son", "está", "están", "fue", "fueron",
            "ha", "han", "había", "hubo", "ser", "estar", "tener", "hacer",
            "poder", "decir", "ir", "ver", "dar", "saber", "querer", "llegar",
            "pasar", "deber", "poner", "parecer", "quedar", "creer", "hablar",
            "llevar", "dejar", "seguir", "poner", "mirar", "contar", "empezar",
            "esperar", "buscar", "encontrar", "entrar", "trabajar", "escribir",
            "venir", "sentir", "tratar", "pensar", "salir", "volver", "conocer",
            "obtener", "resultar", "morir", "adquirir", "caer", "cambiar",
            "desarrollar", "existir", "sentar", "recibir", "lograr", "abrir",
            "considerar", "mantener", "lograr", "logrado", "participar",
            "presentar", "permitir", "aparecer", "realizar", "entender",
            "llevar", "mostrar", "perder", "volver", "podemos", "puedes",
            "puede", "pueden", "podéis", "puedo", "este", "esta", "estos", "estas",
            "ese", "esa", "esos", "esas", "aquel", "aquella", "aquellos", "aquellas",
            "esto", "eso", "aquello", "mío", "mía", "míos", "mías", "tuyo", "tuya",
            "tuyos", "tuyas", "suyo", "suya", "suyos", "suyas", "nuestro", "nuestra",
            "nuestros", "nuestras", "vuestro", "vuestra", "vuestros", "vuestras",
            "me", "te", "se", "nos", "os", "lo", "la", "los", "las", "le", "les",
            "mí", "ti", "sí", "conmigo", "contigo", "consigo", "yo", "tú", "él",
            "ella", "ello", "nosotros", "nosotras", "vosotros", "vosotras", "ellos", "ellas",
            "muy", "más", "mucho", "mucha", "muchos", "muchas", "poco", "poca", "pocos", "pocas",
            "todo", "toda", "todos", "todas", "otro", "otra", "otros", "otras",
            "mismo", "misma", "mismos", "mismas", "tan", "tanto", "tanta", "tantos", "tantas",
            "cada", "cual", "cuales", "quien", "quienes", "cuyo", "cuya", "cuyos", "cuyas",
            "algo", "alguien", "alguno", "alguna", "algunos", "algunas",
            "nadie", "nada", "ninguno", "ninguna", "ningunos", "ningunas",
            "varios", "varias", "demasiado", "demasiada", "demasiados", "demasiadas",
            "tal", "tales", "cualquiera", "cualesquiera", "quienquiera", "quienesquiera",
            "bastante", "bastantes", "suficiente", "suficientes", "demás"
        };

        // Patrones para detectar oraciones
        private static readonly Regex SentenceEndPattern = new(
            @"[.!?]+\s+", 
            RegexOptions.Compiled | RegexOptions.CultureInvariant);
        
        private static readonly Regex WordPattern = new(
            @"\b\w+\b", 
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        /// <summary>
        /// Genera módulos usando heurísticas LITE (sin IA)
        /// </summary>
        public Task<List<ModuleMetadata>> GenerateModulesAsync(
            string cleanedText,
            ModuleGenerationConfig config,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(cleanedText))
                return Task.FromResult(new List<ModuleMetadata>());

            // Tokenizar en oraciones
            var sentences = TokenizeIntoSentences(cleanedText);
            if (sentences.Count == 0)
                return Task.FromResult(new List<ModuleMetadata>());

            // Calcular palabras totales
            var totalWords = sentences.Sum(s => CountWords(s));
            
            // Determinar número de módulos
            var numModules = CalculateOptimalModuleCount(totalWords, config);
            
            // Segmentar en módulos respetando oraciones
            var modules = SegmentIntoModules(sentences, numModules, config, totalWords);
            
            // Calcular coherencia y quality score para cada módulo
            var modulesWithScores = CalculateCoherenceScores(modules, cleanedText);
            
            // Extraer keywords para cada módulo
            var modulesWithKeywords = ExtractKeywords(modulesWithScores);

            return Task.FromResult(modulesWithKeywords);
        }

        /// <summary>
        /// Tokeniza texto en oraciones respetando puntuación
        /// </summary>
        private List<string> TokenizeIntoSentences(string text)
        {
            // Dividir por finales de oración, pero mantener el delimitador
            var sentences = new List<string>();
            var currentSentence = new System.Text.StringBuilder();
            
            for (int i = 0; i < text.Length; i++)
            {
                currentSentence.Append(text[i]);
                
                // Detectar fin de oración
                if (i < text.Length - 1 && 
                    (text[i] == '.' || text[i] == '!' || text[i] == '?') &&
                    (char.IsWhiteSpace(text[i + 1]) || i == text.Length - 1))
                {
                    var sentence = currentSentence.ToString().Trim();
                    if (sentence.Length > 10) // Filtrar fragmentos muy cortos
                    {
                        sentences.Add(sentence);
                    }
                    currentSentence.Clear();
                }
            }
            
            // Agregar última oración si existe
            var lastSentence = currentSentence.ToString().Trim();
            if (lastSentence.Length > 10)
            {
                sentences.Add(lastSentence);
            }
            
            // Si no se detectaron oraciones, dividir por líneas o párrafos
            if (sentences.Count == 0)
            {
                sentences = text.Split(new[] { "\n\n", "\r\n\r\n" }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(s => s.Trim())
                    .Where(s => s.Length > 10)
                    .ToList();
            }
            
            // Último recurso: dividir en chunks fijos
            if (sentences.Count == 0)
            {
                var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                var chunkSize = 50; // palabras por chunk
                for (int i = 0; i < words.Length; i += chunkSize)
                {
                    var chunk = words.Skip(i).Take(chunkSize);
                    sentences.Add(string.Join(" ", chunk));
                }
            }
            
            return sentences;
        }

        /// <summary>
        /// Calcula el número óptimo de módulos
        /// </summary>
        private int CalculateOptimalModuleCount(int totalWords, ModuleGenerationConfig config)
        {
            if (totalWords <= config.MinWordsPerModule)
                return 1;
            
            // Calcular basado en umbral
            var baseCount = (int)Math.Ceiling((double)totalWords / config.MinWordThreshold);
            
            // Ajustar límites
            var optimalCount = Math.Max(1, Math.Min(baseCount, config.MaxModules));
            
            // Si tenemos muy pocas palabras por módulo, reducir
            var wordsPerModule = totalWords / optimalCount;
            while (optimalCount > 1 && wordsPerModule < config.MinWordsPerModule)
            {
                optimalCount--;
                wordsPerModule = totalWords / optimalCount;
            }
            
            return optimalCount;
        }

        /// <summary>
        /// Segmenta oraciones en módulos respetando coherencia
        /// </summary>
        private List<ModuleMetadata> SegmentIntoModules(
            List<string> sentences, 
            int numModules, 
            ModuleGenerationConfig config,
            int totalWords)
        {
            var modules = new List<ModuleMetadata>();
            
            if (numModules == 1)
            {
                // Módulo único con todo el contenido
                var content = string.Join(" ", sentences);
                modules.Add(CreateModule(0, content, sentences, totalWords, config));
                return modules;
            }
            
            // Calcular palabras objetivo por módulo
            var targetWordsPerModule = totalWords / numModules;
            
            var currentModuleSentences = new List<string>();
            var currentWordCount = 0;
            var moduleIndex = 0;
            
            foreach (var sentence in sentences)
            {
                var sentenceWords = CountWords(sentence);
                
                // Decidir si agregar a módulo actual o iniciar nuevo
                if (currentModuleSentences.Count > 0 &&
                    currentWordCount >= targetWordsPerModule &&
                    moduleIndex < numModules - 1)
                {
                    // Finalizar módulo actual
                    var content = string.Join(" ", currentModuleSentences);
                    modules.Add(CreateModule(
                        moduleIndex, 
                        content, 
                        currentModuleSentences, 
                        currentWordCount, 
                        config));
                    
                    // Iniciar nuevo módulo
                    moduleIndex++;
                    currentModuleSentences = new List<string> { sentence };
                    currentWordCount = sentenceWords;
                }
                else
                {
                    // Agregar al módulo actual
                    currentModuleSentences.Add(sentence);
                    currentWordCount += sentenceWords;
                }
            }
            
            // Agregar último módulo si tiene contenido
            if (currentModuleSentences.Count > 0)
            {
                var content = string.Join(" ", currentModuleSentences);
                modules.Add(CreateModule(
                    moduleIndex, 
                    content, 
                    currentModuleSentences, 
                    currentWordCount, 
                    config));
            }
            
            return modules;
        }

        /// <summary>
        /// Crea un módulo con metadata básica
        /// </summary>
        private ModuleMetadata CreateModule(
            int index, 
            string content, 
            List<string> sentences, 
            int wordCount,
            ModuleGenerationConfig config)
        {
            return new ModuleMetadata
            {
                ModuleIndex = index,
                Title = GenerateModuleTitle(index, sentences, content),
                Content = content,
                WordCount = wordCount,
                Language = config.Language,
                GenerationMode = "LITE",
                Prerequisites = index > 0 ? new List<string> { $"Módulo {index}" } : new List<string>(),
                Objectives = GenerateObjectives(sentences),
                Keywords = new List<string>(), // Se llenan después
                QualityScore = 0.85, // Base, se ajusta después
                CoherenceMetrics = CalculateBasicCoherence(sentences, wordCount)
            };
        }

        /// <summary>
        /// Genera un título descriptivo para el módulo
        /// </summary>
        private string GenerateModuleTitle(int index, List<string> sentences, string content)
        {
            // Intentar extraer tema de la primera oración
            var firstSentence = sentences.FirstOrDefault() ?? content;
            
            // Tomar primeras 3-5 palabras significativas
            var words = firstSentence.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Where(w => w.Length > 3 && !SpanishStopWords.Contains(w.ToLower()))
                .Take(5);
            
            var topic = string.Join(" ", words);
            
            if (string.IsNullOrWhiteSpace(topic))
            {
                topic = $"Sección {index + 1}";
            }
            
            return $"Módulo {index + 1}: {topic}".TrimEnd(':');
        }

        /// <summary>
        /// Genera objetivos educativos basados en el contenido
        /// </summary>
        private List<string> GenerateObjectives(List<string> sentences)
        {
            var objectives = new List<string>();
            
            // Analizar verbos y acciones en las oraciones
            var actionVerbs = new[] { "comprender", "aprender", "conocer", "identificar", 
                "analizar", "aplicar", "evaluar", "crear", "desarrollar", "implementar" };
            
            var contentSample = string.Join(" ", sentences.Take(3)).ToLower();
            
            // Detectar tipo de contenido
            if (contentSample.Contains("cómo") || contentSample.Contains("pasos") || 
                contentSample.Contains("proceso") || contentSample.Contains("método"))
            {
                objectives.Add("Comprender el proceso o método descrito");
            }
            
            if (contentSample.Contains("concepto") || contentSample.Contains("definición") ||
                contentSample.Contains("qué es") || contentSample.Contains("significa"))
            {
                objectives.Add("Conocer los conceptos fundamentales");
            }
            
            if (contentSample.Contains("ejemplo") || contentSample.Contains("caso") ||
                contentSample.Contains("práctico") || contentSample.Contains("aplicación"))
            {
                objectives.Add("Aplicar los conocimientos mediante ejemplos");
            }
            
            if (contentSample.Contains("diferencia") || contentSample.Contains("comparar") ||
                contentSample.Contains("versus") || contentSample.Contains("vs"))
            {
                objectives.Add("Distinguir entre diferentes conceptos o métodos");
            }
            
            // Objetivo por defecto si no se detectó ninguno específico
            if (objectives.Count == 0)
            {
                objectives.Add("Comprender los conceptos presentados en esta sección");
            }
            
            return objectives.Take(3).ToList(); // Máximo 3 objetivos
        }

        /// <summary>
        /// Calcula métricas básicas de coherencia
        /// </summary>
        private CoherenceMetrics CalculateBasicCoherence(List<string> sentences, int wordCount)
        {
            var avgSentenceLength = sentences.Count > 0 ? (double)wordCount / sentences.Count : 0;
            
            // Calcular calidad de transición (variación en longitud de oraciones)
            var sentenceLengths = sentences.Select(CountWords).ToList();
            var variance = sentenceLengths.Count > 1 
                ? CalculateVariance(sentenceLengths) 
                : 0;
            
            // Calidad de transición inversamente proporcional a la varianza
            var transitionQuality = Math.Max(0.5, 1.0 - (variance / 1000));
            
            // Calcular índice de legibilidad simplificado
            var readabilityScore = Math.Min(100, Math.Max(30, 
                100 - (avgSentenceLength - 15) * 2));
            
            return new CoherenceMetrics
            {
                SentenceCount = sentences.Count,
                AvgSentenceLength = avgSentenceLength,
                ParagraphBreaks = sentences.Count(s => s.Contains("\n\n")),
                TransitionQuality = transitionQuality,
                TopicConsistency = 0.85, // Base para LITE
                ReadabilityScore = readabilityScore
            };
        }

        /// <summary>
        /// Calcula QualityScore basado en coherencia
        /// </summary>
        private List<ModuleMetadata> CalculateCoherenceScores(List<ModuleMetadata> modules, string fullText)
        {
            var results = new List<ModuleMetadata>();
            
            foreach (var module in modules)
            {
                var coherence = module.CoherenceMetrics;
                if (coherence == null)
                {
                    results.Add(module);
                    continue;
                }
                
                // Calcular score basado en múltiples factores
                var sentenceScore = Math.Min(1.0, coherence.SentenceCount / 5.0); // Ideal: 5+ oraciones
                var lengthScore = coherence.AvgSentenceLength >= 10 && coherence.AvgSentenceLength <= 25 ? 1.0 : 0.8;
                var transitionScore = coherence.TransitionQuality;
                var readabilityScore = coherence.ReadabilityScore / 100.0;
                
                // Ponderación
                var qualityScore = (sentenceScore * 0.2 + 
                                  lengthScore * 0.2 + 
                                  transitionScore * 0.3 + 
                                  readabilityScore * 0.3);
                
                // Ajustar según posición (módulos del medio tienden a ser más coherentes)
                var positionFactor = 1.0;
                if (modules.Count > 2)
                {
                    var middleIndex = modules.Count / 2;
                    var distanceFromMiddle = Math.Abs(module.ModuleIndex - middleIndex);
                    positionFactor = 1.0 - (distanceFromMiddle * 0.05); // Ligera penalización en extremos
                }
                
                qualityScore *= positionFactor;
                qualityScore = Math.Max(0.6, Math.Min(0.98, qualityScore)); // Clamp entre 0.6 y 0.98
                
                results.Add(module with { QualityScore = Math.Round(qualityScore, 2) });
            }
            
            return results;
        }

        /// <summary>
        /// Extrae keywords relevantes de cada módulo
        /// </summary>
        private List<ModuleMetadata> ExtractKeywords(List<ModuleMetadata> modules)
        {
            var results = new List<ModuleMetadata>();
            
            foreach (var module in modules)
            {
                var words = WordPattern.Matches(module.Content)
                    .Select(m => m.Value.ToLower())
                    .Where(w => w.Length > 3 && !SpanishStopWords.Contains(w))
                    .ToList();
                
                // Contar frecuencia
                var wordFreq = words.GroupBy(w => w)
                    .Select(g => new { Word = g.Key, Count = g.Count() })
                    .OrderByDescending(x => x.Count)
                    .Take(10) // Top 10 palabras frecuentes
                    .Select(x => x.Word)
                    .ToList();
                
                // Filtrar solo las más relevantes (frecuencia >= 2)
                var relevantKeywords = wordFreq.Where((w, i) => 
                    words.Count(x => x == w) >= 2 || i < 5).ToList();
                
                results.Add(module with { Keywords = relevantKeywords });
            }
            
            return results;
        }

        /// <summary>
        /// Cuenta palabras en un texto
        /// </summary>
        private int CountWords(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return 0;
            
            return WordPattern.Matches(text).Count;
        }

        /// <summary>
        /// Calcula varianza de una lista de números
        /// </summary>
        private double CalculateVariance(List<int> values)
        {
            if (values.Count < 2)
                return 0;
            
            var avg = values.Average();
            var sumSquares = values.Sum(v => (v - avg) * (v - avg));
            return sumSquares / values.Count;
        }
    }
}
