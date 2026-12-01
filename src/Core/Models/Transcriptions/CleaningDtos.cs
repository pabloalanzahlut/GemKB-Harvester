using System.Collections.Generic;

namespace KdpMasterSuite.Core.Models.Transcriptions
{
    /// <summary>
    /// DTO para el resultado de limpieza de transcripción
    /// </summary>
    public sealed record CleaningResult
    {
        public required string CleanedText { get; init; }
        public required int OriginalLength { get; init; }
        public required int CleanedLength { get; init; }
        public required bool HasTimestamps { get; init; }
        public required string TimestampsFormat { get; init; } // "HH:MM:SS" | "ND"
        public required double QualityScore { get; init; }
        public required string Md5Checksum { get; init; }
        public required RemovedElementsMetrics RemovedElements { get; init; }
        public required ProcessingPerformanceMetrics PerformanceMetrics { get; init; }
    }

    /// <summary>
    /// Métricas de elementos removidos durante la limpieza
    /// </summary>
    public sealed record RemovedElementsMetrics
    {
        public int Timestamps { get; init; }
        public int Ads { get; init; }
        public int Noise { get; init; }
        public int HtmlTags { get; init; }
        public int UnicodeControlChars { get; init; }
        public int RepeatedWhitespace { get; init; }
        
        public int TotalRemoved => Timestamps + Ads + Noise + HtmlTags + UnicodeControlChars + RepeatedWhitespace;
    }

    /// <summary>
    /// Métricas de rendimiento del procesamiento
    /// </summary>
    public sealed record ProcessingPerformanceMetrics
    {
        public long ElapsedMilliseconds { get; init; }
        public long CharactersProcessed { get; init; }
        public double CharactersPerMillisecond => CharactersProcessed > 0 && ElapsedMilliseconds > 0 
            ? (double)CharactersProcessed / ElapsedMilliseconds 
            : 0;
        public long MemoryUsedBytes { get; init; }
        public long TimestampExtractionTimeMs { get; init; }
        public long AdRemovalTimeMs { get; init; }
        public long NormalizationTimeMs { get; init; }
    }

    /// <summary>
    /// Configuración para limpieza de transcripción
    /// </summary>
    public sealed record CleaningConfiguration
    {
        public bool RemoveTimestamps { get; init; } = true;
        public bool RemoveAds { get; init; } = true;
        public bool NormalizeUnicode { get; init; } = true; // NFC normalization
        public bool RemoveHtmlTags { get; init; } = true;
        public bool CollapseWhitespace { get; init; } = true;
        public string[] AdditionalAdPatterns { get; init; } = System.Array.Empty<string>();
        public int MaxProcessingTimeMs { get; init; } = 1000; // Timeout safety
    }

    /// <summary>
    /// Tipos de archivo de transcripción soportados
    /// </summary>
    public enum TranscriptFileType
    {
        PlainText,
        Vtt,
        Srt,
        Unknown
    }

    /// <summary>
    /// DTO para información de archivo de transcripción
    /// </summary>
    public sealed record TranscriptFileInfo
    {
        public required string FilePath { get; init; }
        public required TranscriptFileType FileType { get; init; }
        public required string Encoding { get; init; }
        public required long FileSizeBytes { get; init; }
        public required bool IsUnicodeNormalized { get; init; }
    }
}
