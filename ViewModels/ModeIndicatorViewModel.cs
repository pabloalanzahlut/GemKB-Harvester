using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.IO;
using System.Text.Json;
using System.Windows.Media;

namespace FinanzasPersonal.ViewModels
{
    public partial class ModeIndicatorViewModel : ObservableObject
    {
        [ObservableProperty]
        private bool _isDemoMode = false;

        [ObservableProperty]
        private string _modeText = "PROD";

        [ObservableProperty]
        private Brush _backgroundColor = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#10b981"));

        [ObservableProperty]
        private Brush _statusColor = Brushes.White;

        [ObservableProperty]
        private Brush _textColor = Brushes.White;

        partial void OnIsDemoModeChanged(bool value)
        {
            UpdateModeDisplay();
            _ = SaveModeMetadataAsync();
        }

        private void UpdateModeDisplay()
        {
            if (IsDemoMode)
            {
                ModeText = "DEMO";
                BackgroundColor = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#f59e0b"));
            }
            else
            {
                ModeText = "PROD";
                BackgroundColor = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#10b981"));
            }
        }

        private async Task SaveModeMetadataAsync()
        {
            try
            {
                var metadataPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "SystemMetadata.json");
                
                if (File.Exists(metadataPath))
                {
                    var metadataJson = await File.ReadAllTextAsync(metadataPath);
                    var metadata = JsonSerializer.Deserialize<SystemMetadata>(metadataJson);
                    
                    if (metadata != null)
                    {
                        metadata.Mode = IsDemoMode ? "DEMO" : "PROD";
                        metadata.LastModified = DateTime.Now;
                        
                        var updatedJson = JsonSerializer.Serialize(metadata, new JsonSerializerOptions { WriteIndented = true });
                        await File.WriteAllTextAsync(metadataPath, updatedJson);
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to save mode metadata: {ex.Message}");
            }
        }

        public void ToggleMode()
        {
            IsDemoMode = !IsDemoMode;
        }
    }

    public class SystemMetadata
    {
        public string Mode { get; set; } = "PROD";
        public string Version { get; set; } = "2.3";
        public DateTime LastModified { get; set; } = DateTime.Now;
    }
}