using System;
using System.IO;
using System.Threading.Tasks;
using System.Threading;
using Serilog;

namespace FinanzasPersonal.Core.Infrastructure
{
    /// <summary>
    /// Service responsible for creating backups of the application data.
    /// Backups are stored in the folder defined in settings.json (BackupFolder).
    /// </summary>
    public interface IBackupService
    {
        /// <summary>
        /// Performs a backup immediately.
        /// </summary>
        Task PerformBackupAsync();
    }

    public class BackupService : IBackupService
    {
        private readonly string _backupFolder;
        private readonly string _dataFolder;
        private readonly ILogger _logger;

        public BackupService(string backupFolder, string dataFolder, ILogger logger)
        {
            _backupFolder = backupFolder;
            _dataFolder = dataFolder;
            _logger = logger;
        }

        public async Task PerformBackupAsync()
        {
            try
            {
                var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                var zipPath = Path.Combine(_backupFolder, $"backup_{timestamp}.zip");
                // Ensure folder exists
                Directory.CreateDirectory(_backupFolder);

                // Use System.IO.Compression to create zip
                await Task.Run(() =>
                {
                    System.IO.Compression.ZipFile.CreateFromDirectory(_dataFolder, zipPath, System.IO.Compression.CompressionLevel.Optimal, includeBaseDirectory: false);
                });

                _logger.Information("Backup created successfully at {Path}", zipPath);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error creating backup");
                throw;
            }
        }
    }
}
