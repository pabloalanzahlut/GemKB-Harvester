using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using FinanzasPersonal.Core.Interfaces;

namespace FinanzasPersonal.Services
{
    public class ReportingService : IReportingService
    {
        private readonly IAnalyticsService _analyticsService;

        public ReportingService(IAnalyticsService analyticsService)
        {
            _analyticsService = analyticsService;
        }

        public async Task GenerateMonthlyReportAsync(string outputPath)
        {
            var sb = new StringBuilder();
            sb.AppendLine("REPORTE DE SALUD FINANCIERA (BI)");
            sb.AppendLine($"Fecha de Corte: {DateTime.Now:yyyy-MM-dd HH:mm}");
            sb.AppendLine("=================================");

            var score = await _analyticsService.CalculateFinancialHealthScoreAsync();
            var savings = await _analyticsService.CalculateSavingsRateAsync();
            
            sb.AppendLine($"Financial Health Score: {score}/100");
            sb.AppendLine($"Tasa de Ahorro Mensual: {savings:F2}%");
            sb.AppendLine();
            sb.AppendLine("TOP GASTOS POR CATEGORÍA:");
            sb.AppendLine("-------------------------");
            
            var top = await _analyticsService.GetTopExpenseCategoriesAsync();
            foreach (var item in top)
            {
                sb.AppendLine($"- {item.Key}: ${item.Value:N2}");
            }

            await File.WriteAllTextAsync(outputPath, sb.ToString());
        }

        public async Task GenerateUsageReportAsync(string outputPath)
        {
            var stats = await _analyticsService.GetSystemUsageStatsAsync();
            var sb = new StringBuilder();
            sb.AppendLine("REPORTE DE USO DEL SISTEMA");
            sb.AppendLine("==========================");
            foreach (var kv in stats)
            {
                sb.AppendLine($"{kv.Key}: {kv.Value}");
            }
            await File.WriteAllTextAsync(outputPath, sb.ToString());
        }

        public Task GenerateHtmlReportAsync(string outputPath)
        {
            return File.WriteAllTextAsync(outputPath, "<html><body><h1>Reporte Generado</h1><p>Funcionalidad pendiente.</p></body></html>");
        }

        public Task GenerateHtmlReportAsync(string outputPath, string title)
        {
            return File.WriteAllTextAsync(outputPath, $"<html><body><h1>{title}</h1><p>Reporte generado automáticamente.</p></body></html>");
        }
    }
}