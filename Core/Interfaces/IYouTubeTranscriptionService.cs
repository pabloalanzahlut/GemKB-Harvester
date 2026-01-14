using System.Threading.Tasks;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Core.Interfaces
{
    public interface IYouTubeTranscriptionService
    {
        string ExtractVideoId(string url);
        Task<(bool Success, string Title, string Channel, string Duration, string Error)> GetVideoInfoAsync(string url);
        Task<TranscriptionResult> GetTranscriptAsync(string url);
        Task<string> ProcessTranscriptWithSynthLearnProtocolAsync(string transcript, string title);
    }
}