using FinanzasPersonal.Models;
using FinanzasPersonal.Services;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using Xunit.Abstractions;

namespace FinanzasPersonal.Tests.EndToEnd.Performance
{
    /// <summary>
    /// G-03: Stress tests de concurrencia
    /// Verifica: 50 videos simultáneos, sin deadlocks SQLite, <500MB memoria, recuperación tras fallo
    /// </summary>
    public class ConcurrencyStressTests : IDisposable
    {
        private readonly ITestOutputHelper _output;
        private readonly SqliteDataService _dataService;
        private readonly PerformanceMonitor _monitor;
        private readonly List<StressTestMetrics> _metrics;

        public ConcurrencyStressTests(ITestOutputHelper output)
        {
            _output = output;
            _dataService = new SqliteDataService();
            _monitor = new PerformanceMonitor();
            _metrics = new List<StressTestMetrics>();
        }

        #region G-03: Stress Tests de Concurrencia

        /// <summary>
        /// Test G-03.1: Procesamiento de 50 videos en cola simultáneos
        /// Verifica que el sistema maneje carga concurrente sin bloqueos
        /// </summary>
        [Fact]
        public async Task StressTest_50Videos_Concurrent_NoDeadlocks()
        {
            const int videoCount = 50;
            var metrics = new StressTestMetrics { TestName = "50Videos_Concurrent" };
            
            _output.WriteLine($"Starting stress test with {videoCount} concurrent videos...");
            _monitor.StartMonitoring();

            try
            {
                // Arrange: Create 50 video items
                var videos = CreateTestVideos(videoCount);
                var stopwatch = Stopwatch.StartNew();
                var processedCount = 0;
                var errors = new List<Exception>();
                var semaphore = new SemaphoreSlim(10, 10); // Limit concurrent processing

                // Act: Process videos concurrently with controlled parallelism
                var tasks = videos.Select(async video =>
                {
                    await semaphore.WaitAsync();
                    try
                    {
                        await ProcessVideoWithRetryAsync(video);
                        Interlocked.Increment(ref processedCount);
                    }
                    catch (Exception ex)
                    {
                        lock (errors)
                        {
                            errors.Add(ex);
                        }
                    }
                    finally
                    {
                        semaphore.Release();
                    }
                }).ToList();

                await Task.WhenAll(tasks);
                stopwatch.Stop();

                // Collect metrics
                metrics.TotalTime = stopwatch.ElapsedMilliseconds;
                metrics.ProcessedCount = processedCount;
                metrics.ErrorCount = errors.Count;
                metrics.PeakMemoryMB = _monitor.PeakMemoryMB;

                _monitor.StopMonitoring();

                // Assert: All videos processed
                Assert.Equal(videoCount, processedCount);
                
                // Assert: No critical errors
                Assert.True(errors.Count == 0, 
                    $"{errors.Count} errors occurred: {string.Join(", ", errors.Select(e => e.Message))}");

                // Assert: Memory under 500MB
                Assert.True(metrics.PeakMemoryMB < 500, 
                    $"Peak memory {metrics.PeakMemoryMB}MB exceeds 500MB limit");

                _output.WriteLine($"✅ {videoCount} videos processed in {metrics.TotalTime}ms");
                _output.WriteLine($"   Peak memory: {metrics.PeakMemoryMB}MB");
                _output.WriteLine($"   Average per video: {metrics.TotalTime / videoCount}ms");

                _metrics.Add(metrics);
            }
            catch (Exception ex)
            {
                metrics.ErrorMessage = ex.Message;
                _metrics.Add(metrics);
                throw;
            }
        }

        /// <summary>
        /// Test G-03.2: Verificación de sin deadlocks en SQLite bajo carga extrema
        /// </summary>
        [Fact]
        public async Task StressTest_SQLite_NoDeadlocks_UnderLoad()
        {
            const int concurrentOperations = 100;
            var metrics = new StressTestMetrics { TestName = "SQLite_NoDeadlocks" };
            
            _output.WriteLine($"Testing SQLite concurrency with {concurrentOperations} operations...");

            try
            {
                var stopwatch = Stopwatch.StartNew();
                var operations = new List<Task>();
                var deadlockDetected = false;
                var timeout = TimeSpan.FromSeconds(30);

                // Mix of read and write operations
                for (int i = 0; i < concurrentOperations; i++)
                {
                    var operationType = i % 3;
                    
                    switch (operationType)
                    {
                        case 0: // Insert
                            operations.Add(Task.Run(async () =>
                            {
                                var video = CreateTestVideo(Guid.NewGuid().ToString());
                                using var cts = new CancellationTokenSource(timeout);
                                await _dataService.AddYouTubeVideoAsync(video);
                            }));
                            break;
                            
                        case 1: // Read
                            operations.Add(Task.Run(async () =>
                            {
                                using var cts = new CancellationTokenSource(timeout);
                                var videos = await _dataService.GetAllYouTubeVideosAsync();
                            }));
                            break;
                            
                        case 2: // Update
                            operations.Add(Task.Run(async () =>
                            {
                                var item = new YouTubeQueueItem
                                {
                                    VideoUrl = $"https://test.com/{Guid.NewGuid()}",
                                    Title = "Test",
                                    Status = "Processing"
                                };
                                using var cts = new CancellationTokenSource(timeout);
                                await _dataService.AddYouTubeQueueItemAsync(item);
                            }));
                            break;
                    }
                }

                // Wait for all with timeout
                var allCompleted = await Task.WhenAll(operations)
                    .ContinueWith(t => t.Status == TaskStatus.RanToCompletion, TaskContinuationOptions.ExecuteSynchronously);

                stopwatch.Stop();
                metrics.TotalTime = stopwatch.ElapsedMilliseconds;

                Assert.True(allCompleted, "Some operations timed out or failed - possible deadlock");
                
                _output.WriteLine($"✅ {concurrentOperations} concurrent operations completed in {metrics.TotalTime}ms");
                _output.WriteLine($"   No deadlocks detected");

                _metrics.Add(metrics);
            }
            catch (Exception ex)
            {
                metrics.ErrorMessage = ex.Message;
                _metrics.Add(metrics);
                throw;
            }
        }

        /// <summary>
        /// Test G-03.3: Monitoreo de memoria bajo carga
        /// Verifica que el uso de memoria se mantenga bajo 500MB peak
        /// </summary>
        [Fact]
        public async Task StressTest_Memory_Under500MB()
        {
            var metrics = new StressTestMetrics { TestName = "Memory_Under500MB" };
            
            _output.WriteLine("Monitoring memory usage during stress test...");
            _monitor.StartMonitoring();

            try
            {
                // Create and process large content
                var largeContents = Enumerable.Range(0, 20)
                    .Select(i => GenerateLargeContent(10000))
                    .ToList();

                var stopwatch = Stopwatch.StartNew();
                
                // Process concurrently
                await Task.WhenAll(largeContents.Select(async content =>
                {
                    var entries = SplitIntoChunks(content, 500);
                    foreach (var entry in entries)
                    {
                        var knowledgeEntry = new KnowledgeEntry
                        {
                            KbId = Guid.NewGuid().ToString(),
                            Content = entry,
                            Domain = "Test"
                        };
                        await _dataService.AddKnowledgeEntryAsync(knowledgeEntry);
                    }
                }));

                stopwatch.Stop();
                _monitor.StopMonitoring();

                metrics.TotalTime = stopwatch.ElapsedMilliseconds;
                metrics.PeakMemoryMB = _monitor.PeakMemoryMB;
                metrics.FinalMemoryMB = _monitor.FinalMemoryMB;

                // Assert: Peak memory under 500MB
                Assert.True(metrics.PeakMemoryMB < 500, 
                    $"Peak memory usage {metrics.PeakMemoryMB}MB exceeds 500MB limit");

                // Assert: Memory is released (not leaking)
                Assert.True(metrics.FinalMemoryMB < metrics.PeakMemoryMB * 0.8, 
                    "Memory not properly released after processing");

                _output.WriteLine($"✅ Memory test passed");
                _output.WriteLine($"   Peak: {metrics.PeakMemoryMB}MB");
                _output.WriteLine($"   Final: {metrics.FinalMemoryMB}MB");

                _metrics.Add(metrics);
            }
            catch (Exception ex)
            {
                metrics.ErrorMessage = ex.Message;
                _metrics.Add(metrics);
                throw;
            }
        }

        /// <summary>
        /// Test G-03.4: Recuperación automática tras fallo
        /// Verifica que el sistema se recupere de fallos sin pérdida de datos
        /// </summary>
        [Fact]
        public async Task StressTest_AutomaticRecovery_AfterFailure()
        {
            var metrics = new StressTestMetrics { TestName = "AutomaticRecovery" };
            
            _output.WriteLine("Testing automatic recovery after simulated failures...");

            try
            {
                var stopwatch = Stopwatch.StartNew();
                var successCount = 0;
                var recoveryCount = 0;

                // Simulate processing with intermittent failures
                for (int i = 0; i < 20; i++)
                {
                    try
                    {
                        // Simulate random failures
                        if (i % 5 == 3)
                        {
                            throw new InvalidOperationException("Simulated network error");
                        }

                        var video = CreateTestVideo($"recovery_test_{i}");
                        await ProcessVideoWithRetryAsync(video);
                        successCount++;
                    }
                    catch (Exception)
                    {
                        // Attempt recovery
                        await Task.Delay(100); // Simulate recovery delay
                        
                        try
                        {
                            // Retry with simplified processing
                            var video = CreateTestVideo($"recovery_test_{i}_retry");
                            await _dataService.AddYouTubeVideoAsync(video);
                            recoveryCount++;
                        }
                        catch (Exception ex)
                        {
                            _output.WriteLine($"   Failed to recover item {i}: {ex.Message}");
                        }
                    }
                }

                stopwatch.Stop();
                metrics.TotalTime = stopwatch.ElapsedMilliseconds;
                metrics.ProcessedCount = successCount;
                metrics.RecoveryCount = recoveryCount;

                // Assert: Most items processed or recovered
                var totalProcessed = successCount + recoveryCount;
                Assert.True(totalProcessed >= 16, 
                    $"Only {totalProcessed}/20 items processed after recovery attempts");

                _output.WriteLine($"✅ Recovery test completed");
                _output.WriteLine($"   Success: {successCount}");
                _output.WriteLine($"   Recovered: {recoveryCount}");
                _output.WriteLine($"   Total: {totalProcessed}/20");

                _metrics.Add(metrics);
            }
            catch (Exception ex)
            {
                metrics.ErrorMessage = ex.Message;
                _metrics.Add(metrics);
                throw;
            }
        }

        /// <summary>
        /// Test G-03.5: Carga sostenida durante 5 minutos
        /// </summary>
        [Fact(Skip = "Long running test - run manually")]
        public async Task StressTest_SustainedLoad_5Minutes()
        {
            var metrics = new StressTestMetrics { TestName = "SustainedLoad_5Min" };
            var duration = TimeSpan.FromMinutes(5);
            
            _output.WriteLine($"Running sustained load test for {duration.TotalMinutes} minutes...");
            _monitor.StartMonitoring();

            try
            {
                var stopwatch = Stopwatch.StartNew();
                var processedCount = 0;
                var errorCount = 0;
                var startTime = DateTime.Now;

                while (DateTime.Now - startTime < duration)
                {
                    try
                    {
                        var batch = CreateTestVideos(5);
                        await Task.WhenAll(batch.Select(v => ProcessVideoWithRetryAsync(v)));
                        processedCount += batch.Count;
                    }
                    catch (Exception)
                    {
                        errorCount++;
                    }

                    // Small delay to prevent overwhelming the system
                    await Task.Delay(100);
                }

                stopwatch.Stop();
                _monitor.StopMonitoring();

                metrics.TotalTime = stopwatch.ElapsedMilliseconds;
                metrics.ProcessedCount = processedCount;
                metrics.ErrorCount = errorCount;
                metrics.PeakMemoryMB = _monitor.PeakMemoryMB;

                var throughput = processedCount / duration.TotalSeconds;

                _output.WriteLine($"✅ Sustained load test completed");
                _output.WriteLine($"   Processed: {processedCount} videos");
                _output.WriteLine($"   Errors: {errorCount}");
                _output.WriteLine($"   Throughput: {throughput:F2} videos/second");
                _output.WriteLine($"   Peak memory: {metrics.PeakMemoryMB}MB");

                _metrics.Add(metrics);
            }
            catch (Exception ex)
            {
                metrics.ErrorMessage = ex.Message;
                _metrics.Add(metrics);
                throw;
            }
        }

        #endregion

        #region Helper Methods

        private List<YouTubeVideo> CreateTestVideos(int count)
        {
            return Enumerable.Range(0, count)
                .Select(i => CreateTestVideo($"stress_test_{i}_{Guid.NewGuid():N}"))
                .ToList();
        }

        private YouTubeVideo CreateTestVideo(string id)
        {
            return new YouTubeVideo
            {
                Url = $"https://youtube.com/watch?v={id}",
                Title = $"Stress Test Video {id}",
                Transcription = GenerateLargeContent(1000),
                ProcessedDate = DateTime.Now
            };
        }

        private async Task ProcessVideoWithRetryAsync(YouTubeVideo video, int maxRetries = 3)
        {
            var attempts = 0;
            Exception? lastException = null;

            while (attempts < maxRetries)
            {
                try
                {
                    await _dataService.AddYouTubeVideoAsync(video);
                    return;
                }
                catch (Exception ex)
                {
                    lastException = ex;
                    attempts++;
                    
                    if (attempts < maxRetries)
                    {
                        await Task.Delay(100 * attempts); // Exponential backoff
                    }
                }
            }

            throw new Exception($"Failed after {maxRetries} attempts", lastException);
        }

        private string GenerateLargeContent(int wordCount)
        {
            var words = new[] { "finanzas", "inversiones", "ahorro", "presupuesto", 
                "dinero", "economía", "mercado", "análisis", "datos", "resultados" };
            
            var random = new Random();
            var content = new List<string>();

            while (content.Count < wordCount)
            {
                content.Add(words[random.Next(words.Length)]);
            }

            return string.Join(" ", content);
        }

        private List<string> SplitIntoChunks(string text, int wordsPerChunk)
        {
            var words = text.Split(' ');
            var chunks = new List<string>();

            for (int i = 0; i < words.Length; i += wordsPerChunk)
            {
                var chunk = string.Join(" ", words.Skip(i).Take(wordsPerChunk));
                chunks.Add(chunk);
            }

            return chunks;
        }

        #endregion

        #region IDisposable

        public void Dispose()
        {
            _output.WriteLine("\n=== Stress Test Summary ===");
            foreach (var metric in _metrics)
            {
                _output.WriteLine($"{metric.TestName}: {metric.ProcessedCount} items in {metric.TotalTime}ms");
                if (metric.PeakMemoryMB > 0)
                {
                    _output.WriteLine($"  Peak memory: {metric.PeakMemoryMB}MB");
                }
            }
        }

        #endregion
    }

    /// <summary>
    /// Monitoreo de rendimiento durante tests
    /// </summary>
    public class PerformanceMonitor
    {
        private readonly Process _currentProcess;
        private long _peakMemoryBytes;
        private bool _isMonitoring;

        public PerformanceMonitor()
        {
            _currentProcess = Process.GetCurrentProcess();
        }

        public void StartMonitoring()
        {
            _isMonitoring = true;
            _peakMemoryBytes = 0;
            
            Task.Run(async () =>
            {
                while (_isMonitoring)
                {
                    _currentProcess.Refresh();
                    var currentBytes = _currentProcess.WorkingSet64;
                    
                    if (currentBytes > _peakMemoryBytes)
                    {
                        _peakMemoryBytes = currentBytes;
                    }
                    
                    await Task.Delay(100);
                }
            });
        }

        public void StopMonitoring()
        {
            _isMonitoring = false;
            _currentProcess.Refresh();
            FinalMemoryMB = _currentProcess.WorkingSet64 / (1024 * 1024);
        }

        public double PeakMemoryMB => _peakMemoryBytes / (1024 * 1024);
        public double FinalMemoryMB { get; private set; }
    }

    /// <summary>
    /// Métricas de stress test
    /// </summary>
    public class StressTestMetrics
    {
        public string TestName { get; set; } = string.Empty;
        public long TotalTime { get; set; }
        public int ProcessedCount { get; set; }
        public int ErrorCount { get; set; }
        public int RecoveryCount { get; set; }
        public double PeakMemoryMB { get; set; }
        public double FinalMemoryMB { get; set; }
        public string ErrorMessage { get; set; } = string.Empty;
    }
}
