using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using FinanzasPersonal.Models;
using FinanzasPersonal.Core.Interfaces;

namespace FinanzasPersonal.Services
{
    public class BankImportService : IBankImportService
    {
        private readonly OfxParser _ofxParser;
        private readonly QifParser _qifParser;
        private readonly CsvImportService _csvParser;
        private readonly SqliteDataService _dataService;
        private static readonly ILogger<BankImportService> Logger = LoggerFactory.Create(builder =>
        {
            builder.AddSerilog();
        }).CreateLogger<BankImportService>();

        public BankImportService(SqliteDataService dataService)
        {
            _ofxParser = new OfxParser();
            _qifParser = new QifParser();
            _csvParser = new CsvImportService();
            _dataService = dataService;
        }

        public async Task<List<Transaction>> ImportFileAsync(string filePath)
        {
            await CreateBackupBeforeImport();
            var extension = Path.GetExtension(filePath).ToLower();

            return extension switch
            {
                ".ofx" or ".qfx" => await _ofxParser.ParseAsync(filePath),
                ".qif" => await _qifParser.ParseAsync(filePath),
                ".csv" => await _csvParser.ImportTransactionsAsync(filePath),
                _ => throw new NotSupportedException($"Formato no soportado: {extension}")
            };
        }

        private async Task CreateBackupBeforeImport()
        {
            try
            {
                var backupFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "backups");
                Directory.CreateDirectory(backupFolder);

                var backupFileName = $"backup_{DateTime.Now:yyyyMMdd_HHmm}.json";
                var backupPath = Path.Combine(backupFolder, backupFileName);

                var transactions = await _dataService.GetAllTransactionsAsync();
                var exportData = transactions.Select(t => new
                {
                    t.Id,
                    t.Date,
                    t.Description,
                    t.Category,
                    t.Amount,
                    t.IsIncome
                }).ToList();

                var json = System.Text.Json.JsonSerializer.Serialize(exportData, new System.Text.Json.JsonSerializerOptions
                {
                    WriteIndented = true
                });
                await File.WriteAllTextAsync(backupPath, json);

                Logger.Information("Respaldo automático creado: {BackupPath}", backupPath);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Error al crear respaldo automático antes de importación");
            }
        }
    }
}