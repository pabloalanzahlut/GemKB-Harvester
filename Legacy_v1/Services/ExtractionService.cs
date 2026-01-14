using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using GemKBHarvester.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace GemKBHarvester.Services
{
    public class ExtractionService : IExtractionService
    {
        private readonly ILogger<ExtractionService> _logger;

        public ExtractionService(ILogger<ExtractionService> logger)
        {
            _logger = logger;
        }

        public async Task<string> ExtractTextAsync(string filePath)
        {
            if (!File.Exists(filePath)) return string.Empty;

            var extension = Path.GetExtension(filePath).ToLowerInvariant();

            try
            {
                switch (extension)
                {
                    case ".txt":
                    case ".json":
                    case ".csv":
                        return await File.ReadAllTextAsync(filePath);
                    
                    case ".pdf":
                        return await ExtractFromPdfAsync(filePath);

                    default:
                        _logger.LogWarning("Unsupported file extension for extraction: {Extension}", extension);
                        return string.Empty;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error extracting text from {FilePath}", filePath);
                return string.Empty;
            }
        }

        public bool CanHandle(string filePath)
        {
            var extension = Path.GetExtension(filePath).ToLowerInvariant();
            return extension == ".txt" || extension == ".pdf" || extension == ".json" || extension == ".csv";
        }

        private async Task<string> ExtractFromPdfAsync(string filePath)
        {
            return await Task.Run(() =>
            {
                try
                {
                    _logger.LogInformation("Extracting text from PDF: {FilePath}", filePath);
                    using var pdf = UglyToad.PdfPig.PdfDocument.Open(filePath);
                    var text = new StringBuilder();
                    foreach (var page in pdf.GetPages())
                    {
                        text.Append(page.Text);
                        text.AppendLine();
                    }
                    return text.ToString();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to extract text from PDF: {FilePath}", filePath);
                    return $"[Error extracting PDF: {ex.Message}]";
                }
            });
        }
    }
}
