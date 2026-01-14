using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using FinanzasPersonal.Services;

namespace FinanzasPersonal.Views
{
    public partial class YouTubeQueueView : UserControl
    {
        // private readonly QueueManagerService _queueService; // Temporarily disabled
        private readonly DispatcherTimer _refreshTimer;

        public YouTubeQueueView()
        {
            InitializeComponent();
            
            // Initialize services manually (since we don't have full DI container in View)
            // In a real app, these should be injected.
            // var dataService = new SqliteDataService();
            // var fetcher = new YouTubeAutoTranscriptService();
            // var processor = new YouTubeTranscriptionService(dataService);
            
            // _queueService = new QueueManagerService(dataService, fetcher, processor); // Temporarily disabled
            
            // QueueGrid.ItemsSource = _queueService.Items; // Temporarily disabled
            
            // Timer to refresh UI since QueueItem doesn't implement INotifyPropertyChanged
            _refreshTimer = new DispatcherTimer();
            _refreshTimer.Interval = TimeSpan.FromSeconds(1);
            _refreshTimer.Tick += async (s, e) => await RefreshQueue();
            _refreshTimer.Start();

            // Loaded += async (s, e) => await _queueService.LoadQueueAsync(); // Temporarily disabled
        }

        private async System.Threading.Tasks.Task RefreshQueue()
        {
            // Reload from DB to get latest status updates
            // await _queueService.LoadQueueAsync(); // Temporarily disabled
            await Task.CompletedTask;
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            // if (!string.IsNullOrWhiteSpace(UrlInput.Text))
            // {
            //     await _queueService.AddToQueueAsync(UrlInput.Text);
            //     UrlInput.Clear();
            // }
            MessageBox.Show("Funcionalidad de cola deshabilitada temporalmente.", "Info");
        }

        private void Start_Click(object sender, RoutedEventArgs e)
        {
            // await _queueService.StartProcessingAsync();
            MessageBox.Show("Funcionalidad de cola deshabilitada temporalmente.", "Info");
        }

        private void Pause_Click(object sender, RoutedEventArgs e)
        {
            // _queueService.PauseProcessing();
            MessageBox.Show("Funcionalidad de cola deshabilitada temporalmente.", "Info");
        }

        private void Clear_Click(object sender, RoutedEventArgs e)
        {
            // await _queueService.ClearQueueAsync();
            MessageBox.Show("Funcionalidad de cola deshabilitada temporalmente.", "Info");
        }
    }
}