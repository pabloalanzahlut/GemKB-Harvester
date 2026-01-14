using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using GemKBHarvester.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace GemKBHarvester.Views
{
    public partial class AdvisorChatView : UserControl
    {
        private readonly IAdvisorService? _advisorService;
        private readonly ObservableCollection<ChatMessageViewModel> _messages = new();

        public AdvisorChatView()
        {
            InitializeComponent();
            _advisorService = App.ServiceProvider?.GetService<IAdvisorService>();
            ChatMessagesList.ItemsSource = _messages;

            // Initial greeting
            _messages.Add(new ChatMessageViewModel { Content = "¡Hola! Soy tu Asesor Financiero Personal. ¿En qué puedo ayudarte hoy?", IsAi = true });
        }

        private async void OnSendClicked(object sender, RoutedEventArgs e)
        {
            await SendMessageAsync();
        }

        private async void OnInputKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                await SendMessageAsync();
            }
        }

        private async Task SendMessageAsync()
        {
            var text = ChatInput.Text.Trim();
            if (string.IsNullOrEmpty(text) || _advisorService == null) return;

            // User Message
            _messages.Add(new ChatMessageViewModel { Content = text, IsAi = false });
            ChatInput.Text = string.Empty;
            ScrollToBottom();

            // AI Thinking (placeholder or loading)
            var thinkingMsg = new ChatMessageViewModel { Content = "Escribiendo...", IsAi = true };
            _messages.Add(thinkingMsg);
            ScrollToBottom();

            try
            {
                var response = await _advisorService.GetAdviceAsync(text);
                _messages.Remove(thinkingMsg);
                _messages.Add(new ChatMessageViewModel { Content = response, IsAi = true });
            }
            catch (Exception ex)
            {
                _messages.Remove(thinkingMsg);
                _messages.Add(new ChatMessageViewModel { Content = $"Error: {ex.Message}", IsAi = true });
            }
            
            ScrollToBottom();
        }

        private void ScrollToBottom()
        {
            ChatScroller.ScrollToBottom();
        }
    }

    public class ChatMessageViewModel
    {
        public string Content { get; set; } = string.Empty;
        public bool IsAi { get; set; }
    }
}
