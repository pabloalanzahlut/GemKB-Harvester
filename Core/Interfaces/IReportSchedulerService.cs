using System.Threading.Tasks;

namespace FinanzasPersonal.Core.Interfaces
{
    public interface IReportSchedulerService
    {
        Task StartSchedulerAsync();
        Task GenerateMonthlyReportAsync();
    }
}
