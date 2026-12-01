using System;
using System.Collections.Generic;
using System.Text.Json;

namespace KdpMasterSuite.Core.Models
{
    public class KnowledgeEntry
    {
        public int Id { get; set; }
        public int? ProjectId { get; set; }
        public int? VideoId { get; set; }
        public string ContentType { get; set; } = "transcription"; // "transcription" | "module" | "analysis"
        public string Content { get; set; } = string.Empty;
        public string? ChecksumMd5 { get; set; }
        public string? ModuleMetadataJson { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // Helper property to deserialize ModuleMetadata
        public ModuleMetadata? ModuleMetadata => 
            string.IsNullOrEmpty(ModuleMetadataJson) 
                ? null 
                : JsonSerializer.Deserialize<ModuleMetadata>(ModuleMetadataJson);
    }

    public class ModuleMetadata
    {
        public int ModuleIndex { get; set; }
        public string Title { get; set; } = string.Empty;
        public TimeSpan? StartTime { get; set; }
        public TimeSpan? EndTime { get; set; }
        public List<string> Prerequisites { get; set; } = new();
        public List<string> Objectives { get; set; } = new();
        public List<string> Keywords { get; set; } = new();
        public int WordCount { get; set; }
        public double QualityScore { get; set; } = 0.95;
        public string Language { get; set; } = "es";
        public string GenerationMode { get; set; } = "LITE"; // LITE | FULL
    }

    public class Module
    {
        public int ModuleIndex { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public List<string> Prerequisites { get; set; } = new();
        public List<string> Objectives { get; set; } = new();
        public int WordCount { get; set; }
        public double QualityScore { get; set; } = 0.95;
        public string Language { get; set; } = "es";
        public ModuleMetadata GetMetadata() => new()
        {
            ModuleIndex = ModuleIndex,
            Title = Title,
            WordCount = WordCount,
            QualityScore = QualityScore,
            Language = Language,
            Prerequisites = Prerequisites,
            Objectives = Objectives
        };
    }

    public class ProcessingResult
    {
        public bool Success { get; set; }
        public string Status { get; set; } = string.Empty; // "success" | "duplicate" | "error"
        public int? VideoId { get; set; }
        public int? ProjectId { get; set; }
        public List<int> ModuleIds { get; set; } = new();
        public List<Module> ModulesGenerated { get; set; } = new();
        public string? ErrorMessage { get; set; }
        public string? Md5Checksum { get; set; }
    }

    public class CleaningResult
    {
        public string CleanedText { get; set; } = string.Empty;
        public int OriginalLength { get; set; }
        public int CleanedLength { get; set; }
        public bool HasTimestamps { get; set; }
        public string TimestampsFormat { get; set; } = "ND"; // "HH:MM:SS" | "ND"
        public double QualityScore { get; set; }
        public string Md5Checksum { get; set; } = string.Empty;
        public Dictionary<string, int> RemovedElements { get; set; } = new();
    }

    public class ModuleGenerationConfig
    {
        public string Mode { get; set; } = "LITE"; // LITE | FULL
        public string Language { get; set; } = "es";
        public int MinWordThreshold { get; set; } = 1500;
        public int MaxModules { get; set; } = 10;
    }

    public class ModuleGenerationResult
    {
        public List<Module> Modules { get; set; } = new();
        public bool UsedAi { get; set; }
        public TimeSpan ProcessingTime { get; set; }
        public string? ErrorMessage { get; set; }
    }
}
