using System;
using System.Windows;
using System.Windows.Controls;
using GemKBHarvester.Core.ViewModels;
using GemKBHarvester.Views;

namespace GemKBHarvester
{
    public partial class MainWindow : Window
    {
        private readonly MainWindowViewModel _viewModel;

#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.
        public MainWindow(MainWindowViewModel viewModel)
#pragma warning restore CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.
        {
            _viewModel = viewModel;
            DataContext = _viewModel;
            InitializeComponent();
        }

        private void OnNavClicked(object sender, RoutedEventArgs e)
        {
            if (sender is RadioButton rb)
            {
                var content = rb.Content.ToString();
                // Navigation logic is currently handled by the single-view dashboard layout.
                // Future implementation: Bind 'content' to a CurrentView property in ViewModel.
            }
        }
    }
}