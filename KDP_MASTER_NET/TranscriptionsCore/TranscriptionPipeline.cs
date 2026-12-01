using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace KDP_MASTER_NET.TranscriptionsCore
{
    // Simple model for a generated module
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
        public string Metadata { get; set; } = "{}";
    }

    public class TranscriptPipelineResult
    {
        public List<Module> Modules { get; set; } = new();
        public bool Success { get; set; } = true;
        public string ErrorMessage { get; set; } = string.Empty;
        public List<Module> Generated => Modules;
    }

    public static class TranscriptionPipeline
    {
        // Clean transcription: remove timestamps [hh:mm:ss] and common promo words
        public static string CleanTranscription(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return string.Empty;
            // Remove timestamps like [00:12:34]
            var cleaned = Regex.Replace(text, @"\[\d{1,2}:\d{2}:\d{2}\]", " ", RegexOptions.Compiled);
            // Remove common promo tokens conservatively
            cleaned = Regex.Replace(cleaned, @"(?i)\b(Suscríbete|Suscribete|Subscribe|Like|Ad|Advert|Publicidad|Anuncio|Promo)\b", " ", RegexOptions.Compiled);
            // Normalize spaces
            cleaned = Regex.Replace(cleaned, @"\s+", " ", RegexOptions.Compiled).Trim();
            return cleaned;
        }

        public static string ComputeMd5(string input)
        {
            using var md5 = MD5.Create();
            var bytes = md5.ComputeHash(Encoding.UTF8.GetBytes(input));
            return BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant();
        }

        // Generate modules by simple heuristic: one module if short, several if long
        public static List<Module> GenerateModules(string cleanedText, string language = "es", string mode = "LITE")
        {
            var words = cleanedText.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            int wordCount = words.Length;
            int n = (mode == "FULL" || wordCount > 1500) ? Math.Min(5, Math.Max(2, wordCount / 400 + 1)) : 1;
            var modules = new List<Module>();
            if (n == 1)
            {
                modules.Add(new Module
                {
                    ModuleIndex = 1,
                    Title = "Módulo 1",
                    Content = cleanedText,
                    WordCount = wordCount,
                    Language = language,
                    Metadata = JsonSerializer.Serialize(new {
                        ModuleIndex = 1,
                        Title = "Módulo 1",
                        WordCount = wordCount,
                        Language = language,
                        GenerationMode = mode
                    })
                });
            }
            else
            {
                int chunk = Math.Max(100, wordCount / n);
                for (int i = 0; i < n; i++)
                {
                    int start = i * chunk;
                    int end = Math.Min((i + 1) * chunk, wordCount);
                    var part = string.Join(" ", words.AsSpan(start, end - start).ToArray());
                    modules.Add(new Module
                    {
                        ModuleIndex = i + 1,
                        Title = $"Módulo {i + 1}",
                        Content = part,
                        WordCount = part.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length,
                        Language = language,
                        Prerequisites = new List<string>(i == 0 ? new string[] { } : new string[] { "Módulo " + i }),
                        Objectives = new List<string> { $"Objetivo del módulo {i + 1}" },
                        Metadata = JsonSerializer.Serialize(new {
                            ModuleIndex = i + 1,
                            Title = $"Módulo {i + 1}",
                            Language = language,
                            GenerationMode = mode
                        })
                    });
                }
            }
            return modules;
        }

        // Orchestrator-like entry-point for a transcript string -> modules
        public static TranscriptPipelineResult ProcessTranscript(string transcriptContent, int videoId, int? projectId = null, string language = "es", string mode = "LITE")
        {
            var cleaned = CleanTranscription(transcriptContent);
            if (string.IsNullOrWhiteSpace(cleaned)) return new TranscriptPipelineResult { Success = false, ErrorMessage = "Transcripción vacía después de limpieza" };
            var mods = GenerateModules(cleaned, language, mode);
            // Normally here we would persist modules to KB; this is a skeleton.
            // Returning the modules for consumer to persist.
            return new TranscriptPipelineResult { Modules = mods, Success = true };
        }
    }
}
