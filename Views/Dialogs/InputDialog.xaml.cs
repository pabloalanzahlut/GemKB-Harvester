using System.Windows;
using System.Windows.Controls;

namespace FinanzasPersonal.Views.Dialogs
{
    public class InputDialog : Window
    {
        public string ResponseText { get; private set; } = string.Empty;
        private TextBox _inputBox;

        public InputDialog(string title, string prompt)
        {
            Title = title;
            Width = 400;
            Height = 200;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            ResizeMode = ResizeMode.NoResize;

            var stackPanel = new StackPanel { Margin = new Thickness(20) };
            stackPanel.Children.Add(new TextBlock { Text = prompt, Margin = new Thickness(0, 0, 0, 10) });

            _inputBox = new TextBox { Height = 30 };
            stackPanel.Children.Add(_inputBox);

            var btnPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 20, 0, 0) };
            
            var okBtn = new Button { Content = "OK", Width = 80, Height = 30, IsDefault = true, Margin = new Thickness(0, 0, 10, 0) };
            okBtn.Click += (s, e) => { ResponseText = _inputBox.Text; DialogResult = true; };
            
            var cancelBtn = new Button { Content = "Cancel", Width = 80, Height = 30, IsCancel = true };
            
            btnPanel.Children.Add(okBtn);
            btnPanel.Children.Add(cancelBtn);
            stackPanel.Children.Add(btnPanel);

            Content = stackPanel;
        }
    }
}