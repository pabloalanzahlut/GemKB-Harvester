using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace KdpMasterSuite.Core.Models.Transcriptions
{
    /// <summary>
    /// Metadata de un módulo generado desde transcripción
    /// Incluye validación y serialización JSON optimizada
    /// </summary>
    public sealed record ModuleMetadata
    {
        [JsonPropertyName("moduleIndex")]
        [Range(0, int.MaxValue, ErrorMessage = "ModuleIndex debe ser >= 0")]
        public int ModuleIndex { get; init; }

        [JsonPropertyName("title")]
        [Required(ErrorMessage = "Title es requerido")]
        [MinLength(1, ErrorMessage = "Title no puede estar vacío")]
        public string Title { get; init; } = string.Empty;

        [JsonPropertyName("startTime")]
        [JsonConverter(typeof(TimeSpanJsonConverter))]
        public TimeSpan? StartTime { get; init; }

        [JsonPropertyName("endTime")]
        [JsonConverter(typeof(TimeSpanJsonConverter))]
        public TimeSpan? EndTime { get; init; }

        [JsonPropertyName("prerequisites")]
        public List<string> Prerequisites { get; init; } = new();

        [JsonPropertyName("objectives")]
        public List<string> Objectives { get; init; } = new();

        [JsonPropertyName("keywords")]
        public List<string> Keywords { get; init; } = new();

        [JsonPropertyName("wordCount")]
        [Range(0, int.MaxValue, ErrorMessage = "WordCount debe ser >= 0")]
        public int WordCount { get; init; }

        [JsonPropertyName("qualityScore")]
        [Range(0.0, 1.0, ErrorMessage = "QualityScore debe estar entre 0.0 y 1.0")]
        public double QualityScore { get; init; } = 0.95;

        [JsonPropertyName("language")]
        [Required]
        public string Language { get; init; } = "es";

        [JsonPropertyName("generationMode")]
        [RegularExpression("^(LITE|FULL|DEMO|PRO)$", ErrorMessage = "GenerationMode debe ser LITE, FULL, DEMO o PRO")]
        public string GenerationMode { get; init; } = "LITE";

        [JsonPropertyName("coherenceMetrics")]
        public CoherenceMetrics? CoherenceMetrics { get; init; }

        [JsonPropertyName("createdAt")]
        public DateTime CreatedAt { get; init; } = DateTime.UtcNow;

        /// <summary>
        /// Valida el modelo según las reglas de DataAnnotations
        /// </summary>
        public bool Validate(out List<ValidationResult> validationResults)
        {
            validationResults = new List<ValidationResult>();
            var context = new ValidationContext(this);
            return Validator.TryValidateObject(this, context, validationResults, validateAllProperties: true);
        }

        /// <summary>
        /// Serializa a JSON string
        /// </summary>
        public string ToJson(JsonSerializerOptions? options = null)
        {
            options ??= new JsonSerializerOptions 
            { 
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
                WriteIndented = false
            };
            return JsonSerializer.Serialize(this, options);
        }

        /// <summary>
        /// Deserializa desde JSON string
        /// </summary>
        public static ModuleMetadata? FromJson(string json, JsonSerializerOptions? options = null)
        {
            options ??= new JsonSerializerOptions 
            { 
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
            };
            return JsonSerializer.Deserialize<ModuleMetadata>(json, options);
        }

        /// <summary>
        /// Crea un módulo de fallback cuando falla la generación
        /// </summary>
        public static ModuleMetadata CreateFallback(int moduleIndex, string content, string language = "es")
        {
            return new ModuleMetadata
            {
                ModuleIndex = moduleIndex,
                Title = $"Módulo {moduleIndex + 1}",
                Content = content,
                WordCount = content?.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length ?? 0,
                Language = language,
                GenerationMode = "DEMO",
                QualityScore = 0.7, // Calidad reducida por ser fallback
                Objectives = new List<string> { "Contenido procesado en modo DEMO" }
            };
        }

        // Propiedad no serializada para acceso al contenido
        [JsonIgnore]
        public string Content { get; init; } = string.Empty;
    }

    /// <summary>
    /// Métricas de coherencia del módulo
    /// </summary>
    public sealed record CoherenceMetrics
    {
        [JsonPropertyName("sentenceCount")]
        public int SentenceCount { get; init; }

        [JsonPropertyName("avgSentenceLength")]
        public double AvgSentenceLength { get; init; }

        [JsonPropertyName("paragraphBreaks")]
        public int ParagraphBreaks { get; init; }

        [JsonPropertyName("transitionQuality")]
        [Range(0.0, 1.0)]
        public double TransitionQuality { get; init; }

        [JsonPropertyName("topicConsistency")]
        [Range(0.0, 1.0)]
        public double TopicConsistency { get; init; }

        [JsonPropertyName("readabilityScore")]
        [Range(0.0, 100.0)]
        public double ReadabilityScore { get; init; }
    }

    /// <summary>
    /// Conversor JSON personalizado para TimeSpan
    /// </summary>
    public class TimeSpanJsonConverter : JsonConverter<TimeSpan?>
    {
        public override TimeSpan? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
                return null;

            if (reader.TokenType == JsonTokenType.String)
            {
                var value = reader.GetString();
                if (string.IsNullOrEmpty(value))
                    return null;

                // Formato ISO 8601: "HH:MM:SS" o "HH:MM:SS.fff"
                if (TimeSpan.TryParse(value, out var result))
                    return result;
            }

            throw new JsonException($"No se puede convertir {reader.GetString()} a TimeSpan");
        }

        public override void Write(Utf8JsonWriter writer, TimeSpan? value, JsonSerializerOptions options)
        {
            if (value.HasValue)
            {
                // Formato consistente: HH:MM:SS o HH:MM:SS.fff si hay milisegundos
                var ts = value.Value;
                if (ts.Milliseconds > 0)
                    writer.WriteStringValue(ts.ToString("hh\\:mm\\:ss\\.fff"));
                else
                    writer.WriteStringValue(ts.ToString("hh\\:mm\\:ss"));
            }
            else
            {
                writer.WriteNullValue();
            }
        }
    }

    /// <summary>
    /// Resultado de la generación de módulos con validación
    /// </summary>
    public sealed record ModuleGenerationResult
    {
        [JsonPropertyName("modules")]
        public List<ModuleMetadata> Modules { get; init; } = new();

        [JsonPropertyName("usedAi")]
        public bool UsedAi { get; init; }

        [JsonPropertyName("processingTime")]
        [JsonConverter(typeof(TimeSpanJsonConverter))]
        public TimeSpan ProcessingTime { get; init; }

        [JsonPropertyName("errorMessage")]
        public string? ErrorMessage { get; init; }

        [JsonPropertyName("generationMode")]
        public string GenerationMode { get; init; } = "LITE";

        [JsonPropertyName("totalWordCount")]
        public int TotalWordCount => Modules.Sum(m => m.WordCount);

        [JsonPropertyName("averageQualityScore")]
        public double AverageQualityScore => Modules.Count > 0 
            ? Modules.Average(m => m.QualityScore) 
            : 0;

        /// <summary>
        /// Valida que todos los módulos sean válidos
        /// </summary>
        public bool ValidateAll(out List<(int index, List<ValidationResult> errors)> validationErrors)
        {
            validationErrors = new List<(int, List<ValidationResult>)>();
            var allValid = true;

            for (int i = 0; i < Modules.Count; i++)
            {
                if (!Modules[i].Validate(out var errors))
                {
                    validationErrors.Add((i, errors));
                    allValid = false;
                }
            }

            return allValid;
        }

        /// <summary>
        /// Crea un resultado de error
        /// </summary>
        public static ModuleGenerationResult CreateError(string errorMessage, string mode = "DEMO")
        {
            return new ModuleGenerationResult
            {
                ErrorMessage = errorMessage,
                GenerationMode = mode,
                UsedAi = false,
                Modules = new List<ModuleMetadata>()
            };
        }
    }

    /// <summary>
    /// Configuración para generación de módulos
    /// </summary>
    public sealed record ModuleGenerationConfig
    {
        [JsonPropertyName("mode")]
        [RegularExpression("^(LITE|FULL|DEMO|PRO)$")]
        public string Mode { get; init; } = "LITE";

        [JsonPropertyName("language")]
        public string Language { get; init; } = "es";

        [JsonPropertyName("minWordThreshold")]
        [Range(100, 10000)]
        public int MinWordThreshold { get; init; } = 1500;

        [JsonPropertyName("maxModules")]
        [Range(1, 20)]
        public int MaxModules { get; init; } = 10;

        [JsonPropertyName("minWordsPerModule")]
        [Range(50, 5000)]
        public int MinWordsPerModule { get; init; } = 200;

        [JsonPropertyName("respectSentenceBoundaries")]
        public bool RespectSentenceBoundaries { get; init; } = true;

        [JsonPropertyName("extractKeywords")]
        public bool ExtractKeywords { get; init; } = true;

        [JsonPropertyName("timeoutSeconds")]
        [Range(1, 300)]
        public int TimeoutSeconds { get; init; } = 30;

        [JsonPropertyName("enableAi")]
        public bool EnableAi { get; init; } = false;

        [JsonPropertyName("apiKey")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? ApiKey { get; init; }

        [JsonPropertyName("apiEndpoint")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? ApiEndpoint { get; init; }
    }
}
