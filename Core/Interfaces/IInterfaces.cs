using System.Threading.Tasks;
using System.Collections.Generic;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Core.Interfaces
{
    public interface IAuditService
    {
        Task LogOperationalEventAsync(string eventName, string details);
        Task LogSecurityEventAsync(string eventName, string details, string user = "System");
    }

    public interface IKnowledgeEngine
    {
        Task<string> QueryAsync(string query, string domain);
    }
}