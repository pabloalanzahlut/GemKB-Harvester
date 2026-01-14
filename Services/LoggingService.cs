using Serilog;

namespace GemKBHarvester.Services
{
    public static class LoggingService
    {
        public static void LogInfo(string message)
        {
            Log.Information(message);
        }
    }
}