using KdpMasterSuite.Core.Interfaces;
using KdpMasterSuite.Core.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace KdpMasterSuite.Services.Transcriptions
{
    public class ModuleGenerationService : IModuleGenerationService
    {
        public Task<ModuleGenerationResult> GenerateModulesAsync(
            string cleanedText, 
            ModuleGenerationConfig config, 
            CancellationToken cancellationToken = default)
        {
            var stopwatch = Stopwatch.StartNew();
            
            var words = cleanedText.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var wordCount = words.Length;
            
            // Determine number of modules based on mode and word count
            int n;
            if (config.Mode == "FULL" || wordCount > config.MinWordThreshold)
            {
                n = Math.Min(config.MaxModules, Math.Max(2, wordCount / 400 + 1));
            }
            else
            {
                n = 1;
            }
            
            var modules = new List<Module>();
            
            if (n == 1)
            {
                // Single module for short content
                modules.Add(new Module
                {
                    ModuleIndex = 1,
                    Title = "Módulo 1",
                    Content = cleanedText,
                    WordCount = wordCount,
                    QualityScore = 0.95,
                    Language = config.Language,
                    Prerequisites = new List<string>(),
                    Objectives = new List<string> { "Objetivo general del módulo" }
                });
            }
            else
            {
                // Multiple modules for longer content
                var chunkSize = Math.Max(100, wordCount / n);
                
                for (int i = 0; i < n; i++)
                {
                    var start = i * chunkSize;
                    var end = Math.Min((i + 1) * chunkSize, wordCount);
                    var chunk = words.Skip(start).Take(end - start);
                    var part = string.Join(" ", chunk);
                    
                    var prerequisites = i == 0 
                        ? new List<string>() 
                        : new List<string> { $"Módulo {i}" };
                    
                    modules.Add(new Module
                    {
                        ModuleIndex = i + 1,
                        Title = $"Módulo {i + 1}",
                        Content = part,
                        WordCount = part.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length,
                        QualityScore = 0.95,
                        Language = config.Language,
                        Prerequisites = prerequisites,
                        Objectives = new List<string> { $"Objetivo del módulo {i + 1}" }
                    });
                }
            }
            
            stopwatch.Stop();
            
            var result = new ModuleGenerationResult
            {
                Modules = modules,
                UsedAi = false, // Currently using heuristic approach (DEMO mode)
                ProcessingTime = stopwatch.Elapsed
            };
            
            return Task.FromResult(result);
        }
    }
}
