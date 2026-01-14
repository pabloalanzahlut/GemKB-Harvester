using System;

namespace GemKBHarvester.Core.Interfaces
{
    public interface IAuditService
    {
        void LogInformation(string message, params object[] args);
        void LogWarning(string message, params object[] args);
        void LogError(string message, Exception? ex = null, params object[] args);
        void LogAudit(string action, string user, string details);
    }
}
