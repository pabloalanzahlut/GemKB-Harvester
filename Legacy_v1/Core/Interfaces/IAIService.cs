using System.Threading.Tasks;

namespace GemKBHarvester.Core.Interfaces
{
    public interface IAIService
    {
        Task<string> ProcessPromptAsync(string prompt, string model = "llama3");
        Task<string> AnalyzeTransactionAsync(string description, decimal amount);
        Task<bool> IsOllamaRunningAsync();
    }
}
