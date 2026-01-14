using GemKBHarvester.Models;

namespace GemKBHarvester.Core.Interfaces
{
    public interface ISettingsService
    {
        AppSettings Settings { get; }
        void Load();
        void Save();
        void UpdateSettings(AppSettings settings);
    }
}
