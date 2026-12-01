using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FinanzasPersonal.Models;
using FinanzasPersonal.Services;
using FinanzasPersonal.Core.Infrastructure;
using Microsoft.Win32;
using System;
using System.IO;
using System.Windows;
using AppSettingsService = FinanzasPersonal.Core.Infrastructure.SettingsService;

namespace FinanzasPersonal.Core.ViewModels
{
    /// <summary>
    /// F-05: Minimalista Settings ViewModel with AES-256-GCM API Key Management
    /// </summary>
    public partial class SettingsViewModel : ObservableObject
    {
        private readonly EncryptionService _encryptionService;
        
        [ObservableProperty]
        private AppSettings _settings;

        // F-05: API Key Input (not stored in settings directly, encrypted separately)
        [ObservableProperty]
        private string _apiKeyInput = "";

        public SettingsViewModel()
        {
            // Initialize encryption service with machine-specific key
            string machineKey = GetMachineSpecificKey();
            _encryptionService = new EncryptionService(machineKey);
            
            _settings = new AppSettings();
            LoadSettings();
        }

        /// <summary>
        /// Generate a machine-specific encryption key
        /// </summary>
        private string GetMachineSpecificKey()
        {
            // Combine machine name and user name for a unique but reproducible key
            string baseKey = $"{Environment.MachineName}-{Environment.UserName}-FinanzasPersonal-v2";
            
            // Add some additional entropy
            using (var sha256 = System.Security.Cryptography.SHA256.Create())
            {
                var hash = sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(baseKey));
                return Convert.ToBase64String(hash);
            }
        }

        public void LoadSettings()
        {
            try 
            { 
                Settings = AppSettingsService.LoadSettings();
                
                // Ensure sub-objects exist
                Settings.Ui ??= new UiSettings();
                Settings.Monitoring ??= new MonitoringSettings();
                Settings.ApiKeys ??= new ApiKeySettings();
                Settings.Processing ??= new ProcessingSettings();
                Settings.Ai ??= new AiSettings();
            }
            catch 
            { 
                Settings = new AppSettings();
            }
        }

        // ============================================
        // F-05: API Key Management (AES-256-GCM)
        // ============================================
        
        [RelayCommand]
        private void SaveApiKey()
        {
            if (string.IsNullOrWhiteSpace(ApiKeyInput))
            {
                System.Windows.MessageBox.Show("Ingresa una API key válida", "Validación", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                // Encrypt the API key using AES-256-GCM
                string encryptedKey = _encryptionService.Encrypt(ApiKeyInput);
                
                Settings.ApiKeys.EncryptedApiKey = encryptedKey;
                Settings.ApiKeys.HasStoredKey = true;
                Settings.ApiKeys.LastUpdated = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                
                // Save settings
                AppSettingsService.SaveSettings(Settings);
                
                // Clear the input for security
                ApiKeyInput = "";
                
                System.Windows.MessageBox.Show("API key encriptada y guardada correctamente.", "Éxito", 
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Error al guardar API key: {ex.Message}", "Error", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        [RelayCommand]
        private void DeleteApiKey()
        {
            var result = System.Windows.MessageBox.Show(
                "¿Eliminar la API key almacenada? Esta acción no se puede deshacer.",
                "Confirmar",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    Settings.ApiKeys.EncryptedApiKey = string.Empty;
                    Settings.ApiKeys.HasStoredKey = false;
                    Settings.ApiKeys.LastUpdated = string.Empty;
                    
                    AppSettingsService.SaveSettings(Settings);
                    
                    System.Windows.MessageBox.Show("API key eliminada correctamente.", "Éxito", 
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    System.Windows.MessageBox.Show($"Error al eliminar API key: {ex.Message}", "Error", 
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        /// <summary>
        /// Retrieve and decrypt the stored API key
        /// </summary>
        public string? GetDecryptedApiKey()
        {
            if (!Settings.ApiKeys.HasStoredKey || string.IsNullOrEmpty(Settings.ApiKeys.EncryptedApiKey))
                return null;

            try
            {
                string decrypted = _encryptionService.Decrypt(Settings.ApiKeys.EncryptedApiKey);
                
                // Check if decryption failed
                if (decrypted.StartsWith("Error:"))
                    return null;
                    
                return decrypted;
            }
            catch
            {
                return null;
            }
        }

        // ============================================
        // F-05: Folder Browsing
        // ============================================
        
        [RelayCommand]
        private void BrowseInputFolder()
        {
            using (var dialog = new FolderBrowserDialog())
            {
                dialog.Description = "Selecciona la carpeta de entrada para transcripciones";
                dialog.SelectedPath = Settings.Processing.InputFolder;
                
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    Settings.Processing.InputFolder = dialog.SelectedPath;
                    OnPropertyChanged(nameof(Settings));
                }
            }
        }

        [RelayCommand]
        private void BrowseOutputFolder()
        {
            using (var dialog = new FolderBrowserDialog())
            {
                dialog.Description = "Selecciona la carpeta de salida para resultados";
                dialog.SelectedPath = Settings.Processing.OutputFolder;
                
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    Settings.Processing.OutputFolder = dialog.SelectedPath;
                    OnPropertyChanged(nameof(Settings));
                }
            }
        }

        // ============================================
        // Save Settings
        // ============================================
        
        [RelayCommand]
        public void Save()
        {
            try
            {
                // Ensure all required sub-objects exist before saving
                Settings.Ui ??= new UiSettings();
                Settings.Monitoring ??= new MonitoringSettings();
                Settings.ApiKeys ??= new ApiKeySettings();
                Settings.Processing ??= new ProcessingSettings();
                Settings.Ai ??= new AiSettings();
                
                AppSettingsService.SaveSettings(Settings);
                
                System.Windows.MessageBox.Show(
                    "Configuración guardada correctamente. Algunos cambios pueden requerir reiniciar la aplicación.", 
                    "Configuración", 
                    MessageBoxButton.OK, 
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show(
                    $"Error al guardar configuración: {ex.Message}", 
                    "Error", 
                    MessageBoxButton.OK, 
                    MessageBoxImage.Error);
            }
        }
    }
}
