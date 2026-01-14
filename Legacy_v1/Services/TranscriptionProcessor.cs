using System;
using System.Linq;
using GemKBHarvester.Models;
using GemKBHarvester.Utils;

namespace GemKBHarvester.Core
{
    public static class TranscriptionProcessor
    {
        public static string CleanTranscription(string rawText)
        {
            // 1. Eliminar timestamps [00:01:23] o 00:01:23.450 --> ...
            var step1 = System.Text.RegularExpressions.Regex.Replace(
                rawText, 
                @"\[?\d{2}:\d{2}:\d{2}(\.\d{3})?\]?.*", 
                "", 
                System.Text.RegularExpressions.RegexOptions.Multiline
            );

            // 2. Eliminar filler words comunes (ajustable por idioma)
            var fillers = new[] { "um", "uh", "eh", "mmm", "tipo", "bueno", "ehh", "like" };
            foreach (var word in fillers)
            {
                step1 = System.Text.RegularExpressions.Regex.Replace(
                    step1, 
                    $@"\b{System.Text.RegularExpressions.Regex.Escape(word)}\b", 
                    "", 
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase
                );
            }

            // 3. Normalizar líneas
            return string.Join("\n",
                step1.Split('\n')
                    .Select(line => line.Trim())
                    .Where(line => !string.IsNullOrWhiteSpace(line))
            );
        }

        public static KbEntry BuildKbEntry(string cleanedText, string domain, string sourcePath)
        {
            var sourceHash = Hashing.ComputeFileHash(sourcePath);
            var contentHash = Hashing.ComputeStringHash(cleanedText);

            return new KbEntry
            {
                Domain = domain,
                Content = cleanedText,
                SourceHash = sourceHash,
                Checksum = contentHash,
                CreatedAt = DateTime.UtcNow
            };
        }
    }
}