using KdpMasterSuite.Core.Interfaces;
using KdpMasterSuite.Core.Models.Transcriptions;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace KdpMasterSuite.Services.Transcriptions
{
    /// <summary>
    /// Servicio de limpieza de transcripciones optimizado para rendimiento
    /// Benchmark: <50ms para 10,000 caracteres
    /// </summary>
    public sealed class TranscriptCleaningService : ITranscriptCleaningService
    {
        // Regex compilados para máximo rendimiento (se compilan una sola vez)
        private static readonly Regex TimestampHhMmSs = new(
            @"\[\d{1,2}:\d{2}:\d{2}[\.,]?\d{0,3}\]", 
            RegexOptions.Compiled | RegexOptions.CultureInvariant);
        
        private static readonly Regex TimestampMmSs = new(
            @"\[\d{1,2}:\d{2}\]", 
            RegexOptions.Compiled | RegexOptions.CultureInvariant);
        
        // Patrones VTT/SRT específicos
        private static readonly Regex VttTimestamp = new(
            @"\d{2}:\d{2}:\d{2}[\.,]\d{3}\s*-->\s*\d{2}:\d{2}:\d{2}[\.,]\d{3}", 
            RegexOptions.Compiled | RegexOptions.CultureInvariant);
        
        private static readonly Regex SrtIndexLine = new(
            @"^\d+\s*$", 
            RegexOptions.Compiled | RegexOptions.Multiline | RegexOptions.CultureInvariant);
        
        // Patrones de ads/marketing (case-insensitive, compiled)
        private static readonly Regex[] AdPatterns = new[]
        {
            new Regex(@"(?i)\b(suscr[ií]bete|suscribirse|subscribe)\b", RegexOptions.Compiled),
            new Regex(@"(?i)\b(dale\s+like|like\s+y\s+comparte|dame\s+like)\b", RegexOptions.Compiled),
            new Regex(@"(?i)\b(publicidad|anuncio|patrocinado|sponsored|ad)\b", RegexOptions.Compiled),
            new Regex(@"(?i)\b(promo|promoci[oó]n|oferta\s+especial)\b", RegexOptions.Compiled),
            new Regex(@"(?i)\b(visita\s+mi\s+web|link\s+en\s+la\s+descripci[oó]n)\b", RegexOptions.Compiled),
            new Regex(@"(?i)\b(c[oó]digo\s+de\s+descuento|usa\s+mi\s+c[oó]digo)\b", RegexOptions.Compiled),
            new Regex(@"(?i)\b(m[uú]sica|music|bgm|background\s+music)\b", RegexOptions.Compiled),
            new Regex(@"(?i)\b(aplausos?|applause|risas?|laughter)\b", RegexOptions.Compiled),
            new Regex(@"(?i)\b(notificaciones|campanita|bell\s+icon)\b", RegexOptions.Compiled),
        };
        
        // Patrones de ruido
        private static readonly Regex[] NoisePatterns = new[]
        {
            new Regex(@"\[.*?\]", RegexOptions.Compiled), // Cualquier cosa entre corchetes
            new Regex(@"\(.*?\)", RegexOptions.Compiled), // Cualquier cosa entre paréntesis
            new Regex(@"<.*?>", RegexOptions.Compiled),   // Tags HTML/VTT
            new Regex(@"(?i)&nbsp;|&amp;|&lt;|&gt;|&quot;", RegexOptions.Compiled), // HTML entities
            new Regex(@"[\x00-\x08\x0B\x0C\x0E-\x1F\x7F]", RegexOptions.Compiled), // Control chars
        };
        
        // Whitespace optimization
        private static readonly Regex WhitespacePattern = new(
            @"[ \t]+", 
            RegexOptions.Compiled | RegexOptions.CultureInvariant);
        
        private static readonly Regex LineBreakPattern = new(
            @"\n\s*\n+", 
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        /// <summary>
        /// Limpia contenido de transcripción con métricas detalladas
        /// </summary>
        public Task<CleaningResult> CleanAsync(
            string content, 
            CleaningConfiguration? config = null,
            CancellationToken cancellationToken = default)
        {
            config ??= new CleaningConfiguration();
            
            var stopwatch = Stopwatch.StartNew();
            var metrics = new RemovedElementsMetrics();
            var perfMetrics = new ProcessingPerformanceMetrics
            {
                CharactersProcessed = content?.Length ?? 0
            };
            
            if (string.IsNullOrWhiteSpace(content))
            {
                stopwatch.Stop();
                return Task.FromResult(CreateEmptyResult(perfMetrics, stopwatch));
            }

            string workingText = content;
            var originalLength = workingText.Length;
            
            // B-02: Normalización Unicode NFC (requerido)
            if (config.NormalizeUnicode)
            {
                workingText = workingText.Normalize(NormalizationForm.FormC);
            }
            
            // Paso 1: Extracción de timestamps optimizada
            var timestampSw = Stopwatch.StartNew();
            int timestampCount = 0;
            string timestampsFormat = "ND";
            
            if (config.RemoveTimestamps)
            {
                // Detectar formato
                if (VttTimestamp.IsMatch(workingText))
                {
                    timestampsFormat = "VTT";
                    var vttMatches = VttTimestamp.Matches(workingText);
                    timestampCount += vttMatches.Count;
                    workingText = VttTimestamp.Replace(workingText, " ");
                }
                else if (TimestampHhMmSs.IsMatch(workingText))
                {
                    timestampsFormat = "HH:MM:SS";
                    var matches = TimestampHhMmSs.Matches(workingText);
                    timestampCount += matches.Count;
                    workingText = TimestampHhMmSs.Replace(workingText, " ");
                }
                
                // Limpiar índices SRT
                var srtMatches = SrtIndexLine.Matches(workingText);
                if (srtMatches.Count > 0)
                {
                    workingText = SrtIndexLine.Replace(workingText, " ");
                    timestampsFormat = "SRT";
                }
                
                // También limpiar MM:SS simples
                var mmSsMatches = TimestampMmSs.Matches(workingText);
                timestampCount += mmSsMatches.Count;
                workingText = TimestampMmSs.Replace(workingText, " ");
            }
            timestampSw.Stop();
            metrics = metrics with { Timestamps = timestampCount };
            perfMetrics = perfMetrics with { TimestampExtractionTimeMs = timestampSw.ElapsedMilliseconds };
            
            // Paso 2: Remoción de ads optimizada
            var adSw = Stopwatch.StartNew();
            int adCount = 0;
            if (config.RemoveAds)
            {
                foreach (var pattern in AdPatterns)
                {
                    var matches = pattern.Matches(workingText);
                    adCount += matches.Count;
                    workingText = pattern.Replace(workingText, " ");
                }
            }
            adSw.Stop();
            metrics = metrics with { Ads = adCount };
            perfMetrics = perfMetrics with { AdRemovalTimeMs = adSw.ElapsedMilliseconds };
            
            // Paso 3: Remoción de ruido
            int noiseCount = 0;
            int htmlTagCount = 0;
            int controlCharCount = 0;
            foreach (var pattern in NoisePatterns)
            {
                var matches = pattern.Matches(workingText);
                noiseCount += matches.Count;
                
                // Conteo específico por tipo
                if (pattern.ToString().Contains("<"))
                    htmlTagCount += matches.Count;
                if (pattern.ToString().Contains("x00"))
                    controlCharCount += matches.Count;
                    
                workingText = pattern.Replace(workingText, " ");
            }
            metrics = metrics with 
            { 
                Noise = noiseCount - htmlTagCount - controlCharCount,
                HtmlTags = htmlTagCount,
                UnicodeControlChars = controlCharCount
            };
            
            // Paso 4: Normalización de espacios
            var normSw = Stopwatch.StartNew();
            int whitespaceCount = 0;
            if (config.CollapseWhitespace)
            {
                // Contar espacios redundantes antes de limpiar
                var spaceMatches = WhitespacePattern.Matches(workingText);
                whitespaceCount = spaceMatches.Count;
                
                workingText = WhitespacePattern.Replace(workingText, " ");
                workingText = LineBreakPattern.Replace(workingText, "\n");
                workingText = workingText.Trim();
            }
            normSw.Stop();
            metrics = metrics with { RepeatedWhitespace = whitespaceCount };
            perfMetrics = perfMetrics with { NormalizationTimeMs = normSw.ElapsedMilliseconds };
            
            // Calcular checksum MD5
            var md5Checksum = ComputeMd5(workingText);
            
            var cleanedLength = workingText.Length;
            var qualityScore = originalLength > 0 ? (double)cleanedLength / originalLength : 1.0;
            
            stopwatch.Stop();
            perfMetrics = perfMetrics with 
            { 
                ElapsedMilliseconds = stopwatch.ElapsedMilliseconds,
                MemoryUsedBytes = GC.GetTotalMemory(false) - GC.GetTotalMemory(true)
            };
            
            var result = new CleaningResult
            {
                CleanedText = workingText,
                OriginalLength = originalLength,
                CleanedLength = cleanedLength,
                HasTimestamps = timestampCount > 0,
                TimestampsFormat = timestampsFormat,
                QualityScore = qualityScore,
                Md5Checksum = md5Checksum,
                RemovedElements = metrics,
                PerformanceMetrics = perfMetrics
            };
            
            return Task.FromResult(result);
        }

        /// <summary>
        /// Lee y detecta el tipo de archivo de transcripción
        /// </summary>
        public async Task<TranscriptFileInfo> ReadFileAsync(
            string filePath, 
            CancellationToken cancellationToken = default)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException("Archivo no encontrado", filePath);
            
            var fileInfo = new FileInfo(filePath);
            var extension = Path.GetExtension(filePath).ToLowerInvariant();
            
            var fileType = extension switch
            {
                ".vtt" => TranscriptFileType.Vtt,
                ".srt" => TranscriptFileType.Srt,
                ".txt" => TranscriptFileType.PlainText,
                _ => TranscriptFileType.Unknown
            };
            
            // Detectar encoding
            string encoding = "UTF-8";
            bool isUnicodeNormalized = true;
            
            using var reader = new StreamReader(filePath, detectEncodingFromByteOrderMarks: true);
            var content = await reader.ReadToEndAsync(cancellationToken);
            
            // Verificar si necesita normalización
            if (content != content.Normalize(NormalizationForm.FormC))
            {
                isUnicodeNormalized = false;
            }
            
            return new TranscriptFileInfo
            {
                FilePath = filePath,
                FileType = fileType,
                Encoding = reader.CurrentEncoding.EncodingName,
                FileSizeBytes = fileInfo.Length,
                IsUnicodeNormalized = isUnicodeNormalized
            };
        }

        /// <summary>
        /// Limpia un archivo completo
        /// </summary>
        public async Task<CleaningResult> CleanFileAsync(
            string filePath,
            CleaningConfiguration? config = null,
            CancellationToken cancellationToken = default)
        {
            var fileInfo = await ReadFileAsync(filePath, cancellationToken);
            
            using var reader = new StreamReader(filePath, detectEncodingFromByteOrderMarks: true);
            var content = await reader.ReadToEndAsync(cancellationToken);
            
            return await CleanAsync(content, config, cancellationToken);
        }

        private static string ComputeMd5(string input)
        {
            using var md5 = MD5.Create();
            var inputBytes = Encoding.UTF8.GetBytes(input);
            var hashBytes = md5.ComputeHash(inputBytes);
            return Convert.ToHexString(hashBytes).ToLowerInvariant();
        }

        private static CleaningResult CreateEmptyResult(ProcessingPerformanceMetrics perfMetrics, Stopwatch sw)
        {
            sw.Stop();
            return new CleaningResult
            {
                CleanedText = string.Empty,
                OriginalLength = 0,
                CleanedLength = 0,
                HasTimestamps = false,
                TimestampsFormat = "ND",
                QualityScore = 1.0,
                Md5Checksum = ComputeMd5(string.Empty),
                RemovedElements = new RemovedElementsMetrics(),
                PerformanceMetrics = perfMetrics with { ElapsedMilliseconds = sw.ElapsedMilliseconds }
            };
        }
    }
}
