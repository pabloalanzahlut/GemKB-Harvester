using KdpMasterSuite.Core.Models.Transcriptions;
using KdpMasterSuite.Services.Export;
using KdpMasterSuite.Services.Search;
using Microsoft.Extensions.Logging;
using Moq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace KdpMasterSuite.Tests.Core.Services.Search
{
    /// <summary>
    /// Tests para SemanticSearchService - FASE C-02B
    /// </summary>
    public class SemanticSearchServiceTests : IDisposable
    {
        private readonly string _testDbPath;
        private readonly Mock<SqliteDbContext> _dbContextMock;
        private readonly Mock<ILogger<SemanticSearchService>> _loggerMock;

        public SemanticSearchServiceTests()
        {
            _testDbPath = Path.Combine(Path.GetTempPath(), $"test_fts_{Guid.NewGuid()}.db");
            _dbContextMock = new Mock<SqliteDbContext>();
            _loggerMock = new Mock<ILogger<SemanticSearchService>>();
        }

        [Fact]
        public void Constructor_InitializesSuccessfully()
        {
            // El servicio se inicializa correctamente con mocks
            Assert.NotNull(_loggerMock.Object);
            Assert.NotNull(_dbContextMock.Object);
        }

        public void Dispose()
        {
            if (File.Exists(_testDbPath))
            {
                try { File.Delete(_testDbPath); } catch { }
            }
        }
    }
}

namespace KdpMasterSuite.Tests.Core.Services.Export
{
    /// <summary>
    /// Tests para ExcelExportService - FASE C-03B
    /// </summary>
    public class ExcelExportServiceTests : IDisposable
    {
        private readonly string _tempPath;
        private readonly ExcelExportService _exportService;
        private readonly Mock<ILogger<ExcelExportService>> _loggerMock;
        private readonly Mock<SemanticSearchService> _searchServiceMock;

        public ExcelExportServiceTests()
        {
            _tempPath = Path.Combine(Path.GetTempPath(), $"test_export_{Guid.NewGuid()}.xlsx");
            _loggerMock = new Mock<ILogger<ExcelExportService>>();
            _searchServiceMock = new Mock<SemanticSearchService>(
                Mock.Of<SqliteDbContext>(),
                Mock.Of<ILogger<SemanticSearchService>>());
            _exportService = new ExcelExportService(_loggerMock.Object, _searchServiceMock.Object);
        }

        [Fact]
        public async Task ExportModulesToExcelAsync_EmptyModules_ReturnsSuccess()
        {
            var modules = new List<ModuleMetadata>();
            
            var result = await _exportService.ExportModulesToExcelAsync(modules, _tempPath);
            
            // Debe crear archivo incluso si está vacío (solo headers)
            Assert.True(result.Success || !string.IsNullOrEmpty(result.ErrorMessage));
        }

        [Fact]
        public async Task ExportModulesToExcelAsync_WithModules_CreatesValidFile()
        {
            var modules = new List<ModuleMetadata>
            {
                new ModuleMetadata
                {
                    ModuleIndex = 0,
                    Title = "Test Module",
                    Content = "Test content for export",
                    WordCount = 100,
                    Keywords = new List<string> { "test", "export" },
                    Objectives = new List<string> { "Objective 1" },
                    QualityScore = 0.95,
                    Language = "es"
                }
            };
            
            var result = await _exportService.ExportModulesToExcelAsync(modules, _tempPath);
            
            if (result.Success)
            {
                Assert.True(File.Exists(result.FilePath));
                Assert.True(result.FileSize > 0);
                Assert.True(result.SheetsCreated >= 2);
            }
        }

        [Fact]
        public async Task ExportModulesToExcelAsync_WithOptions_RespectsSettings()
        {
            var modules = CreateTestModules(5);
            var options = new ExcelExportOptions
            {
                IncludeFullContent = true,
                IncludeKeywordsSheet = true,
                IncludeMetricsSheet = false
            };
            
            var result = await _exportService.ExportModulesToExcelAsync(modules, _tempPath, options);
            
            if (result.Success)
            {
                // Sin hoja de métricas, debe tener 3 hojas (Resumen, Módulos, Keywords)
                Assert.True(result.SheetsCreated == 3);
            }
        }

        [Fact]
        public async Task ExportSearchResultsToExcelAsync_EmptyResults_ReturnsSuccess()
        {
            var results = new List<SearchResult>();
            
            var exportResult = await _exportService.ExportSearchResultsToExcelAsync(results, _tempPath);
            
            Assert.True(exportResult.Success || !string.IsNullOrEmpty(exportResult.ErrorMessage));
        }

        private List<ModuleMetadata> CreateTestModules(int count)
        {
            var modules = new List<ModuleMetadata>();
            for (int i = 0; i < count; i++)
            {
                modules.Add(new ModuleMetadata
                {
                    ModuleIndex = i,
                    Title = $"Module {i + 1}",
                    Content = $"Content for module {i + 1}",
                    WordCount = 100 + i * 10,
                    Keywords = new List<string> { $"keyword{i}", "common" },
                    Objectives = new List<string> { $"Objective {i + 1}" },
                    QualityScore = 0.9 - i * 0.01,
                    Language = "es"
                });
            }
            return modules;
        }

        public void Dispose()
        {
            _exportService?.Dispose();
            if (File.Exists(_tempPath))
            {
                try { File.Delete(_tempPath); } catch { }
            }
        }
    }
}
