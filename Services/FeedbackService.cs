using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using FinanzasPersonal.Core.Interfaces;

namespace FinanzasPersonal.Services
{
    public class FeedbackService : IFeedbackService
    {
        private readonly string _feedbackPath;

        public FeedbackService()
        {
            _feedbackPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "feedback");
            Directory.CreateDirectory(_feedbackPath);
        }

        public async Task SubmitFeedbackAsync(string feedbackType, string message, string email)
        {
            var feedback = new
            {
                Id = Guid.NewGuid(),
                Timestamp = DateTime.Now,
                Type = feedbackType,
                Message = message,
                Contact = email,
                SystemInfo = GetSystemInfo()
            };

            string filename = $"feedback_{DateTime.Now:yyyyMMdd_HHmmss}_{feedback.Id}.json";
            string json = JsonSerializer.Serialize(feedback, new JsonSerializerOptions { WriteIndented = true });
            
            await File.WriteAllTextAsync(Path.Combine(_feedbackPath, filename), json);
        }

        private string GetSystemInfo()
        {
            return $"OS: {Environment.OSVersion}, .NET: {Environment.Version}, App: v2.1.0";
        }
    }
}