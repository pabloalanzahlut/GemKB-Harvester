using System;
using System.IO;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using KdpMasterSuite.Core.Interfaces;
using KdpMasterSuite.Core.Utilities;
using KdpMasterSuite.Data;
using KdpMasterSuite.Data.Repositories;
using KdpMasterSuite.Services.Transcriptions;

namespace KdpMasterSuite
{
    public partial class App : Application
    {
        private IServiceProvider? _serviceProvider;
        public static IServiceProvider? Services => (Current as App)?._serviceProvider;

        private Window? _window;

        public App()
        {
            this.InitializeComponent();
            ConfigureServices();
        }

        private void ConfigureServices()
        {
            var services = new ServiceCollection();

            // Logging
            services.AddLogging(builder =>
            {
                builder.AddDebug();
                builder.AddProvider(new FileLoggerProvider(GetLogPath(), maxFileSizeInMB: 5));
            });

            // Core services
            services.AddSingleton<ILogger<App>>(provider => 
                provider.GetRequiredService<ILoggerFactory>().CreateLogger<App>());
            services.AddSingleton<IThemeManager, ThemeManager>();

            // Data layer (SQLite offline-first)
            services.AddSingleton<SqliteDbContext>();

            // Data repositories (SQLite manual)
            services.AddSingleton<IKnowledgeBaseRepository, KnowledgeBaseRepository>();
            services.AddSingleton<ITranscriptionRepository, TranscriptionRepository>();

            // Transcription services
            services.AddTransient<ITranscriptCleaner, TranscriptCleaner>();
            services.AddTransient<IDeduplicationService, DeduplicationService>();
            services.AddTransient<IModuleGenerationService, ModuleGenerationService>();
            services.AddTransient<IKnowledgeIntegratorService, KnowledgeIntegratorService>();
            services.AddTransient<ITranscriptionOrchestrator, TranscriptionOrchestrator>();

            _serviceProvider = services.BuildServiceProvider();
        }

        private string GetLogPath()
        {
            var localFolder = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var logPath = Path.Combine(localFolder, "KdpMasterSuite", "logs");
            Directory.CreateDirectory(logPath);
            return logPath;
        }

        protected override void OnLaunched(LaunchActivatedEventArgs args)
        {
            _window = new MainWindow();
            _window.Activate();

            // Initialize theme
            var themeManager = _serviceProvider?.GetService<IThemeManager>();
            themeManager?.InitializeTheme();
        }
    }
}
