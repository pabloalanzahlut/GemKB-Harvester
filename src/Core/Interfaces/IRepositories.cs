using KdpMasterSuite.Core.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace KdpMasterSuite.Core.Interfaces
{
    public interface IKnowledgeBaseRepository
    {
        Task<int> InsertAsync(KnowledgeEntry entry);
        Task<KnowledgeEntry?> GetByIdAsync(int id);
        Task<IEnumerable<KnowledgeEntry>> GetByVideoIdAsync(int videoId);
        Task<IEnumerable<KnowledgeEntry>> GetByChecksumAsync(string checksum);
        Task<bool> ExistsByChecksumAsync(string checksum);
        Task<IEnumerable<KnowledgeEntry>> GetAllModulesAsync();
    }

    public interface ITranscriptionRepository
    {
        Task<IEnumerable<KnowledgeEntry>> GetTranscriptionsByVideoAsync(int videoId);
        Task<int> InsertTranscriptionAsync(int videoId, int? projectId, string content, string checksum);
    }
}
