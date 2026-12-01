using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using KdpMasterSuite.Views.Pages;

namespace KdpMasterSuite
{
    public sealed partial class MainWindow : Window
    {
        public MainWindow()
        {
            this.InitializeComponent();
            
            // Set initial page
            ContentFrame.Navigate(typeof(HomePage));
            NavView.SelectedItem = NavView.MenuItems[0];
        }

        private void NavView_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
        {
            if (args.SelectedItem is NavigationViewItem item)
            {
                var tag = item.Tag?.ToString();
                switch (tag)
                {
                    case "HomePage":
                        ContentFrame.Navigate(typeof(HomePage));
                        break;
                    case "TranscriptionsPage":
                        ContentFrame.Navigate(typeof(TranscriptionsPage));
                        break;
                    case "KnowledgeBasePage":
                        ContentFrame.Navigate(typeof(KnowledgeBasePage));
                        break;
                }
            }
        }
    }
}
