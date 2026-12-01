using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace KdpMasterSuite.Views.Pages
{
    public sealed partial class HomePage : Page
    {
        public HomePage()
        {
            this.InitializeComponent();
        }

        private void TranscriptionsButton_Click(object sender, RoutedEventArgs e)
        {
            Frame.Navigate(typeof(TranscriptionsPage));
        }

        private void KnowledgeBaseButton_Click(object sender, RoutedEventArgs e)
        {
            Frame.Navigate(typeof(KnowledgeBasePage));
        }
    }
}
