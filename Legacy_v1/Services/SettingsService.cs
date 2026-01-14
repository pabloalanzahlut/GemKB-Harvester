using System.IO;
using System.Text.Json;
using GemKBHarvester.Models;

namespace GemKBHarvester.Services
{
    public static class SettingsService
    {
        private static readonly string SettingsPath = "settings.json";
        private static readonly JsonSerializerOptions _options = new()
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        public static AppSettings LoadSettings()
        {
            if (!File.Exists(SettingsPath))
            {
                var defaultSettings = new AppSettings();
                SaveSettings(defaultSettings);
                return defaultSettings;
            }

            string json = File.ReadAllText(SettingsPath);
            return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
        }

        public static void SaveSettings(AppSettings settings)
        {
            string json = JsonSerializer.Serialize(settings, _options);
            File.WriteAllText(SettingsPath, json, System.Text.Encoding.UTF8);
        }
    }
}