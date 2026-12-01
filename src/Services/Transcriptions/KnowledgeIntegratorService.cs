using KdpMasterSuite.Core.Interfaces;
using KdpMasterSuite.Core.Models;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace KdpMasterSuite.Services.Transcriptions
{
    public class KnowledgeIntegratorService : IKnowledgeIntegratorService
    {
        private readonly IKnowledgeBaseRepository _knowledgeBaseRepository;

        public KnowledgeIntegratorService(IKnowledgeBaseRepository knowledgeBaseRepository)
        {
            _knowledgeBaseRepository = knowledgeBaseRepository;
        }

        public async Task<List<int>> StoreModulesAsync(
            int videoId,
            List<Module> modules,
            int? projectId = null,
            CancellationToken cancellationToken = default)
        {
            var moduleIds = new List<int>();
            
            foreach (var module in modules)
            {
                var metadata = module.GetMetadata();
                metadata.GenerationMode = "LITE"; // or "FULL" based on config
                
                var entry = new KnowledgeEntry
                {
                    ProjectId = projectId,
                    VideoId = videoId,
                    ContentType = "module",
                    Content = module.Content,
                    ChecksumMd5 = null, // Modules don't need checksum
                    ModuleMetadataJson = JsonSerializer.Serialize(metadata)
                };
                
                var id = await _knowledgeBaseRepository.InsertAsync(entry);
                moduleIds.Add(id);
            }
            
            return moduleIds;
        }
    }
}
