using KdpMasterSuite.Core.Models;
using KdpMasterSuite.Core.Models.Transcriptions;
using KdpMasterSuite.Services.Search;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace KdpMasterSuite.Services.Export
{
    /// <summary>
    /// Servicio de exportación a Excel usando EPPlus
    /// - Exporta módulos con metadata completa
    /// - Formato profesional con estilos
    /// - Múltiples hojas: Resumen, Módulos, Keywords
    /// - Filtros y autofiltros incluidos
    /// </summary>
    public sealed class ExcelExportService : IDisposable
    {
        private readonly ILogger<ExcelExportService> _logger;
        private readonly SemanticSearchService _searchService;

        public ExcelExportService(
            ILogger<ExcelExportService> logger,
            SemanticSearchService searchService)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _searchService = searchService ?? throw new ArgumentNullException(nameof(searchService));
        }

        /// <summary>
        /// Exporta módulos a archivo Excel
        /// </summary>
        public async Task<ExportResult> ExportModulesToExcelAsync(
            IEnumerable<ModuleMetadata> modules,
            string outputPath,
            ExcelExportOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            options ??= new ExcelExportOptions();
            
            try
            {
                // Verificar que EPPlus esté disponible
                var licenseType = GetLicenseType();
                
                await Task.Run(() =>
                {
                    using var package = new OfficeOpenXml.ExcelPackage();
                    
                    // Hoja 1: Resumen
                    CreateSummarySheet(package, modules, options);
                    
                    // Hoja 2: Módulos Detallados
                    CreateModulesSheet(package, modules, options);
                    
                    // Hoja 3: Keywords
                    if (options.IncludeKeywordsSheet)
                    {
                        CreateKeywordsSheet(package, modules, options);
                    }
                    
                    // Hoja 4: Métricas de Coherencia
                    if (options.IncludeMetricsSheet)
                    {
                        CreateMetricsSheet(package, modules, options);
                    }
                    
                    // Guardar archivo
                    var fileInfo = new FileInfo(outputPath);
                    package.SaveAs(fileInfo);
                }, cancellationToken);
                
                var fileInfoResult = new FileInfo(outputPath);
                
                _logger.LogInformation("Exportación Excel completada: {Path} ({Size} bytes)",
                    outputPath, fileInfoResult.Length);
                
                return new ExportResult
                {
                    Success = true,
                    FilePath = outputPath,
                    FileSize = fileInfoResult.Length,
                    RecordCount = modules.Count(),
                    SheetsCreated = options.IncludeKeywordsSheet && options.IncludeMetricsSheet ? 4 : 
                                    (options.IncludeKeywordsSheet || options.IncludeMetricsSheet ? 3 : 2)
                };
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exportando a Excel: {Path}", outputPath);
                return new ExportResult
                {
                    Success = false,
                    ErrorMessage = ex.Message,
                    FilePath = outputPath
                };
            }
        }

        /// <summary>
        /// Exporta resultados de búsqueda a Excel
        /// </summary>
        public async Task<ExportResult> ExportSearchResultsToExcelAsync(
            IEnumerable<SearchResult> results,
            string outputPath,
            ExcelExportOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            options ??= new ExcelExportOptions();
            
            try
            {
                await Task.Run(() =>
                {
                    using var package = new OfficeOpenXml.ExcelPackage();
                    
                    var sheet = package.Workbook.Worksheets.Add("Resultados de Búsqueda");
                    
                    // Headers
                    sheet.Cells[1, 1].Value = "ID";
                    sheet.Cells[1, 2].Value = "Título";
                    sheet.Cells[1, 3].Value = "Keywords";
                    sheet.Cells[1, 4].Value = "Score";
                    sheet.Cells[1, 5].Value = "Fecha";
                    sheet.Cells[1, 6].Value = "Contenido";
                    
                    // Estilo header
                    using (var range = sheet.Cells[1, 1, 1, 6])
                    {
                        range.Style.Font.Bold = true;
                        range.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                        range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightBlue);
                    }
                    
                    // Datos
                    var row = 2;
                    foreach (var result in results)
                    {
                        sheet.Cells[row, 1].Value = result.EntryId;
                        sheet.Cells[row, 2].Value = result.Title;
                        sheet.Cells[row, 3].Value = result.Keywords;
                        sheet.Cells[row, 4].Value = result.NormalizedScore;
                        sheet.Cells[row, 4].Style.Numberformat.Format = "0.00%";
                        sheet.Cells[row, 5].Value = result.CreatedAt;
                        sheet.Cells[row, 5].Style.Numberformat.Format = "yyyy-MM-dd HH:mm";
                        sheet.Cells[row, 6].Value = result.Content?.Substring(0, Math.Min(500, result.Content?.Length ?? 0));
                        row++;
                    }
                    
                    // Auto-ajustar columnas
                    sheet.Cells[sheet.Dimension.Address].AutoFitColumns();
                    
                    // Guardar
                    var fileInfo = new FileInfo(outputPath);
                    package.SaveAs(fileInfo);
                }, cancellationToken);
                
                var fileInfoResult = new FileInfo(outputPath);
                
                return new ExportResult
                {
                    Success = true,
                    FilePath = outputPath,
                    FileSize = fileInfoResult.Length,
                    RecordCount = results.Count(),
                    SheetsCreated = 1
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exportando resultados de búsqueda");
                return new ExportResult
                {
                    Success = false,
                    ErrorMessage = ex.Message
                };
            }
        }

        /// <summary>
        /// Crea hoja de resumen
        /// </summary>
        private void CreateSummarySheet(OfficeOpenXml.ExcelPackage package, IEnumerable<ModuleMetadata> modules, ExcelExportOptions options)
        {
            var sheet = package.Workbook.Worksheets.Add("Resumen");
            var moduleList = modules.ToList();
            
            // Título
            sheet.Cells[1, 1].Value = "Resumen de Módulos Generados";
            sheet.Cells[1, 1].Style.Font.Size = 16;
            sheet.Cells[1, 1].Style.Font.Bold = true;
            
            // Métricas generales
            sheet.Cells[3, 1].Value = "Total de Módulos:";
            sheet.Cells[3, 2].Value = moduleList.Count;
            sheet.Cells[3, 2].Style.Font.Bold = true;
            
            sheet.Cells[4, 1].Value = "Total de Palabras:";
            sheet.Cells[4, 2].Value = moduleList.Sum(m => m.WordCount);
            
            sheet.Cells[5, 1].Value = "Promedio de Palabras:";
            sheet.Cells[5, 2].Value = moduleList.Any() ? moduleList.Average(m => m.WordCount) : 0;
            sheet.Cells[5, 2].Style.Numberformat.Format = "#,##0.0";
            
            sheet.Cells[6, 1].Value = "Quality Score Promedio:";
            sheet.Cells[6, 2].Value = moduleList.Any() ? moduleList.Average(m => m.QualityScore) : 0;
            sheet.Cells[6, 2].Style.Numberformat.Format = "0.00%";
            
            sheet.Cells[7, 1].Value = "Idioma:";
            sheet.Cells[7, 2].Value = moduleList.FirstOrDefault()?.Language ?? "N/A";
            
            sheet.Cells[8, 1].Value = "Modo de Generación:";
            sheet.Cells[8, 2].Value = moduleList.FirstOrDefault()?.GenerationMode ?? "N/A";
            
            // Tabla de módulos resumida
            sheet.Cells[10, 1].Value = "Índice";
            sheet.Cells[10, 2].Value = "Título";
            sheet.Cells[10, 3].Value = "Palabras";
            sheet.Cells[10, 4].Value = "Quality";
            sheet.Cells[10, 5].Value = "Keywords";
            
            using (var range = sheet.Cells[10, 1, 10, 5])
            {
                range.Style.Font.Bold = true;
                range.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightBlue);
            }
            
            var row = 11;
            foreach (var module in moduleList)
            {
                sheet.Cells[row, 1].Value = module.ModuleIndex + 1;
                sheet.Cells[row, 2].Value = module.Title;
                sheet.Cells[row, 3].Value = module.WordCount;
                sheet.Cells[row, 4].Value = module.QualityScore;
                sheet.Cells[row, 4].Style.Numberformat.Format = "0.00%";
                sheet.Cells[row, 5].Value = string.Join(", ", module.Keywords);
                row++;
            }
            
            sheet.Cells[sheet.Dimension.Address].AutoFitColumns();
        }

        /// <summary>
        /// Crea hoja de módulos detallados
        /// </summary>
        private void CreateModulesSheet(OfficeOpenXml.ExcelPackage package, IEnumerable<ModuleMetadata> modules, ExcelExportOptions options)
        {
            var sheet = package.Workbook.Worksheets.Add("Módulos Detallados");
            
            // Headers
            sheet.Cells[1, 1].Value = "Índice";
            sheet.Cells[1, 2].Value = "Título";
            sheet.Cells[1, 3].Value = "Contenido";
            sheet.Cells[1, 4].Value = "Palabras";
            sheet.Cells[1, 5].Value = "Objetivos";
            sheet.Cells[1, 6].Value = "Prerrequisitos";
            sheet.Cells[1, 7].Value = "Keywords";
            sheet.Cells[1, 8].Value = "Quality Score";
            sheet.Cells[1, 9].Value = "Tiempo Inicio";
            sheet.Cells[1, 10].Value = "Tiempo Fin";
            
            // Estilo header
            using (var range = sheet.Cells[1, 1, 1, 10])
            {
                range.Style.Font.Bold = true;
                range.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGreen);
            }
            
            // Datos
            var row = 2;
            foreach (var module in modules)
            {
                sheet.Cells[row, 1].Value = module.ModuleIndex + 1;
                sheet.Cells[row, 2].Value = module.Title;
                sheet.Cells[row, 3].Value = options.IncludeFullContent ? module.Content : 
                    (module.Content?.Substring(0, Math.Min(500, module.Content?.Length ?? 0)) + "...");
                sheet.Cells[row, 4].Value = module.WordCount;
                sheet.Cells[row, 5].Value = string.Join("; ", module.Objectives);
                sheet.Cells[row, 6].Value = string.Join("; ", module.Prerequisites);
                sheet.Cells[row, 7].Value = string.Join(", ", module.Keywords);
                sheet.Cells[row, 8].Value = module.QualityScore;
                sheet.Cells[row, 8].Style.Numberformat.Format = "0.00%";
                sheet.Cells[row, 9].Value = module.StartTime?.ToString(@"hh\:mm\:ss");
                sheet.Cells[row, 10].Value = module.EndTime?.ToString(@"hh\:mm\:ss");
                
                row++;
            }
            
            // Auto-ajustar y autofiltro
            sheet.Cells[sheet.Dimension.Address].AutoFitColumns();
            sheet.Cells[1, 1, row - 1, 10].AutoFilter = true;
        }

        /// <summary>
        /// Crea hoja de análisis de keywords
        /// </summary>
        private void CreateKeywordsSheet(OfficeOpenXml.ExcelPackage package, IEnumerable<ModuleMetadata> modules, ExcelExportOptions options)
        {
            var sheet = package.Workbook.Worksheets.Add("Keywords");
            
            // Agrupar keywords por frecuencia
            var keywordFreq = modules
                .SelectMany(m => m.Keywords)
                .GroupBy(k => k.ToLowerInvariant())
                .Select(g => new { Keyword = g.Key, Count = g.Count(), Modules = g.Count() })
                .OrderByDescending(x => x.Count)
                .ToList();
            
            sheet.Cells[1, 1].Value = "Keyword";
            sheet.Cells[1, 2].Value = "Frecuencia Total";
            sheet.Cells[1, 3].Value = "Módulos";
            sheet.Cells[1, 4].Value = "% de Módulos";
            
            using (var range = sheet.Cells[1, 1, 1, 4])
            {
                range.Style.Font.Bold = true;
                range.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightYellow);
            }
            
            var row = 2;
            var totalModules = modules.Count();
            
            foreach (var kw in keywordFreq)
            {
                sheet.Cells[row, 1].Value = kw.Keyword;
                sheet.Cells[row, 2].Value = kw.Count;
                sheet.Cells[row, 3].Value = kw.Modules;
                sheet.Cells[row, 4].Value = totalModules > 0 ? (double)kw.Modules / totalModules : 0;
                sheet.Cells[row, 4].Style.Numberformat.Format = "0.00%";
                row++;
            }
            
            // Gráfico de barras de top 10 keywords
            if (keywordFreq.Any() && totalModules > 0)
            {
                var chart = sheet.Drawings.AddChart("KeywordsChart", OfficeOpenXml.Drawing.Chart.eChartType.BarClustered);
                chart.SetPosition(row + 2, 0, 0, 0);
                chart.SetSize(600, 400);
                chart.Title.Text = "Top 10 Keywords por Frecuencia";
                
                var series = chart.Series.Add(
                    sheet.Cells[2, 2, Math.Min(11, row - 1), 2],
                    sheet.Cells[2, 1, Math.Min(11, row - 1), 1]);
            }
            
            sheet.Cells[sheet.Dimension.Address].AutoFitColumns();
        }

        /// <summary>
        /// Crea hoja de métricas de coherencia
        /// </summary>
        private void CreateMetricsSheet(OfficeOpenXml.ExcelPackage package, IEnumerable<ModuleMetadata> modules, ExcelExportOptions options)
        {
            var sheet = package.Workbook.Worksheets.Add("Métricas");
            
            sheet.Cells[1, 1].Value = "Módulo";
            sheet.Cells[1, 2].Value = "Título";
            sheet.Cells[1, 3].Value = "Oraciones";
            sheet.Cells[1, 4].Value = "Longitud Promedio";
            sheet.Cells[1, 5].Value = "Calidad Transición";
            sheet.Cells[1, 6].Value = "Consistencia Tópica";
            sheet.Cells[1, 7].Value = "Legibilidad";
            sheet.Cells[1, 8].Value = "Quality Score";
            
            using (var range = sheet.Cells[1, 1, 1, 8])
            {
                range.Style.Font.Bold = true;
                range.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightCoral);
            }
            
            var row = 2;
            foreach (var module in modules)
            {
                var metrics = module.CoherenceMetrics;
                
                sheet.Cells[row, 1].Value = module.ModuleIndex + 1;
                sheet.Cells[row, 2].Value = module.Title;
                sheet.Cells[row, 3].Value = metrics?.SentenceCount ?? 0;
                sheet.Cells[row, 4].Value = metrics?.AvgSentenceLength ?? 0;
                sheet.Cells[row, 4].Style.Numberformat.Format = "#,##0.0";
                sheet.Cells[row, 5].Value = metrics?.TransitionQuality ?? 0;
                sheet.Cells[row, 5].Style.Numberformat.Format = "0.00%";
                sheet.Cells[row, 6].Value = metrics?.TopicConsistency ?? 0;
                sheet.Cells[row, 6].Style.Numberformat.Format = "0.00%";
                sheet.Cells[row, 7].Value = metrics?.ReadabilityScore ?? 0;
                sheet.Cells[row, 7].Style.Numberformat.Format = "#,##0.0";
                sheet.Cells[row, 8].Value = module.QualityScore;
                sheet.Cells[row, 8].Style.Numberformat.Format = "0.00%";
                
                row++;
            }
            
            sheet.Cells[sheet.Dimension.Address].AutoFitColumns();
        }

        private string GetLicenseType()
        {
            // EPPlus v5+ requiere licencia en entornos comerciales
            // Usamos licencia non-commercial para este proyecto
            try
            {
                OfficeOpenXml.ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;
                return "NonCommercial";
            }
            catch
            {
                return "Unknown";
            }
        }

        public void Dispose()
        {
            // Cleanup si es necesario
        }
    }

    /// <summary>
    /// Opciones de exportación Excel
    /// </summary>
    public sealed record ExcelExportOptions
    {
        public bool IncludeFullContent { get; init; } = false;
        public bool IncludeKeywordsSheet { get; init; } = true;
        public bool IncludeMetricsSheet { get; init; } = true;
        public string DateFormat { get; init; } = "yyyy-MM-dd HH:mm";
        public string Language { get; init; } = "es";
    }

    /// <summary>
    /// Resultado de exportación
    /// </summary>
    public sealed record ExportResult
    {
        public bool Success { get; init; }
        public string FilePath { get; init; } = string.Empty;
        public long FileSize { get; init; }
        public int RecordCount { get; init; }
        public int SheetsCreated { get; init; }
        public string? ErrorMessage { get; init; }
    }
}
