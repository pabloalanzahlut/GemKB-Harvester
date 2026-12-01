using KdpMasterSuite.Core.Interfaces;
using KdpMasterSuite.Core.Models;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace KdpMasterSuite.Services.Transcriptions
{
    public class TranscriptCleaner : ITranscriptCleaner
    {
        public Task<CleaningResult> CleanAsync(string content, CancellationToken cancellationToken = default)
        {
            var originalLength = content.Length;
            
            // Remove timestamps like [00:12:34] or [1:23:45]
            var timestampPattern = @"\[\d{1,2}:\d{2}:\d{2}\]";
            var timestamps = Regex.Matches(content, timestampPattern);
            var timestampCount = timestamps.Count;
            var cleaned = Regex.Replace(content, timestampPattern, " ");
            
            // Remove common ads/marketing tokens (case-insensitive)
            var adKeywords = new[] { "Suscríbete", "Suscribete", "Subscribe", "Like", "Ad", "Advert", "Publicidad", "Anuncio", "Promo" };
            var adCount = 0;
            foreach (var keyword in adKeywords)
            {
                var pattern = $@"(?i)\b{keyword}\b";
                var matches = Regex.Matches(cleaned, pattern);
                adCount += matches.Count;
                cleaned = Regex.Replace(cleaned, pattern, " ");
            }
            
            // Normalize whitespace
            cleaned = Regex.Replace(cleaned, @"\s+", " ").Trim();
            
            var cleanedLength = cleaned.Length;
            var qualityScore = originalLength > 0 ? (double)cleanedLength / originalLength : 0;
            var md5Checksum = ComputeMd5(cleaned);
            
            var result = new CleaningResult
            {
                CleanedText = cleaned,
                OriginalLength = originalLength,
                CleanedLength = cleanedLength,
                HasTimestamps = timestampCount > 0,
                TimestampsFormat = timestampCount > 0 ? "HH:MM:SS" : "ND",
                QualityScore = qualityScore,
                Md5Checksum = md5Checksum,
                RemovedElements = new System.Collections.Generic.Dictionary<string, int>
                {
                    { "timestamps", timestampCount },
                    { "ads", adCount },
                    { "noise", 0 }
                }
            };
            
            return Task.FromResult(result);
        }
        
        private string ComputeMd5(string input)
        {
            using var md5 = MD5.Create();
            var inputBytes = Encoding.UTF8.GetBytes(input);
            var hashBytes = md5.ComputeHash(inputBytes);
            return Convert.ToHexString(hashBytes).ToLowerInvariant();
        }
    }
}
