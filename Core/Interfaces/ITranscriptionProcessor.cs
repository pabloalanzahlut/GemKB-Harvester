using System.Threading.Tasks;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Core.Interfaces
{
    public interface ITranscriptionProcessor
    {
        Task<string> CleanTranscriptionAsync(string rawText);
        Task<string> CleanTranscriptionAsync(string rawText, bool optimize);
        Task<KbEntry> BuildKbEntryAsync(string cleanedText, string domain, string sourcePath);
        Task<KbEntry> BuildKbEntryAsync(string cleanedText, string domain, string sourcePath, bool secureMode);
        Task<bool> ValidateTranscriptionAsync(string rawText);
    }
}