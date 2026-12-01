using System;
using System.IO;
using System.Threading.Tasks;
using System.Timers;
using Timer = System.Timers.Timer;
using FinanzasPersonal.Models;
using FinanzasPersonal.Core.Interfaces;

namespace FinanzasPersonal.Services
{
    public class ReportSchedulerService : IReportSchedulerService
    {
        private readonly System.Timers.Timer _timer;
        private readonly PdfReportService _pdfService;
        private readonly SqliteDataService _dataService;
        private readonly string _reportsPath;

        public ReportSchedulerService()
        {
            _pdfService = new PdfReportService();
            _dataService = new SqliteDataService();
            _reportsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Reports", "Automated");
            Directory.CreateDirectory(_reportsPath);

            // Check every hour
            _timer = new System.Timers.Timer(3600000);
            _timer.Elapsed += CheckSchedule;
        }

        public async Task StartSchedulerAsync()
        {
            _timer.Start();
            await Task.CompletedTask;
        }

        private async void CheckSchedule(object? sender, ElapsedEventArgs e)
        {
            // Logic: Generate report on the 1st of every month at 9 AM
            var now = DateTime.Now;
            if (now.Day == 1 && now.Hour == 9)
            {
                await GenerateMonthlyReportAsync();
            }
        }

        public async Task GenerateMonthlyReportAsync()
        {
            try
            {
                var transactions = await _dataService.GetAllTransactionsAsync();
                var summary = await _dataService.GetFinancialSummaryAsync();
                
                string fileName = $"Monthly_Report_{DateTime.Now:yyyy_MM}.pdf";
                string fullPath = Path.Combine(_reportsPath, fileName);

                if (!File.Exists(fullPath))
                {
                    await Task.Run(() => _pdfService.GenerateMonthlyReport(fullPath, summary, transactions));
                }
            }
            catch (Exception ex)
            {
                // Log error (assuming a logger is available or silent fail for background task)
                System.Diagnostics.Debug.WriteLine($"Error generating automated report: {ex.Message}");
            }
        }
    }
}