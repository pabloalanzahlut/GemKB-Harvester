using KdpMasterSuite.Core.Models;
using KdpMasterSuite.Core.Models.Transcriptions;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace KdpMasterSuite.Core.Interfaces
{
    public interface ITranscriptCleaner
    {
        Task<CleaningResult> CleanAsync(string content, CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// Servicio de búsqueda semántica en base de conocimiento
    /// </summary>
    public interface ISemanticSearchService
    {
        Task<List<SearchResultDto>> SearchAsync(string query, SearchOptionsDto? options = null, CancellationToken cancellationToken = default);
        Task<List<SearchResultDto>> SearchByKeywordsAsync(IEnumerable<string> keywords, SearchOptionsDto? options = null, CancellationToken cancellationToken = default);
        Task<int> RebuildIndexAsync(CancellationToken cancellationToken = default);
        Task<FtsStatisticsDto> GetStatisticsAsync(CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// Servicio de exportación a Excel
    /// </summary>
    public interface IExcelExportService
    {
        Task<ExportResultDto> ExportModulesToExcelAsync(IEnumerable<ModuleMetadata> modules, string outputPath, ExcelExportOptionsDto? options = null, CancellationToken cancellationToken = default);
    }

    // DTOs para interfaces
    public class SearchResultDto
    {
        public int EntryId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public double RelevanceScore { get; set; }
    }

    public class SearchOptionsDto
    {
        public int MaxResults { get; set; } = 20;
    }

    public class FtsStatisticsDto
    {
        public int TotalIndexed { get; set; }
        public bool IsHealthy { get; set; }
    }

    public class ExportResultDto
    {
        public bool Success { get; set; }
        public string FilePath { get; set; } = string.Empty;
        public long FileSize { get; set; }
        public string? ErrorMessage { get; set; }
    }

    public class ExcelExportOptionsDto
    {
        public bool IncludeFullContent { get; set; } = false;
        public bool IncludeKeywordsSheet { get; set; } = true;
    }

    /// <summary>
    /// Servicio de deduplicación usando MD5 con IncrementalHash
    /// 0% falsos positivos garantizados
    /// </summary>
    public interface IDeduplicationService
    {
        /// <summary>
        /// Verifica si el contenido ya existe en la base de conocimiento
        /// </summary>
        Task<bool> IsDuplicateAsync(string content, CancellationToken cancellationToken = default);
        
        /// <summary>
        /// Verifica si un checksum específico ya existe
        /// </summary>
        Task<bool> IsDuplicateChecksumAsync(string checksum, CancellationToken cancellationToken = default);
        
        /// <summary>
        /// Computa MD5 usando IncrementalHash (más seguro y eficiente)
        /// </summary>
        Task<string> ComputeMd5Async(string content, CancellationToken cancellationToken = default);
        
        /// <summary>
        /// Computa MD5 para contenido en streaming (eficiente para archivos grandes)
        /// </summary>
        Task<string> ComputeMd5FromStreamAsync(Stream stream, CancellationToken cancellationToken = default);
        
        /// <summary>
        /// Obtiene el número de duplicados encontrados para un checksum
        /// </summary>
        Task<int> GetDuplicateCountAsync(string checksum, CancellationToken cancellationToken = default);
        
        /// <summary>
        /// Registra un nuevo checksum en el sistema
        /// </summary>
        Task RegisterChecksumAsync(string checksum, int knowledgeEntryId, CancellationToken cancellationToken = default);
    }

    public interface IModuleGenerationService
    {
        Task<ModuleGenerationResult> GenerateModulesAsync(
            string cleanedText, 
            ModuleGenerationConfig config, 
            CancellationToken cancellationToken = default);
    }

    public interface IKnowledgeIntegratorService
    {
        Task<List<int>> StoreModulesAsync(
            int videoId,
            List<Module> modules,
            int? projectId = null,
            CancellationToken cancellationToken = default);
    }

    public interface ITranscriptionOrchestrator
    {
        Task<ProcessingResult> ProcessTranscriptionAsync(
            string content,
            int videoId,
            int? projectId = null,
            string mode = "LITE",
            CancellationToken cancellationToken = default);
    }
}
