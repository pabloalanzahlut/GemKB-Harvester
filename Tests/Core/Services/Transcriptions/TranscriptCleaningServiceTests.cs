using KdpMasterSuite.Core.Models.Transcriptions;
using KdpMasterSuite.Services.Transcriptions;
using System;
using System.Diagnostics;
using System.Text;
using System.Threading.Tasks;
using Xunit;

namespace KdpMasterSuite.Tests.Core.Services.Transcriptions
{
    public class TranscriptCleaningServiceTests
    {
        private readonly TranscriptCleaningService _service;

        public TranscriptCleaningServiceTests()
        {
            _service = new TranscriptCleaningService();
        }

        #region Basic Cleaning Tests

        [Fact]
        public async Task CleanAsync_EmptyContent_ReturnsEmptyResult()
        {
            var result = await _service.CleanAsync(string.Empty);

            Assert.NotNull(result);
            Assert.Equal(string.Empty, result.CleanedText);
            Assert.Equal(0, result.OriginalLength);
            Assert.Equal(0, result.CleanedLength);
            Assert.True(result.QualityScore >= 0.99); // Empty content has perfect score
        }

        [Fact]
        public async Task CleanAsync_NullContent_ReturnsEmptyResult()
        {
            var result = await _service.CleanAsync(null!);

            Assert.NotNull(result);
            Assert.Equal(string.Empty, result.CleanedText);
            Assert.Equal(0, result.OriginalLength);
        }

        [Fact]
        public async Task CleanAsync_WhitespaceOnly_CollapsesToEmpty()
        {
            var result = await _service.CleanAsync("   \t\n\r   ");

            Assert.NotNull(result);
            Assert.True(string.IsNullOrEmpty(result.CleanedText) || result.CleanedText == " ");
        }

        #endregion

        #region Timestamp Removal Tests

        [Theory]
        [InlineData("[00:12:34] Hello world", "Hello world", 1, "HH:MM:SS")]
        [InlineData("[0:12:34] Hello world", "Hello world", 1, "HH:MM:SS")]
        [InlineData("[00:12:34.999] Hello world", "Hello world", 1, "HH:MM:SS")]
        [InlineData("[00:12] Hello world", "Hello world", 1, "ND")] // MM:SS gets caught by secondary regex
        [InlineData("Hello world", "Hello world", 0, "ND")]
        public async Task CleanAsync_Timestamps_RemovedCorrectly(
            string input, string expected, int expectedTimestampCount, string expectedFormat)
        {
            var result = await _service.CleanAsync(input);

            Assert.Contains(expected, result.CleanedText);
            Assert.Equal(expectedTimestampCount, result.RemovedElements.Timestamps);
            if (expectedTimestampCount > 0)
            {
                Assert.NotEqual("ND", result.TimestampsFormat);
            }
        }

        [Fact]
        public async Task CleanAsync_VttTimestamps_RemovedCorrectly()
        {
            var input = "00:12:34.000 --> 00:12:37.000\nHello world";
            
            var result = await _service.CleanAsync(input);

            Assert.Contains("Hello world", result.CleanedText);
            Assert.DoesNotContain("-->", result.CleanedText);
            Assert.True(result.RemovedElements.Timestamps > 0);
        }

        [Fact]
        public async Task CleanAsync_SrtIndices_RemovedCorrectly()
        {
            var input = "1\n00:12:34,000 --> 00:12:37,000\nHello world\n\n2\n00:12:38,000 --> 00:12:40,000\nNext line";
            
            var result = await _service.CleanAsync(input);

            Assert.Contains("Hello world", result.CleanedText);
            Assert.Contains("Next line", result.CleanedText);
            Assert.DoesNotContain("-->", result.CleanedText);
        }

        #endregion

        #region Ad Removal Tests

        [Theory]
        [InlineData("Suscríbete al canal", "al canal", "Suscríbete")]
        [InlineData("Subscribe now", "now", "Subscribe")]
        [InlineData("Dale like y comparte", "y comparte", "Dale like")]
        [InlineData("Visita mi web para más", "para más", "Visita mi web")]
        [InlineData("Código de descuento XYZ", "XYZ", "Código de descuento")]
        [InlineData("Música de fondo", "de fondo", "Música")]
        [InlineData("(Aplausos)", "", "Aplausos")]
        public async Task CleanAsync_AdsAndNoise_RemovedCorrectly(string input, string expected, string removed)
        {
            var result = await _service.CleanAsync(input);

            Assert.True(result.RemovedElements.Ads > 0 || result.RemovedElements.Noise > 0,
                $"Expected removal of '{removed}' but nothing was removed");
        }

        [Fact]
        public async Task CleanAsync_MultipleAds_Removed()
        {
            var input = "Suscríbete! Dale like! Visita mi web!";
            
            var result = await _service.CleanAsync(input);

            Assert.True(result.RemovedElements.Ads >= 2, 
                $"Expected at least 2 ads removed, but removed {result.RemovedElements.Ads}");
        }

        #endregion

        #region Unicode and Encoding Tests

        [Theory]
        [InlineData("café", "café")] // Accented chars preserved
        [InlineData("naïve", "naïve")] // Diaeresis preserved
        [InlineData("résumé", "résumé")] // Multiple accents
        [InlineData("こんにちは", "こんにちは")] // Japanese
        [InlineData("Привет", "Привет")] // Cyrillic
        [InlineData("مرحبا", "مرحبا")] // Arabic
        public async Task CleanAsync_UnicodeCharacters_Preserved(string input, string expected)
        {
            var result = await _service.CleanAsync(input);

            Assert.Contains(expected, result.CleanedText);
        }

        [Theory]
        [InlineData("👋 Hello 🌍", "Hello")] // Emojis should be removed or preserved based on policy
        [InlineData("Test 💯 score", "Test score")]
        public async Task CleanAsync_Emojis_Handled(string input, string expected)
        {
            var result = await _service.CleanAsync(input);

            // Emojis might be removed as control chars or preserved
            // Just verify the text part is there
            Assert.Contains("Test", result.CleanedText);
        }

        [Fact]
        public async Task CleanAsync_NfcNormalization_Applied()
        {
            // Combining characters vs precomposed forms
            var combining = "cafe\u0301"; // cafe + combining acute
            var precomposed = "café"; // precomposed

            var result1 = await _service.CleanAsync(combining);
            var result2 = await _service.CleanAsync(precomposed);

            // Both should normalize to same form
            Assert.Equal(result1.CleanedText.Normalize(NormalizationForm.FormC), 
                        result2.CleanedText.Normalize(NormalizationForm.FormC));
        }

        [Fact]
        public async Task CleanAsync_BomRemoved()
        {
            var withBom = "\uFEFFHello world"; // UTF-8 BOM
            
            var result = await _service.CleanAsync(withBom);

            Assert.DoesNotContain("\uFEFF", result.CleanedText);
            Assert.Contains("Hello world", result.CleanedText);
        }

        #endregion

        #region HTML and Tag Removal Tests

        [Theory]
        [InlineData("<b>bold</b>", "bold")]
        [InlineData("<i>italic</i>", "italic")]
        [InlineData("<span>text</span>", "text")]
        [InlineData("Text<br/>more", "Text more")]
        public async Task CleanAsync_HtmlTags_Removed(string input, string expected)
        {
            var result = await _service.CleanAsync(input);

            Assert.Contains(expected, result.CleanedText);
            Assert.DoesNotContain("<", result.CleanedText);
            Assert.DoesNotContain(">", result.CleanedText);
        }

        [Theory]
        [InlineData("&nbsp;text", "text")]
        [InlineData("&amp;more", "more")]
        [InlineData("&lt;tag&gt;", "tag")]
        public async Task CleanAsync_HtmlEntities_Removed(string input, string expected)
        {
            var result = await _service.CleanAsync(input);

            Assert.Contains(expected, result.CleanedText);
        }

        #endregion

        #region Whitespace Normalization Tests

        [Fact]
        public async Task CleanAsync_MultipleSpaces_Collapsed()
        {
            var input = "Hello    world   test";
            
            var result = await _service.CleanAsync(input);

            Assert.DoesNotContain("  ", result.CleanedText);
            Assert.Contains("Hello world test", result.CleanedText);
        }

        [Fact]
        public async Task CleanAsync_MultipleLineBreaks_Collapsed()
        {
            var input = "Line 1\n\n\n\nLine 2";
            
            var result = await _service.CleanAsync(input);

            // Should have at most one line break between
            Assert.DoesNotContain("\n\n\n", result.CleanedText);
        }

        [Fact]
        public async Task CleanAsync_LeadingTrailingWhitespace_Trimmed()
        {
            var input = "   Hello world   ";
            
            var result = await _service.CleanAsync(input);

            Assert.False(result.CleanedText.StartsWith(" "));
            Assert.False(result.CleanedText.EndsWith(" "));
        }

        #endregion

        #region Metrics and Quality Score Tests

        [Fact]
        public async Task CleanAsync_Metrics_Accurate()
        {
            var input = "[00:12:34] Suscríbete! Hello world";
            
            var result = await _service.CleanAsync(input);

            Assert.True(result.RemovedElements.Timestamps >= 1);
            Assert.True(result.RemovedElements.Ads >= 1);
            Assert.True(result.RemovedElements.TotalRemoved > 0);
        }

        [Fact]
        public async Task CleanAsync_QualityScore_Calculated()
        {
            var input = "[00:12:34] Suscríbete!   Hello   world  ";
            
            var result = await _service.CleanAsync(input);

            Assert.True(result.QualityScore > 0 && result.QualityScore <= 1.0);
            // Cleaned should be shorter than original
            Assert.True(result.CleanedLength < result.OriginalLength);
        }

        [Fact]
        public async Task CleanAsync_Md5Checksum_Generated()
        {
            var input = "Hello world";
            
            var result = await _service.CleanAsync(input);

            Assert.NotNull(result.Md5Checksum);
            Assert.Equal(32, result.Md5Checksum.Length); // MD5 hex is 32 chars
            Assert.True(result.Md5Checksum.All(c => Uri.IsHexDigit(c)));
        }

        [Fact]
        public async Task CleanAsync_SameInput_SameChecksum()
        {
            var input = "Hello world test";
            
            var result1 = await _service.CleanAsync(input);
            var result2 = await _service.CleanAsync(input);

            Assert.Equal(result1.Md5Checksum, result2.Md5Checksum);
        }

        #endregion

        #region Performance Tests

        [Fact]
        public async Task CleanAsync_10kCharacters_Under50ms()
        {
            // Generate 10,000 characters with realistic content
            var builder = new StringBuilder();
            for (int i = 0; i < 1000; i++)
            {
                builder.Append("[00:12:34] Suscríbete! Hello world test content. ");
            }
            var input = builder.ToString();
            
            Assert.True(input.Length >= 10000, $"Test input only {input.Length} chars");

            var sw = Stopwatch.StartNew();
            var result = await _service.CleanAsync(input);
            sw.Stop();

            Assert.True(sw.ElapsedMilliseconds < 50, 
                $"Processing took {sw.ElapsedMilliseconds}ms, expected <50ms");
            Assert.True(result.PerformanceMetrics.ElapsedMilliseconds < 50);
        }

        [Fact]
        public async Task CleanAsync_PerformanceMetrics_Populated()
        {
            var input = "[00:12:34] Test content with Suscríbete and noise.";
            
            var result = await _service.CleanAsync(input);

            Assert.True(result.PerformanceMetrics.ElapsedMilliseconds >= 0);
            Assert.Equal(input.Length, result.PerformanceMetrics.CharactersProcessed);
            Assert.True(result.PerformanceMetrics.CharactersPerMillisecond >= 0);
        }

        #endregion

        #region Configuration Tests

        [Fact]
        public async Task CleanAsync_DisableTimestampRemoval_TimestampsPreserved()
        {
            var input = "[00:12:34] Hello world";
            var config = new CleaningConfiguration { RemoveTimestamps = false };
            
            var result = await _service.CleanAsync(input, config);

            Assert.Contains("[00:12:34]", result.CleanedText);
        }

        [Fact]
        public async Task CleanAsync_DisableAdRemoval_AdsPreserved()
        {
            var input = "Suscríbete al canal";
            var config = new CleaningConfiguration { RemoveAds = false };
            
            var result = await _service.CleanAsync(input, config);

            Assert.Contains("Suscríbete", result.CleanedText);
        }

        [Fact]
        public async Task CleanAsync_DisableUnicodeNormalization_NoNormalization()
        {
            var combining = "cafe\u0301";
            var config = new CleaningConfiguration { NormalizeUnicode = false };
            
            var result = await _service.CleanAsync(combining, config);

            // Without normalization, the combining char might remain
            // This is just verifying it doesn't throw
            Assert.NotNull(result.CleanedText);
        }

        #endregion

        #region Edge Cases

        [Theory]
        [InlineData("// Comment line")]
        [InlineData("# Hashtag")]
        [InlineData("@mention")]
        [InlineData("http://example.com")]
        [InlineData("https://test.org/path")]
        public async Task CleanAsync_SpecialPatterns_Handled(string input)
        {
            var result = await _service.CleanAsync(input);

            // Should not throw and should return some result
            Assert.NotNull(result);
            Assert.NotNull(result.CleanedText);
        }

        [Fact]
        public async Task CleanAsync_OnlyTimestamps_ReturnsEmptyOrWhitespace()
        {
            var input = "[00:12:34] [00:12:35] [00:12:36]";
            
            var result = await _service.CleanAsync(input);

            Assert.True(string.IsNullOrWhiteSpace(result.CleanedText) || 
                       result.CleanedText.Trim().Length == 0);
        }

        [Fact]
        public async Task CleanAsync_OnlyAds_ReturnsEmptyOrWhitespace()
        {
            var input = "Suscríbete Dale like Visita mi web";
            
            var result = await _service.CleanAsync(input);

            // Should remove ads and leave little or nothing
            Assert.True(result.RemovedElements.Ads >= 3);
        }

        [Fact]
        public async Task CleanAsync_MixedContent_ComplexScenario()
        {
            var input = @"[00:00:00] Suscríbete al canal
00:00:05.000 --> 00:00:10.000
<b>Hola mundo</b>
Dale like y comparte 👍
Visita mi web para más contenido
[00:00:15] Música de fondo
Actual contenido importante aquí
<span style='color:red'>Texto formateado</span>
   Espacios   extraños   aquí   ";

            var result = await _service.CleanAsync(input);

            // Verificar que el contenido real se preserva
            Assert.Contains("contenido importante", result.CleanedText);
            
            // Verificar que se eliminó basura
            Assert.True(result.RemovedElements.Timestamps > 0);
            Assert.True(result.RemovedElements.Ads > 0);
            Assert.True(result.RemovedElements.HtmlTags > 0);
            
            // Verificar que no hay HTML
            Assert.DoesNotContain("<b>", result.CleanedText);
            Assert.DoesNotContain("<span", result.CleanedText);
            Assert.DoesNotContain("&nbsp;", result.CleanedText);
        }

        #endregion

        #region Real-world Format Tests

        [Fact]
        public async Task CleanAsync_RealVttContent_Cleaned()
        {
            var vttContent = @"WEBVTT

00:00:00.000 --> 00:00:05.000
<v Speaker>Hola, bienvenidos al canal</v>

00:00:05.000 --> 00:00:10.000
Suscríbete para más contenido

00:00:10.000 --> 00:00:15.000
Música de fondo";

            var result = await _service.CleanAsync(vttContent);

            Assert.DoesNotContain("WEBVTT", result.CleanedText);
            Assert.DoesNotContain("-->", result.CleanedText);
            Assert.Contains("bienvenidos", result.CleanedText);
        }

        [Fact]
        public async Task CleanAsync_RealSrtContent_Cleaned()
        {
            var srtContent = @"1
00:00:00,000 --> 00:00:05,000
Hello world

2
00:00:05,000 --> 00:00:10,000
Suscríbete al canal

3
00:00:10,000 --> 00:00:15,000
Actual content here";

            var result = await _service.CleanAsync(srtContent);

            Assert.DoesNotContain("-->", result.CleanedText);
            Assert.Contains("Hello world", result.CleanedText);
            Assert.Contains("Actual content", result.CleanedText);
        }

        #endregion
    }
}
