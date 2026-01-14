using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using FinanzasPersonal.Data;
using FinanzasPersonal.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace FinanzasPersonal.Services
{
    public class DatabaseMaintenanceService : IDatabaseMaintenanceService
    {
        private readonly FinanzasDbContext _context;
        private readonly ILogger<DatabaseMaintenanceService> _logger;
        private readonly string _maintenanceLogPath;

        public DatabaseMaintenanceService(FinanzasDbContext context, ILogger<DatabaseMaintenanceService> logger)
        {
            _context = context;
            _logger = logger;
            _maintenanceLogPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs", "maintenance.last");
        }

        public async Task PerformMaintenanceAsync()
        {
            if (IsMaintenanceNeeded())
            {
                try
                {
                    _logger.LogInformation("Starting database maintenance (Shrink)...");
                    
                    // DBCC SHRINKDATABASE(0) reduce el tamaño de los archivos de datos y registro
                    await _context.Database.ExecuteSqlRawAsync("DBCC SHRINKDATABASE(0)");
                    
                    UpdateLastMaintenanceDate();
                    _logger.LogInformation("Database maintenance completed successfully.");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error performing database maintenance.");
                    throw;
                }
            }
        }

        private bool IsMaintenanceNeeded()
        {
            if (!File.Exists(_maintenanceLogPath)) return true;

            var content = File.ReadAllText(_maintenanceLogPath);
            return DateTime.TryParse(content, out var lastRun) && (DateTime.Now - lastRun).TotalDays >= 30;
        }

        private void UpdateLastMaintenanceDate()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_maintenanceLogPath)!);
            File.WriteAllText(_maintenanceLogPath, DateTime.Now.ToString("o"));
        }
    }
}