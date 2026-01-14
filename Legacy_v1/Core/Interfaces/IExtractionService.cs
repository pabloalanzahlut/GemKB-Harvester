using System.Threading.Tasks;

namespace GemKBHarvester.Core.Interfaces
{
    public interface IExtractionService
    {
        Task<string> ExtractTextAsync(string filePath);
        bool CanHandle(string filePath);
    }
}
