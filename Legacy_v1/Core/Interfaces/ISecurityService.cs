using System.Threading.Tasks;

namespace GemKBHarvester.Core.Interfaces
{
    public interface ISecurityService
    {
        Task<string> ExecutePanicAsync();
        Task<bool> PerformDataWipeAsync();
    }
}
