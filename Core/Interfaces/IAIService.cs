using System.Threading.Tasks;

namespace FinanzasPersonal.Core.Interfaces
{
    public interface IAIService
    {
        Task<bool> IsOllamaRunningAsync();
    }
}