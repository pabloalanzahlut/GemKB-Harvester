using System;
using System.IO;
using System.Text.Json;
using GemKBHarvester.Core.Interfaces;
using GemKBHarvester.Models;

namespace GemKBHarvester.Infrastructure.Configuration
{
    public class SettingsService : ISettingsService
    {
        private const string SettingsPath = "settings.json";
        private static readonly JsonSerializerOptions _options = new()
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        public AppSettings Settings { get; private set; } = new();

        public SettingsService()
        {
            Load();
        }

        public void Load()
        {
            try
            {
                if (!File.Exists(SettingsPath))
                {
                    Settings = new AppSettings();
                    Save();
                    return;
                }

                string json = File.ReadAllText(SettingsPath);
                Settings = JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
            }
            catch (Exception)
            {
                Settings = new AppSettings();
            }
        }

        public void Save()
        {
            try
            {
                string json = JsonSerializer.Serialize(Settings, _options);
                File.WriteAllText(SettingsPath, json, System.Text.Encoding.UTF8);
            }
            catch (Exception)
            {
                // In a real app, we might want to log this, but at this stage we just fail silently or handle it
            }
        }

        public void UpdateSettings(AppSettings settings)
        {
            Settings = settings;
            Save();
        }
    }
}
