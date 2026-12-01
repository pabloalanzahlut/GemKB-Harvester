using KdpMasterSuite.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace KdpMasterSuite.Views.Pages
{
    public sealed partial class TranscriptionsPage : Page
    {
        private ITranscriptionOrchestrator? _orchestrator;

        public TranscriptionsPage()
        {
            this.InitializeComponent();
            _orchestrator = App.Services?.GetService<ITranscriptionOrchestrator>();
        }

        private async void ProcessButton_Click(object sender, RoutedEventArgs e)
        {
            var content = TranscriptTextBox.Text;
            if (string.IsNullOrWhiteSpace(content))
            {
                ShowStatus("Por favor ingresa texto para procesar", true);
                return;
            }

            var videoId = (int)VideoIdBox.Value;
            var mode = ModeComboBox.SelectedIndex == 0 ? "LITE" : "FULL";

            ProcessButton.IsEnabled = false;
            ShowStatus("Procesando...", false);

            try
            {
                if (_orchestrator != null)
                {
                    var result = await _orchestrator.ProcessTranscriptionAsync(content, videoId, null, mode);
                    
                    if (result.Success)
                    {
                        ShowStatus($"Éxito! Se generaron {result.ModulesGenerated.Count} módulos.", false);
                    }
                    else if (result.Status == "duplicate")
                    {
                        ShowStatus("Contenido duplicado detectado.", true);
                    }
                    else
                    {
                        ShowStatus($"Error: {result.ErrorMessage}", true);
                    }
                }
                else
                {
                    ShowStatus("Error: Servicios no disponibles", true);
                }
            }
            catch (Exception ex)
            {
                ShowStatus($"Error: {ex.Message}", true);
            }
            finally
            {
                ProcessButton.IsEnabled = true;
            }
        }

        private void ShowStatus(string message, bool isError)
        {
            StatusTextBlock.Text = message;
            StatusTextBlock.Foreground = isError 
                ? new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Red)
                : new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Green);
            StatusTextBlock.Visibility = Visibility.Visible;
        }
    }
}
