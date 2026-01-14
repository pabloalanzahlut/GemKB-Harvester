using System.Threading.Tasks;
using FinanzasPersonal.Core.Interfaces;
using System;

namespace FinanzasPersonal.Services
{
    public class AuditService : IAuditService
    {
        public Task LogOperationalEventAsync(string eventName, string details) => Task.CompletedTask;
        public Task LogSecurityEventAsync(string eventName, string details, string user = "System") => Task.CompletedTask;
    }

    // Los stubs para MonitoringService y KnowledgeEngine se han eliminado para evitar conflictos.
}