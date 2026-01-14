using System.Threading.Tasks;

namespace FinanzasPersonal.Core.Interfaces
{
    public interface IDatabaseMaintenanceService
    {
        Task PerformMaintenanceAsync();
    }
}