using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FinanzasPersonal.Models;
using FinanzasPersonal.Core.Infrastructure;
using System.Windows;
using System;
using System.Linq;
using AppSettingsService = FinanzasPersonal.Core.Infrastructure.SettingsService;
using FinanzasPersonal.Core.Validation;

namespace FinanzasPersonal.Core.ViewModels
{
    public partial class SettingsViewModel : ObservableObject
    {
        [ObservableProperty]
        private AppSettings _settings;

        public SettingsViewModel()
        {
            _settings = new AppSettings();
            LoadSettings();
        }

        public void LoadSettings()
        {
            try 
            {
                Settings = AppSettingsService.LoadSettings(); 
            }
            catch 
            { 
                Settings = new AppSettings(); 
            }
        }

        [RelayCommand]
        public void Save()
        {
            // Validar Configuración Crítica
            var dbSettings = Settings.Database;
            
            var connValidation = ConfigurationValidator.ValidateConnectionString(dbSettings.ConnectionString);
            if (!connValidation.IsValid)
            {
                MessageBox.Show(connValidation.GetErrorMessage(), "Error de Configuración", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var keyValidation = ConfigurationValidator.ValidateEncryptionKey(dbSettings.EncryptionKey);
            if (!keyValidation.IsValid)
            {
                // Bloquear si hay errores críticos, permitir si son advertencias (aunque el validador actual marca todo como error/advertencia en la lista)
                MessageBox.Show(keyValidation.GetErrorMessage(), "Seguridad", MessageBoxButton.OK, MessageBoxImage.Warning);
                // En un entorno estricto, podríamos retornar aquí.
            }

            try
            {
                AppSettingsService.SaveSettings(Settings);
                MessageBox.Show("Configuración guardada correctamente. Algunos cambios pueden requerir reiniciar la aplicación.", "Configuración", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al guardar configuración: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}