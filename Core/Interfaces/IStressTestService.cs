using System.Threading.Tasks;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Core.Interfaces
{
    public interface IStressTestService
    {
        Task<StressTestResult> RunStressTestAsync();
    }
}
