using System.Threading.Tasks;

namespace FinanzasPersonal.Services
{
    public interface IAuditService
    {
        Task LogSecurityEventAsync(string eventType, string details, string user = "System");
        Task LogOperationalEventAsync(string eventType, string details);
    }
}