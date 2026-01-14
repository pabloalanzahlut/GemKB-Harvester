using System;
using System.Windows;
using System.Windows.Controls;
using FinanzasPersonal.Core.Interfaces;

namespace FinanzasPersonal.Views.Dialogs
{
    public partial class FeedbackDialog : Window
    {
        private readonly IFeedbackService _feedbackService;

        public FeedbackDialog(IFeedbackService feedbackService)
        {
            InitializeComponent();
            _feedbackService = feedbackService;
        }

        private async void SendButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(MessageTextBox.Text))
            {
                MessageBox.Show("Por favor ingrese un mensaje.", "Validación", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                LoadingOverlay.Visibility = Visibility.Visible;
                SendButton.IsEnabled = false;

                string type = (TypeComboBox.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "Otro";
                await _feedbackService.SubmitFeedbackAsync(type, MessageTextBox.Text, EmailTextBox.Text);

                MessageBox.Show("¡Gracias por su feedback! Hemos guardado su mensaje.", "Enviado", MessageBoxButton.OK, MessageBoxImage.Information);
                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al enviar feedback: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                LoadingOverlay.Visibility = Visibility.Collapsed;
                SendButton.IsEnabled = true;
            }
        }
    }
}