using KdpMasterSuite.Core.Interfaces;
using KdpMasterSuite.Core.Models;
using Microsoft.Extensions.Logging;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace KdpMasterSuite.Services.Transcriptions
{
    public class TranscriptionOrchestrator : ITranscriptionOrchestrator
    {
        private readonly ITranscriptCleaner _cleaner;
        private readonly IDeduplicationService _dedupService;
        private readonly IModuleGenerationService _moduleGenerator;
        private readonly IKnowledgeIntegratorService _knowledgeIntegrator;
        private readonly ILogger<TranscriptionOrchestrator> _logger;

        public TranscriptionOrchestrator(
            ITranscriptCleaner cleaner,
            IDeduplicationService dedupService,
            IModuleGenerationService moduleGenerator,
            IKnowledgeIntegratorService knowledgeIntegrator,
            ILogger<TranscriptionOrchestrator> logger)
        {
            _cleaner = cleaner;
            _dedupService = dedupService;
            _moduleGenerator = moduleGenerator;
            _knowledgeIntegrator = knowledgeIntegrator;
            _logger = logger;
        }

        public async Task<ProcessingResult> ProcessTranscriptionAsync(
            string content,
            int videoId,
            int? projectId = null,
            string mode = "LITE",
            CancellationToken cancellationToken = default)
        {
            try
            {
                _logger.LogInformation("Processing transcription for video {VideoId}", videoId);

                // Step 1: Clean the transcription
                var cleaningResult = await _cleaner.CleanAsync(content, cancellationToken);
                _logger.LogDebug("Cleaned transcription. Original: {OriginalLength}, Cleaned: {CleanedLength}",
                    cleaningResult.OriginalLength, cleaningResult.CleanedLength);

                // Step 2: Check for duplicates
                var isDuplicate = await _dedupService.IsDuplicateAsync(cleaningResult.CleanedText, cancellationToken);
                if (isDuplicate)
                {
                    _logger.LogWarning("Duplicate content detected for video {VideoId}", videoId);
                    return new ProcessingResult
                    {
                        Success = false,
                        Status = "duplicate",
                        VideoId = videoId,
                        Md5Checksum = cleaningResult.Md5Checksum
                    };
                }

                // Step 3: Generate modules
                var config = new ModuleGenerationConfig
                {
                    Mode = mode,
                    Language = "es",
                    MinWordThreshold = 1500,
                    MaxModules = 10
                };

                var generationResult = await _moduleGenerator.GenerateModulesAsync(
                    cleaningResult.CleanedText, config, cancellationToken);

                _logger.LogInformation("Generated {ModuleCount} modules for video {VideoId}",
                    generationResult.Modules.Count, videoId);

                // Step 4: Store modules in Knowledge Base
                var moduleIds = await _knowledgeIntegrator.StoreModulesAsync(
                    videoId, generationResult.Modules, projectId, cancellationToken);

                _logger.LogInformation("Stored {Count} modules in Knowledge Base for video {VideoId}",
                    moduleIds.Count, videoId);

                return new ProcessingResult
                {
                    Success = true,
                    Status = "success",
                    VideoId = videoId,
                    ProjectId = projectId,
                    ModuleIds = moduleIds,
                    ModulesGenerated = generationResult.Modules,
                    Md5Checksum = cleaningResult.Md5Checksum
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing transcription for video {VideoId}", videoId);
                return new ProcessingResult
                {
                    Success = false,
                    Status = "error",
                    VideoId = videoId,
                    ProjectId = projectId,
                    ErrorMessage = ex.Message
                };
            }
        }
    }
}
